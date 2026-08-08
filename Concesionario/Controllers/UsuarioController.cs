using Concesionario.Data;
using Concesionario.Models;
using Concesionario.Models.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

public class UsuarioController : Controller
{
    private readonly AppDbContext _context;
    private readonly EmailService _emailService;
    private readonly IConfiguration _configuration;
    private static Dictionary<string, (int intentos, DateTime bloqueo)> intentosLogin = new();

    public UsuarioController(AppDbContext context, EmailService emailService, IConfiguration configuration)
    {
        _context = context;
        _emailService = emailService;
        _configuration = configuration;
    }

    // Registro
    public IActionResult Registro()
    {
        return View();
    }

    private string GenerarOtp()
    {
        var bytes = new byte[4];
        RandomNumberGenerator.Fill(bytes);
        int numero = BitConverter.ToInt32(bytes, 0) & 0x7FFFFFFF;

        return (numero % 900000 + 100000).ToString();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Registro(
     Usuario model,
     string ConfirmarContraseña)
    {
        // Leer el token directamente del form
        var gRecaptchaResponse = Request.Form["g-recaptcha-response"].ToString();

        // Validar reCAPTCHA con Google
        var secretKey = _configuration["ReCaptcha:SecretKey"];
        using var httpClient = new System.Net.Http.HttpClient();
        var recaptchaResponse = await httpClient.PostAsync(
            $"https://www.google.com/recaptcha/api/siteverify?secret={secretKey}&response={gRecaptchaResponse}",
            null);
        var recaptchaResult = await recaptchaResponse.Content.ReadAsStringAsync();
        var recaptchaJson = System.Text.Json.JsonDocument.Parse(recaptchaResult);
        bool recaptchaValid = recaptchaJson.RootElement.GetProperty("success").GetBoolean();

        if (!recaptchaValid)
            ModelState.AddModelError("", "Por favor completa el CAPTCHA correctamente.");

        var email = model.Email?.Trim().ToLower();
        if (_context.Usuarios.Any(u => u.Email == email))
            ModelState.AddModelError("Email", "El correo ya existe");

        model.Email = email;

        if (model.Contraseña != ConfirmarContraseña)
            ModelState.AddModelError("", "Las contraseñas no coinciden");

        if (ModelState.IsValid)
        {
            model.Rol = "Usuario";
            var hasher = new PasswordHasher<Usuario>();
            model.Contraseña = hasher.HashPassword(model, model.Contraseña);

            // Generar token de confirmación
            model.EmailConfirmado = false;
            model.TokenConfirmacion = Guid.NewGuid().ToString();

            _context.Usuarios.Add(model);
            await _context.SaveChangesAsync();

            // Enviar correo de confirmación
            var link = Url.Action("ConfirmarEmail", "Usuario",
                new { token = model.TokenConfirmacion },
                Request.Scheme);

            _emailService.EnviarCorreo(
                model.Email,
                "Confirma tu cuenta - Concesionario",
                $"Hola <strong>{model.Name}</strong>, gracias por registrarte.<br><br>" +
                $"Da clic en el siguiente enlace para activar tu cuenta:<br>" +
                $"<a href='{link}'>Confirmar mi cuenta</a><br><br>" +
                $"Si no creaste esta cuenta, ignora este correo."
            );

            TempData["msg"] = "Registro exitoso. Revisa tu correo para activar tu cuenta.";
            return RedirectToAction("Login");
        }

        return View(model);
    }

    // Login
    public IActionResult Login()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task <IActionResult> Login (string email, string contraseña)
    {
        Console.WriteLine("LOGIN EJECUTADO");
        Console.WriteLine("TOGGLE MFA EJECUTADO");

        string ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        if (intentosLogin.ContainsKey(ip))
        {
            var data = intentosLogin[ip];

            if (data.bloqueo > DateTime.Now)
            {
                var segundos = (int)(data.bloqueo - DateTime.Now).TotalSeconds;

                ViewBag.Error = $"Demasiados intentos. Intenta en {segundos} segundos.";
                return View();
            }
        }

        email = email?.Trim().ToLower();
        contraseña = contraseña?.Trim();

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(contraseña))
        {
            ViewBag.Error = "Todos los campos son obligatorios";
            return View();
        }

        email = email?.Trim().ToLower();
        var user = _context.Usuarios
            .FirstOrDefault(u => u.Email == email);

        if (user == null)
        {
            if (!intentosLogin.ContainsKey(ip))
                intentosLogin[ip] = (0, DateTime.MinValue);

            var dataFallos = intentosLogin[ip];
            dataFallos.intentos++;

            if (dataFallos.intentos >= 3)
            {
                dataFallos.bloqueo = DateTime.Now.AddMinutes(5);
                dataFallos.intentos = 0;

                intentosLogin[ip] = dataFallos;

                ViewBag.Error = "Demasiados intentos. Intenta en 5 minutos.";
                return View();
            }

            intentosLogin[ip] = dataFallos;

            ViewBag.Error = $"Credenciales incorrectas. Intento {dataFallos.intentos}/3";
            return View();
        }

        //Validación de email confirmado
        if (!user.EmailConfirmado)
        {
            ViewBag.Error = "Debes confirmar tu correo antes de iniciar sesión.";
            return View();
        }

        //Hashear
        var hasher = new PasswordHasher<Usuario>();
        var result = hasher.VerifyHashedPassword(
            user,
            user.Contraseña,
            contraseña
        );

        if (result != PasswordVerificationResult.Success)
        {
            if (!intentosLogin.ContainsKey(ip))
                intentosLogin[ip] = (0, DateTime.MinValue);

            var dataFallos = intentosLogin[ip];
            dataFallos.intentos++;

            if (dataFallos.intentos >= 3)
            {
                dataFallos.bloqueo = DateTime.Now.AddMinutes(5);
                dataFallos.intentos = 0;

                intentosLogin[ip] = dataFallos;

                ViewBag.Error = "Demasiados intentos. Intenta en 5 minutos.";
                return View();
            }

            intentosLogin[ip] = dataFallos;

            ViewBag.Error = $"Credenciales incorrectas. Intento {dataFallos.intentos}/3";
            return View();
        }

        //Generar Otp
        if (user.MFA_Activo)
        {
            var codigo = GenerarOtp();

            var otp = new OtpCode
            {
                UserId = user.Id.ToString(),
                Codigo = codigo,
                Expiracion = DateTime.UtcNow.AddMinutes(5),
                Usado = false
            };

            _context.OtpCodes.Add(otp);
            _context.SaveChanges();

            _emailService.EnviarOtp(user.Email, codigo);

            TempData["userId"] = user.Id;
            return RedirectToAction("VerificarOtp");
        }

        //Session Fixation
        await HttpContext.SignOutAsync();

        HttpContext.Session.Clear();
        await HttpContext.Session.CommitAsync();

        // Forzar nueva sesión
        HttpContext.Session.SetString("NuevaSesion", Guid.NewGuid().ToString());

        HttpContext.Session.SetInt32("UsuarioId", user.Id);
        HttpContext.Session.SetString("UsuarioEmail", user.Email);
        HttpContext.Session.SetString("UsuarioRol", user.Rol);
        HttpContext.Session.SetString("UsuarioNombre", user.Name);

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Email),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Rol)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, 
            principal,
            new AuthenticationProperties
            {
                IsPersistent = false
            });

        intentosLogin.Remove(ip);
        return RedirectToAction("Index", "Home");
    }

    //Confirmar Email
    public async Task<IActionResult> ConfirmarEmail(string token)
    {
        var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.TokenConfirmacion == token);

        if (usuario == null)
        {
            TempData["Error"] = "Token de confirmación inválido o expirado.";
            return RedirectToAction("Login");
        }

        usuario.EmailConfirmado = true;
        usuario.TokenConfirmacion = null;
        await _context.SaveChangesAsync();

        TempData["msg"] = "¡Cuenta activada correctamente! Ya puedes iniciar sesión.";
        return RedirectToAction("Login");
    }

    // Recuperar contraseña - GET
    public IActionResult RecuperarPassword()
    {
        return View();
    }

    // Recuperar contraseña - POST
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RecuperarPassword(string email)
    {
        var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Email == email);

        if (usuario == null)
        {
            ViewBag.Error = "No existe una cuenta con ese correo.";
            return View();
        }

        // Generar token de recuperación válido por 1 hora
        usuario.TokenRecuperación = Guid.NewGuid().ToString();
        usuario.TokenRecuperacionExpira = DateTime.Now.AddHours(1);
        await _context.SaveChangesAsync();

        var link = Url.Action("RestablecerPassword", "Usuario",
            new { token = usuario.TokenRecuperación },
            Request.Scheme);

        _emailService.EnviarCorreo(
            usuario.Email,
            "Recuperación de contraseña - Concesionario",
            $"Hola <strong>{usuario.Name}</strong>.<br><br>" +
            $"Recibimos una solicitud para restablecer tu contraseña.<br>" +
            $"Da clic en el siguiente enlace para continuar:<br>" +
            $"<a href='{link}'>Restablecer mi contraseña</a><br><br>" +
            $"Este enlace expira en 1 hora.<br>" +
            $"Si no solicitaste esto, ignora este correo."
        );

        ViewBag.Msg = "Te enviamos un correo con las instrucciones para restablecer tu contraseña.";
        return View();
    }

    // Restablecer contraseña - GET
    public async Task<IActionResult> RestablecerPassword(string token)
    {
        var usuario = await _context.Usuarios.FirstOrDefaultAsync(u =>
            u.TokenRecuperación == token &&
            u.TokenRecuperacionExpira > DateTime.Now);

        if (usuario == null)
        {
            TempData["Error"] = "El enlace ha expirado o es inválido.";
            return RedirectToAction("Login");
        }

        ViewBag.Token = token;
        return View();
    }

    // Restablecer contraseña - POST
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RestablecerPassword(string token, string nuevaPassword, string confirmarPassword)
    {
        if (nuevaPassword != confirmarPassword)
        {
            ViewBag.Error = "Las contraseñas no coinciden.";
            ViewBag.Token = token;
            return View();
        }

        var usuario = await _context.Usuarios.FirstOrDefaultAsync(u =>
            u.TokenRecuperación == token &&
            u.TokenRecuperacionExpira > DateTime.Now);

        if (usuario == null)
        {
            TempData["Error"] = "El enlace ha expirado o es inválido.";
            return RedirectToAction("Login");
        }

        var hasher = new PasswordHasher<Usuario>();
        usuario.Contraseña = hasher.HashPassword(usuario, nuevaPassword);
        usuario.EmailConfirmado = true;
        usuario.TokenRecuperación = null;
        usuario.TokenRecuperacionExpira = null;
        await _context.SaveChangesAsync();

        TempData["msg"] = "Contraseña restablecida correctamente. Ya puedes iniciar sesión.";
        return RedirectToAction("Login");
    }

    //Otp
    [HttpGet]
    public IActionResult VerificarOtp()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> VerificarOtp(string codigo)
    {
        var userId = TempData["userId"]?.ToString();

        if (userId == null)
            return RedirectToAction("Login");

        var otp = _context.OtpCodes
            .Where(o => o.UserId == userId && o.Codigo == codigo && !o.Usado)
            .OrderByDescending(o => o.Expiracion)
            .FirstOrDefault();

        if (otp == null || otp.Expiracion < DateTime.UtcNow)
        {
            ViewBag.Error = "Código inválido o expirado";
            TempData["userId"] = userId;
            return View();
        }

        otp.Usado = true;

        var user = _context.Usuarios
            .FirstOrDefault(u => u.Id.ToString() == userId);

        if (user == null)
            return RedirectToAction("Login");

        //Session Fixation
        await HttpContext.SignOutAsync();
        HttpContext.Session.Clear();
        await HttpContext.Session.CommitAsync();

        //Nueva sesión
        HttpContext.Session.SetString("NuevaSesion", Guid.NewGuid().ToString());

        //Claims
        var claims = new List<Claim>
    {
        new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Name, user.Email),
        new Claim(ClaimTypes.Email, user.Email),
        new Claim(ClaimTypes.Role, user.Rol)
    };

        var identity = new ClaimsIdentity(
            claims,
            CookieAuthenticationDefaults.AuthenticationScheme
        );

        var principal = new ClaimsPrincipal(identity);

        //Login
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal
        );

        //Guardar sesión
        HttpContext.Session.SetInt32("UsuarioId", user.Id);
        HttpContext.Session.SetString("UsuarioEmail", user.Email);
        HttpContext.Session.SetString("UsuarioRol", user.Rol);
        HttpContext.Session.SetString("UsuarioNombre", user.Name ?? "");

        _context.SaveChanges();

        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult CambiarPassword()
    {
       if (HttpContext.Session.GetInt32("UsuarioId")==null)
            return RedirectToAction("Login");

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult CambiarPassword(string passwordActual, string nuevaPassword, string confirmarPassword)
    {
        var userId = HttpContext.Session.GetInt32("UsuarioId");

        if (userId == null)
            return RedirectToAction("Login");

        if (string.IsNullOrEmpty(passwordActual) ||
            string.IsNullOrEmpty(nuevaPassword) ||
            string.IsNullOrEmpty(confirmarPassword))
        {
            ViewBag.Error = "Todos los campos son obligatorios";
            return View();
        }

        if (nuevaPassword != confirmarPassword)
        {
            ViewBag.Error = "Las contraseñas no coinciden";
            return View();
        }

        var user = _context.Usuarios.FirstOrDefault(u => u.Id == userId);

        if (user == null)
            return RedirectToAction("Login");

        var hasher = new PasswordHasher<Usuario>();

        //Validar Password Actual
        var resultado = hasher.VerifyHashedPassword(
            user,
            user.Contraseña,
            passwordActual.Trim()
        );

        if (resultado != PasswordVerificationResult.Success)
        {
            ViewBag.Error = "La contraseña actual es incorrecta";
            return View();
        }

        //Evitar misma
        var misma = hasher.VerifyHashedPassword(
            user,
            user.Contraseña,
            nuevaPassword.Trim()
        );

        if (misma == PasswordVerificationResult.Success)
        {
            ViewBag.Error = "No puedes usar la misma contraseña";
            return View();
        }

        //Nuevo Hash
        user.Contraseña = hasher.HashPassword(
            user,
            nuevaPassword.Trim()
        );

        _context.SaveChanges();
        HttpContext.Session.Clear();

        TempData["msg"] = "Contraseña actualizada correctamente";

        HttpContext.Session.Clear();
        return RedirectToAction("Login");
    }

    // Logout
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        HttpContext.Session.Clear();

        return RedirectToAction("Login", "Usuario");
    }

    //Acceso (ARCO)
    public async Task<IActionResult> Perfil()
    {
        var email = User.Identity?.Name;
        var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Email == email);

        if (usuario == null)
            return RedirectToAction("Login");

        var model = new PerfilViewModel
        {
            Id = usuario.Id,
            Name = usuario.Name,
            Email = usuario.Email,
            Telefono = usuario.Telefono,
            Rol = usuario.Rol
        };

        return View(model);
    }

    //Rectificación (ARCO)
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Perfil(PerfilViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var email = User.Identity?.Name;
        var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Email == email);

        if (usuario == null)
            return RedirectToAction("Login");

        usuario.Name = model.Name;
        usuario.Telefono = model.Telefono;

        await _context.SaveChangesAsync();

        TempData["msg"] = "Tu perfil ha sido actualizado correctamente.";
        return RedirectToAction("Perfil");
    }

    //Cancelar cuenta (ARCO)
    [HttpPost]
    [Authorize]
    public async Task<IActionResult> EliminarMiCuenta()
    {
        var email = User.Identity?.Name;
        var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.Email == email);

        if (usuario == null)
            return RedirectToAction("Login");

        // Eliminar sesiones activas del usuario
        var sesiones = _context.SesionesUsuarios.Where(s => s.UsuarioId == usuario.Id.ToString());
        _context.SesionesUsuarios.RemoveRange(sesiones);

        // Eliminar usuario
        _context.Usuarios.Remove(usuario);
        await _context.SaveChangesAsync();

        // Cerrar sesión
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

        TempData["msg"] = "Tu cuenta ha sido eliminada correctamente.";
        return RedirectToAction("Login");
    }

    //Oposición
    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public IActionResult SolicitarOposicion()
    {
        var email = User.Identity?.Name;
        var usuario = _context.Usuarios.FirstOrDefault(u => u.Email == email)!;

        if (usuario == null)
            return RedirectToAction("Login");

        // Enviar correo al administrador
        _emailService.EnviarCorreo(
            "abesin2345@gmail.com",
            "Solicitud de Oposición al Tratamiento de Datos",
            $"El usuario <strong>{usuario.Name}</strong> ({usuario.Email}) ha solicitado " +
            $"oponerse al tratamiento de sus datos personales.<br><br>" +
            $"Fecha de solicitud: {DateTime.Now:dd/MM/yyyy HH:mm}"
        );

        TempData["msg"] = "Tu solicitud de oposición ha sido enviada correctamente.";
        return RedirectToAction("Perfil");
    }

    //Toggle
    [HttpPost]
    public IActionResult ToggleMFAUsuarioActual()
    {
        var userId = HttpContext.Session.GetInt32("UsuarioId");
        if (userId == null) return RedirectToAction("Login");

        var user = _context.Usuarios.FirstOrDefault(u => u.Id == userId);
        if (user == null) return RedirectToAction("Login");

        if (!user.MFA_Activo)
        {
            // Activando MFA directamente
            user.MFA_Activo = true;
            _context.SaveChanges();

            TempData["msg"] = "MFA Activado correctamente, vuelva a iniciar sesión";
        }
        else
        {
            // En vez de desactivar, enviamos solicitud
            var existeSolicitud = _context.MFARequests
                .Any(r => r.UsuarioId == userId && !r.Procesada);

            if (!existeSolicitud)
            {
                _context.MFARequests.Add(new MFARequest
                {
                    UsuarioId = user.Id
                });
                _context.SaveChanges();
            }

            TempData["msg"] = "Has solicitado desactivar MFA. Un administrador revisará tu solicitud.";
        }

        HttpContext.Session.Clear();
        return RedirectToAction("Login");
    }

    [Authorize(Roles = "SuperAdmin")]
    public IActionResult VerUsuarios()
    {
        var usuarios = _context.Usuarios
            .OrderBy(u => u.Rol)
            .ToList();

        return View("~/Views/SuperAdmin/VerUsuarios.cshtml", usuarios);
    }

    [Authorize(Roles = "SuperAdmin")]
    [HttpPost]
    public IActionResult CambiarRol(int id, string nuevoRol)
    {
        var usuario = _context.Usuarios.Find(id);
        if (usuario == null) return NotFound();

        //Evitar que se cambie otro SuperAdmin
        if (usuario.Rol == "SuperAdmin")
        {
            TempData["msg"] = "No puedes modificar otro SuperAdmin";
            return RedirectToAction("VerUsuarios");
        }

        usuario.Rol = nuevoRol;
        _context.SaveChanges();

        TempData["msg"] = $"Rol actualizado a {nuevoRol}";
        return RedirectToAction("VerUsuarios");
    }

    //Solicitudes MFA
    [Authorize(Roles = "Admin,SuperAdmin")]
    public IActionResult RevisarSolicitudesMFA()
    {
        var solicitudes = _context.MFARequests
            .Where(r => !r.Procesada)
            .Include(r => r.Usuario)
            .OrderBy(r => r.FechaSolicitud)
            .ToList();

        return View("~/Views/SuperAdmin/RevisarSolicitudesMFA.cshtml", solicitudes);
    }

    [Authorize(Roles = "Admin,SuperAdmin")]
    [HttpPost]
    public IActionResult ProcesarSolicitudMFA(int solicitudId, bool aprobar)
    {
        var solicitud = _context.MFARequests
            .Include(r => r.Usuario)
            .FirstOrDefault(r => r.Id == solicitudId);

        if (solicitud == null) return NotFound();

        if (aprobar)
        {
            solicitud.Usuario.MFA_Activo = false;
            _context.MFARequests.Remove(solicitud);
        }
        else
        {
            solicitud.Procesada = true;
        }

        _context.SaveChanges();
        TempData["msg"] = aprobar
            ? $"MFA desactivado para {solicitud.Usuario.Name}"
            : $"Solicitud de {solicitud.Usuario.Name} rechazada";

        return RedirectToAction("RevisarSolicitudesMFA");
    }

    //Eliminar Usuarios
    [Authorize(Roles = "SuperAdmin")]
    [HttpPost]
    public IActionResult EliminarUsuario(int id)
    {
        var usuario = _context.Usuarios.Find(id);
        if (usuario == null) return NotFound();

        if (usuario.Rol == "SuperAdmin")
        {
            TempData["msg"] = "No puedes eliminar un SuperAdmin";
            return RedirectToAction("VerUsuarios");
        }

        _context.Usuarios.Remove(usuario);
        _context.SaveChanges();

        TempData["msg"] = "Usuario eliminado correctamente";
        return RedirectToAction("VerUsuarios");
    }
}