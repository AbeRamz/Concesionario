using Concesionario.Data;
using Concesionario.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Concesionario.Controllers
{
    [Authorize(Roles = "Admin,SuperAdmin")]
    public class ColoresController : Controller
    {
        private readonly AppDbContext _context;

        public ColoresController(AppDbContext context)
        {
            _context = context;
        }

        //Index
        public async Task<IActionResult> Index()
        {
            var colores = await _context.Colores.ToListAsync();
            return View(colores);
        }

        //Crear
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Color model)
        {
            if (!ModelState.IsValid)
                return View(model);

            _context.Colores.Add(model);
            await _context.SaveChangesAsync();

            TempData["msg"] = "Color agregado correctamente.";
            return RedirectToAction("Index");
        }

        //Editar
        public async Task<IActionResult> Edit(int id)
        {
            var color = await _context.Colores.FindAsync(id);
            if (color == null) return NotFound();
            return View(color);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Color model)
        {
            if (!ModelState.IsValid)
                return View(model);

            _context.Colores.Update(model);
            await _context.SaveChangesAsync();

            TempData["msg"] = "Color actualizado correctamente.";
            return RedirectToAction("Index");
        }

        //Eliminar
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var color = await _context.Colores.FindAsync(id);
            if (color == null) return NotFound();

            _context.Colores.Remove(color);
            await _context.SaveChangesAsync();

            TempData["msg"] = "Color eliminado correctamente.";
            return RedirectToAction("Index");
        }
    }
}