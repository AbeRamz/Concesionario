using Concesionario.Data;
using Concesionario.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Concesionario.Controllers
{
    [Authorize]
    public class SobreNosotrosController : Controller
    {
        private readonly AppDbContext _context;

        public SobreNosotrosController(AppDbContext context)
        {
            _context = context;
        }

        //Index
        [AllowAnonymous]
        public async Task<IActionResult> Seccion(string tipo)
        {
            var data = await _context.SobreNosotros.FirstOrDefaultAsync();

            // fallback por si no viene nada
            tipo = tipo ?? "Mision";

            string titulo, contenido, icono, color;

            switch (tipo)
            {
                case "Mision":
                    titulo = "Nuestra Misión";
                    contenido = data?.Mision ?? "No hay información disponible.";
                    icono = "bi-bullseye";
                    color = "primary";
                    break;

                case "Vision":
                    titulo = "Nuestra Visión";
                    contenido = data?.Vision ?? "No hay información disponible.";
                    icono = "bi-eye";
                    color = "success";
                    break;

                case "Valores":
                    titulo = "Nuestros Valores";
                    contenido = data?.Valores ?? "No hay información disponible.";
                    icono = "bi-gem";
                    color = "warning";
                    break;

                default:
                    titulo = "Información";
                    contenido = "No disponible";
                    icono = "bi-info-circle";
                    color = "secondary";
                    break;
            }

            ViewBag.Titulo = titulo;
            ViewBag.Contenido = contenido;
            ViewBag.Icono = icono;
            ViewBag.Color = color;

            return View();
        }

        //Edit
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> Edit()
        {
            var data = await _context.SobreNosotros.FirstOrDefaultAsync();
            if (data == null)
            {
                data = new SobreNosotros();
            }
            return View(data);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,SuperAdmin")]
        public async Task<IActionResult> Edit(SobreNosotros model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var existing = await _context.SobreNosotros.FirstOrDefaultAsync();

            if (existing == null)
            {
                _context.SobreNosotros.Add(model);
            }
            else
            {
                existing.Mision=model.Mision;
                existing.Vision=model.Vision;
                existing.Valores=model.Valores;
            }

            await _context.SaveChangesAsync();

            TempData["success"] = "Información Actualizada correctamente";
            return RedirectToAction("Seccion", new { tipo = "Mision" });
        }

    }
}
