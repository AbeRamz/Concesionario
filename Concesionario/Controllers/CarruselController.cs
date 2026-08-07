using Concesionario.Data;
using Concesionario.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

[Authorize]
public class CarruselController : Controller
{
    private readonly AppDbContext _context;

    public CarruselController(AppDbContext context)
    {
        _context = context;
    }

    [AllowAnonymous]
    public IActionResult Index()
    {
        var items = _context.CarruselItems
            .OrderBy(c => c.Orden)
            .ToList();

        return View(items);
    }

    //Crear
    [Authorize(Roles = "Admin,SuperAdmin")]
    public IActionResult Create()
    {
        return View();
    }

    [Authorize(Roles = "Admin,SuperAdmin")]
    [HttpPost]
    public async Task<IActionResult> Create(CarruselItem model, IFormFile imagenArchivo)
    {
        if (imagenArchivo == null || imagenArchivo.Length == 0)
        {
            ModelState.AddModelError("", "Debe seleccionar una imagen.");
            return View(model);
        }

        string carpeta = Path.Combine(Directory.GetCurrentDirectory(),
            "wwwroot/images/carrusel");

        if (!Directory.Exists(carpeta))
            Directory.CreateDirectory(carpeta);

        string nombreArchivo = Guid.NewGuid().ToString() +
            Path.GetExtension(imagenArchivo.FileName);

        string rutaCompleta = Path.Combine(carpeta, nombreArchivo);

        using (var stream = new FileStream(rutaCompleta, FileMode.Create))
        {
            await imagenArchivo.CopyToAsync(stream);
        }

        model.ImagenUrl = "/images/carrusel/" + nombreArchivo;

        if (!ModelState.IsValid)
            return View(model);

        _context.Add(model);
        await _context.SaveChangesAsync();

        return RedirectToAction("Index", "Home");
    }

    [Authorize(Roles = "Admin,SuperAdmin")]
    //Delete
    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var item = await _context.CarruselItems.FindAsync(id);

        if (item == null)
            return NotFound();

        if (!string.IsNullOrEmpty(item.ImagenUrl))
        {
            string rutaArchivo = Path.Combine(
                Directory.GetCurrentDirectory(),
                "wwwroot",
                item.ImagenUrl.TrimStart('/')
            );

            if (System.IO.File.Exists(rutaArchivo))
            {
                System.IO.File.Delete(rutaArchivo);
            }
        }

        _context.CarruselItems.Remove(item);
        await _context.SaveChangesAsync();

        return RedirectToAction("Index", "Home");
    }
}