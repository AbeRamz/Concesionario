using Concesionario.Data;
using Concesionario.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Threading.RateLimiting;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

[ApiController]
[Route("api/auth")]
[IgnoreAntiforgeryToken]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly IPasswordHasher<Usuario> _passwordHasher;
    private readonly EmailService _emailService;

    public AuthController(AppDbContext context, 
                          IPasswordHasher<Usuario> passwordHasher, 
                          EmailService emailService)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _emailService = emailService;
    }

    public class LoginRequest
    {
        public string Email { get; set; }
        public string Contraseña { get; set; }
    }

    public class TokenRequest
    {
        public string Token { get; set; }
        public string RefreshToken { get; set; }
    }

    private string GenerarOtp()
    {
        var random = new Random();
        return random.Next(100000, 999999).ToString();
    }

    //Login Api
    [HttpPost("login")]
    [EnableRateLimiting("loginPolicy")]
    public IActionResult Login([FromBody] LoginRequest request)
    {
        request.Email = request.Email?.Trim().ToLower();
        request.Contraseña = request.Contraseña?.Trim();

        var user = _context.Usuarios
            .FirstOrDefault(u => u.Email == request.Email);

        if (user == null)
            return Unauthorized("Credenciales incorrectas");

        var resultado = _passwordHasher.VerifyHashedPassword(
            user,
            user.Contraseña,
            request.Contraseña
        );

        if (resultado == PasswordVerificationResult.Failed)
            return Unauthorized("Credenciales incorrectas");

        //Login directo con MFA inactivo
        if (!user.MFA_Activo)
        {
            var sesionesActivas = _context.SesionesUsuarios
                .Where(s => s.UsuarioId == user.Id.ToString() && s.Activa);

            foreach (var s in sesionesActivas)
            {
                s.Activa = false;
            }

            var token = GenerateJwt(user);
            var refresh = GenerateRefreshToken();

            //JTI
            var handler = new JwtSecurityTokenHandler();
            var jwtToken = handler.ReadJwtToken(token);

            var jti = jwtToken.Claims
                .First(c => c.Type == JwtRegisteredClaimNames.Jti)
                .Value;

            user.RefreshToken = refresh;
            user.RefreshTokenExpiryTime = DateTime.Now.AddDays(7);

            //cookie
            Response.Cookies.Append("jwt", token, new CookieOptions
            {
                HttpOnly = true,
                Secure = false,
                SameSite = SameSiteMode.Lax,
                Expires = DateTimeOffset.UtcNow.AddMinutes(15)
            });

            var sesion = new SesionUsuario
            {
                UsuarioId = user.Id.ToString(),
                Token = token,
                Jti=jti,
                Dispositivo = Request.Headers["User-Agent"].ToString(),
                Ip = HttpContext.Connection.RemoteIpAddress?.ToString(),
                FechaInicio = DateTime.Now,
                FechaExpiracion = DateTime.Now.AddHours(1),
                Activa = true
            };

            _context.SesionesUsuarios.Add(sesion);
            _context.SaveChanges();

            return Ok(new
            {
                requiereMfa = false,
                token = token,
                refreshToken = refresh
            });
        }

        //Generar OTP con MFA Activo
        var otpPrevios = _context.OtpCodes
           .Where(o => o.UserId == user.Id.ToString() && !o.Usado);

        _context.OtpCodes.RemoveRange(otpPrevios);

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

        return Ok(new
        {
            requiereMfa = true,
            userId = user.Id
        });
    }

    [HttpPost("refresh")]
    public IActionResult Refresh([FromBody] RefreshRequest request)
    {
        var user = _context.Usuarios
            .FirstOrDefault(u => u.RefreshToken == request.RefreshToken);

        if (user == null || user.RefreshTokenExpiryTime < DateTime.Now)
            return Unauthorized();

        var newToken = GenerateJwt(user);
        var newRefresh = GenerateRefreshToken();

        user.RefreshToken = newRefresh;
        user.RefreshTokenExpiryTime = DateTime.Now.AddDays(7);

        _context.SaveChanges();

        return Ok(new
        {
            token = newToken,
            refreshToken = newRefresh
        });
    }

    private string GenerateJwt(Usuario user)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Rol),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes("MI_CLAVE_SUPER_SECRETA_DE_32_CARACTERES_123456"));

        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            claims: claims,
            expires: DateTime.Now.AddMinutes(15),
            signingCredentials: creds
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private string GenerateRefreshToken()
    {
        var randomNumber = new byte[32];

        using (var rng = System.Security.Cryptography.RandomNumberGenerator.Create())
        {
            rng.GetBytes(randomNumber);
            return Convert.ToBase64String(randomNumber);
        }
    }

    private ClaimsPrincipal GetPrincipalFromExpiredToken(string token)
    {
        var tokenValidationParameters = new TokenValidationParameters
        {
            ValidateAudience = false,
            ValidateIssuer = false,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes("MI_CLAVE_SUPER_SECRETA_DE_32_CARACTERES_123456")),
            ValidateLifetime = false
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        return tokenHandler.ValidateToken(token, tokenValidationParameters, out _);
    }

    [HttpPost("verify-otp")]
    public IActionResult VerifyOtp([FromBody] VerificarOtpRequest request)
    {
        if (request == null || request.UserId == null || request.Codigo == null)
            return BadRequest("Datos inválidos");

        var otp = _context.OtpCodes
            .FirstOrDefault(o => o.UserId == request.UserId
                              && o.Codigo == request.Codigo
                              && !o.Usado);

        if (otp == null || otp.Expiracion < DateTime.UtcNow)
            return Unauthorized("OTP inválido o expirado");

        otp.Usado = true;

        var user = _context.Usuarios
            .FirstOrDefault(u => u.Id.ToString() == request.UserId);

        if (user == null)
            return Unauthorized();

        //Invalidad Sesiones anteriores
        var sesionesActivas = _context.SesionesUsuarios
            .Where(s => s.UsuarioId == user.Id.ToString() && s.Activa);

        foreach (var s in sesionesActivas)
        {
            s.Activa = false;
        }

        //Generar Token
        var token = GenerateJwt(user);
        var refresh = GenerateRefreshToken();

        //Jti
        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);

        var jti = jwtToken.Claims
            .First(c => c.Type == JwtRegisteredClaimNames.Jti)
            .Value;

        //cookie
        Response.Cookies.Append("jwt", token, new CookieOptions
        {
            HttpOnly = true,
            Secure = false,
            SameSite = SameSiteMode.Strict,
            Expires = DateTimeOffset.UtcNow.AddMinutes(15)
        });

        //refresh token
        user.RefreshToken = refresh;
        user.RefreshTokenExpiryTime = DateTime.Now.AddDays(7);

        //guardar sesión
        var sesion = new SesionUsuario
        {
            UsuarioId = user.Id.ToString(),
            Token = token,
            Jti = jti,
            Dispositivo = Request.Headers["User-Agent"].ToString(),
            Ip = HttpContext.Connection.RemoteIpAddress?.ToString(),
            FechaInicio = DateTime.Now,
            FechaExpiracion = DateTime.Now.AddHours(1),
            Activa = true
        };

        _context.SesionesUsuarios.Add(sesion);
        _context.SaveChanges();

        return Ok(new
        {
            token = token,
            refreshToken = refresh
        });
    }

    [HttpGet("test")]
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    public IActionResult Test()
    {
        return Ok(new { mensaje = "Token válido" });
    }
}