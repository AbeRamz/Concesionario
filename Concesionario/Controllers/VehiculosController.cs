using Concesionario.Data;
using Concesionario.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Concesionario.Controllers
{
    [Authorize]
    public class VehiculosController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;

        public VehiculosController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        //Lista
        [AllowAnonymous]
        public IActionResult Index(string? tipo)
        {
            var vehiculos = _context.Vehiculos.AsQueryable();

            if (!string.IsNullOrEmpty(tipo))
                vehiculos = vehiculos.Where(v => v.Tipo == tipo);

            ViewBag.Tipo = tipo;

            return View(vehiculos.ToList());
        }

        //Details
        [AllowAnonymous]
        public IActionResult Details(int id)
        {
            var vehiculo = _context.Vehiculos
                .Include(v => v.Marca)
                .FirstOrDefault(v => v.Id == id);

            if (vehiculo == null)
                return NotFound();

            ViewBag.WhatsAppLink = GenerarWhatsAppLink(vehiculo);

            return View(vehiculo);
        }

        //Cotizar WhatsApp
        private string GenerarWhatsAppLink(Vehiculo v)
        {
            string numero = "5214494025962";

            string marca = v.Marca?.Nombre ?? "Sin marca";
            string modelo = v.Modelo ?? "Sin modelo";
            string year = v.Year?.ToString() ?? "N/A";
            string precio = v.Precio?.ToString("C") ?? "N/A";

            string mensaje =
                 $"Hola, quiero cotizar este vehículo:\n" +
                 $"Marca: {v.Marca?.Nombre}\n" +
                 $"Modelo: {modelo}\n" +
                 $"Año: {year}\n" +
                 $"Precio: {precio}\n\n" +
                 $"Me gustaría más información.";

            string encoded = Uri.EscapeDataString(mensaje);

            return $"https://wa.me/{numero}?text={encoded}";
        }

        //Create
        [Authorize(Roles = "Admin,SuperAdmin")]
        public IActionResult Create()
        {
            CargarMarcas();
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> Create(Vehiculo vehiculo)
        {
            if (!ModelState.IsValid)
            {
                CargarMarcas();
                return View(vehiculo);
            }

            if (vehiculo.ImagenFile != null)
                vehiculo.ImagenUrl = await GuardarImagen(vehiculo.ImagenFile);

            _context.Add(vehiculo);
            await _context.SaveChangesAsync();

            TempData["msg"] = "Vehículo guardado correctamente";
            return RedirectToAction("Index", "Home");
        }

        //Edit
        [Authorize(Roles = "Admin,SuperAdmin")]
        public IActionResult Edit(int id)
        {
            var vehiculo = _context.Vehiculos.Find(id);
            if (vehiculo == null) return NotFound();

            CargarMarcas();
            return View(vehiculo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> Edit(int id, Vehiculo vehiculo, string? tipo)
        {
            if (id != vehiculo.Id) return NotFound();

            if (!ModelState.IsValid)
            {
                CargarMarcas();
                return View(vehiculo);
            }


            var vehiculoBD = await _context.Vehiculos.FindAsync(id);
            if (vehiculoBD == null) return NotFound();

            // actualizar campos
            vehiculoBD.MarcaId = vehiculo.MarcaId;
            vehiculoBD.Modelo = vehiculo.Modelo;
            vehiculoBD.Tipo = vehiculo.Tipo;
            vehiculoBD.Year = vehiculo.Year;
            vehiculoBD.Estatus = vehiculo.Estatus;
            vehiculoBD.Precio = vehiculo.Precio;

            // imagen
            if (vehiculo.ImagenFile != null)
                vehiculoBD.ImagenUrl = await GuardarImagen(vehiculo.ImagenFile);

            await _context.SaveChangesAsync();

            TempData["msg"] = "Vehículo actualizado";
            return RedirectToAction("Index", new { tipo });
        }

        //Delete
        [Authorize(Roles = "Admin,SuperAdmin")]
        public IActionResult Delete(int id)
        {
            var vehiculo = _context.Vehiculos.Find(id);
            return vehiculo == null ? NotFound() : View(vehiculo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> DeleteConfirmed(int id, string? tipo)
        {
            var vehiculo = await _context.Vehiculos.FindAsync(id);
            if (vehiculo == null) return NotFound();

            EliminarImagen(vehiculo.ImagenUrl);

            _context.Vehiculos.Remove(vehiculo);
            await _context.SaveChangesAsync();

            TempData["msg"] = "Vehículo eliminado";
            return RedirectToAction("Index", new { tipo });
        }

        //Helpers
        private void CargarMarcas()
        {
            ViewBag.Marcas = new SelectList(_context.Marcas, "Id", "Nombre");
        }

        private async Task<string> GuardarImagen(IFormFile archivo)
        {
            string carpeta = Path.Combine(_env.WebRootPath, "img/vehiculos");

            if (!Directory.Exists(carpeta))
                Directory.CreateDirectory(carpeta);

            string nombre = Guid.NewGuid() + Path.GetExtension(archivo.FileName);
            string ruta = Path.Combine(carpeta, nombre);

            using var stream = new FileStream(ruta, FileMode.Create);
            await archivo.CopyToAsync(stream);

            return "/img/vehiculos/" + nombre;
        }

        private void EliminarImagen(string? url)
        {
            if (string.IsNullOrEmpty(url)) return;

            var ruta = Path.Combine(_env.WebRootPath, url.TrimStart('/'));

            if (System.IO.File.Exists(ruta))
                System.IO.File.Delete(ruta);
        }
    }
}