using Concesionario.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

public class AccountController : Controller
{
    private readonly AppDbContext _context;

    public AccountController(AppDbContext context)
    {
        _context = context;
    }

    public IActionResult Index()
    {
        var sesiones = _context.SesionesUsuarios.ToList();
        return View(sesiones);
    }

    //Ver sesiones activas
    [Authorize]
    [HttpGet] public async Task<IActionResult> Sesiones() { 
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value; 

        var sesiones = _context.SesionesUsuarios.ToList(); 
        return View(sesiones); 
    }

    //Cerrar sesión remota
    [Authorize]
    [HttpPost]
    public async Task<IActionResult> CerrarSesionRemota(int id)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        var sesion = await _context.SesionesUsuarios
            .FirstOrDefaultAsync(s => s.Id == id && s.UsuarioId == userId);

        if (sesion == null)
            return NotFound();

        sesion.Activa = false;

        await _context.SaveChangesAsync();

        return RedirectToAction("Sesiones");
    }
}