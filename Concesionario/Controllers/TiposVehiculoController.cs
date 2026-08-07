using Concesionario.Data;
using Concesionario.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Concesionario.Controllers
{
    [Authorize]
    public class TiposVehiculoController : Controller
    {
        private readonly AppDbContext _context;

        public TiposVehiculoController(AppDbContext context)
        {
            _context = context;
        }

        //Index
        [AllowAnonymous]
        public IActionResult Index()
        {
            var tipos = _context.TiposVehiculos.ToList();
            return View(tipos);
        }

        [Authorize(Roles = "Admin,SuperAdmin")]
        public IActionResult Create()
        {
            return View();
        }

        //Create
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpPost]
        public IActionResult Create(TipoVehiculo tipo, IFormFile imagenArchivo)
        {
            if (ModelState.IsValid)
            {
                if (imagenArchivo != null && imagenArchivo.Length > 0)
                {
                    var carpeta = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/imagenes/tipos");

                    if (!Directory.Exists(carpeta))
                    {
                        Directory.CreateDirectory(carpeta);
                    }

                    var nombreArchivo = Guid.NewGuid().ToString() + Path.GetExtension(imagenArchivo.FileName);
                    var rutaCompleta = Path.Combine(carpeta, nombreArchivo);

                    using (var stream = new FileStream(rutaCompleta, FileMode.Create))
                    {
                        imagenArchivo.CopyTo(stream);
                    }

                    tipo.ImagenUrl = "/imagenes/tipos/" + nombreArchivo;
                }

                _context.TiposVehiculos.Add(tipo);
                _context.SaveChanges();

                TempData["Success"] = "Tipo de vehiculo creado correctamente";
                return RedirectToAction("Index", "Home");
            }
            return View(tipo);
        }

        //Delete
        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpPost]
        public IActionResult Delete(int id)
        {
            var tipo = _context.TiposVehiculos.Find(id);

            if (tipo == null)
                return NotFound();

            var tieneVehiculos = _context.Vehiculos.Any(v => v.Tipo == tipo.Nombre);

            if (tieneVehiculos)
            {
                TempData["Error"] = "No se puede eliminar porque tiene vehículos asociados.";
                return RedirectToAction("Index", "Home");
            }

            // Eliminar imagen del servidor
            if (!string.IsNullOrEmpty(tipo.ImagenUrl))
            {
                var rutaImagen = Path.Combine(
                    Directory.GetCurrentDirectory(),
                    "wwwroot",
                    tipo.ImagenUrl.TrimStart('/')
                );

                if (System.IO.File.Exists(rutaImagen))
                {
                    System.IO.File.Delete(rutaImagen);
                }
            }

            _context.TiposVehiculos.Remove(tipo);
            _context.SaveChanges();

            TempData["Success"] = "Tipo de vehiculo Eliminado correctamente";
            return RedirectToAction("Index", "Home");
        }

        //Editar
        [Authorize(Roles = "Admin,SuperAdmin")]
        public IActionResult Edit(int id)
        {
            var tipo = _context.TiposVehiculos.Find(id);

            if (tipo == null)
                return NotFound();

            return View(tipo);
        }

        [Authorize(Roles = "Admin,SuperAdmin")]
        [HttpPost]
        public IActionResult Edit(TipoVehiculo tipo, IFormFile? imagenArchivo)
        {
            var tipoDb = _context.TiposVehiculos.Find(tipo.Id);

            if (tipoDb == null)
                return NotFound();

            if (ModelState.IsValid)
            {
                tipoDb.Nombre = tipo.Nombre;
                tipoDb.Descripcion = tipo.Descripcion;

                if (imagenArchivo != null && imagenArchivo.Length > 0)
                {
                    // eliminar imagen anterior
                    if (!string.IsNullOrEmpty(tipoDb.ImagenUrl))
                    {
                        var rutaAnterior = Path.Combine(
                            Directory.GetCurrentDirectory(),
                            "wwwroot",
                            tipoDb.ImagenUrl.TrimStart('/')
                        );

                        if (System.IO.File.Exists(rutaAnterior))
                        {
                            System.IO.File.Delete(rutaAnterior);
                        }
                    }

                    // guardar nueva imagen
                    var carpeta = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/imagenes/tipos");

                    var nombreArchivo = Guid.NewGuid().ToString() + Path.GetExtension(imagenArchivo.FileName);
                    var rutaCompleta = Path.Combine(carpeta, nombreArchivo);

                    using (var stream = new FileStream(rutaCompleta, FileMode.Create))
                    {
                        imagenArchivo.CopyTo(stream);
                    }

                    tipoDb.ImagenUrl = "/imagenes/tipos/" + nombreArchivo;
                }

                _context.SaveChanges();
                TempData["Success"] = "Tipo de auto editado correctamente";
                return RedirectToAction("Index", "Home");
            }
            return View(tipo);
        }
    }
}
