using Concesionario.Data;
using Concesionario.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Concesionario.Controllers
{
    [Authorize]
    public class MarcasController : Controller
    {
       private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;

        public MarcasController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        //Index
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var marcas = await _context.Marcas.ToListAsync();
            return View(marcas);
        }

        [Authorize(Roles = "Admin, SuperAdmin")]
        //Crear
        public IActionResult Create()
        {
            return View();
        }

        [Authorize(Roles = "Admin, SuperAdmin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Marca marca, IFormFile imagen)
        {
            // Validación manual de imagen
            if (imagen == null || imagen.Length == 0)
            {
                ModelState.AddModelError("", "Debes subir una imagen");
            }

            // Validar modelo después
            if (!ModelState.IsValid)
                return View(marca);

            string carpeta = Path.Combine(_env.WebRootPath, "img/marcas");

            if (!Directory.Exists(carpeta))
                Directory.CreateDirectory(carpeta);

            string nombreArchivo = Guid.NewGuid().ToString() + Path.GetExtension(imagen.FileName);
            string rutaCompleta = Path.Combine(carpeta, nombreArchivo);

            using (var stream = new FileStream(rutaCompleta, FileMode.Create))
            {
                await imagen.CopyToAsync(stream);
            }

            marca.ImagenUrl = "/img/marcas/" + nombreArchivo;

            _context.Marcas.Add(marca);
            await _context.SaveChangesAsync();

            TempData["Create"] = "Marca creada correctamente";

            return RedirectToAction(nameof(Index));
        }

        //Editar
        [Authorize(Roles = "Admin, SuperAdmin")]
        public async Task<IActionResult> Edit(int id)
        {
            var marca = await _context.Marcas.FindAsync(id);

            if(marca == null)
                return NotFound();

            return View(marca);
        }

        [Authorize(Roles = "Admin, SuperAdmin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Marca marca, IFormFile imagen)
        {
            if (id != marca.Id)
                return NotFound();

            var marcaDB = await _context.Marcas.FindAsync(id);

            if (marcaDB == null)
                return NotFound();

            ModelState.Remove("ImagenUrl");
            ModelState.Remove("imagen");

            if (!ModelState.IsValid)
                return View(marca);

            // Imagen opcional
            if (imagen != null && imagen.Length > 0)
            {
                string carpeta = Path.Combine(_env.WebRootPath, "img/marcas");

                if (!Directory.Exists(carpeta))
                    Directory.CreateDirectory(carpeta);

                string nombreArchivo = Guid.NewGuid().ToString() + Path.GetExtension(imagen.FileName);
                string rutaCompleta = Path.Combine(carpeta, nombreArchivo);

                using (var stream = new FileStream(rutaCompleta, FileMode.Create))
                {
                    await imagen.CopyToAsync(stream);
                }

                // eliminar anterior
                if (!string.IsNullOrEmpty(marcaDB.ImagenUrl))
                {
                    string imagenAnterior = Path.Combine(_env.WebRootPath, marcaDB.ImagenUrl.TrimStart('/'));

                    if (System.IO.File.Exists(imagenAnterior))
                        System.IO.File.Delete(imagenAnterior);
                }

                marcaDB.ImagenUrl = "/img/marcas/" + nombreArchivo;
            }

            marcaDB.Nombre = marca.Nombre;
            await _context.SaveChangesAsync();

            TempData["Update"] = "Marca actualizada correctamente";
            return RedirectToAction(nameof(Index));
        }

        //Eliminar
        [Authorize(Roles = "Admin, SuperAdmin")]
        public async Task<IActionResult> Delete(int id)
        {
            var marca=await _context.Marcas.FindAsync(id);

            if(marca == null)
                return NotFound();

            if (!string.IsNullOrEmpty(marca.ImagenUrl))
            {
                string rutaImagen = Path.Combine(_env.WebRootPath, marca.ImagenUrl.TrimStart('/'));

                if(System.IO.File.Exists(rutaImagen))
                    System.IO.File.Delete(rutaImagen);
            }

            _context.Marcas.Remove(marca);
            await _context.SaveChangesAsync();

            TempData["Delete"] = "Marca eliminada correctamente";
            return RedirectToAction(nameof(Index));
        }
    }
}
