using Concesionario.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Concesionario.Controllers
{
    [ApiController]
    [Route("api/reportes")]
    public class ReportesApiController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ReportesApiController(AppDbContext context)
        {
            _context = context;
        }

        //Vehículos por tipo
        [HttpGet("vehiculos-por-tipo")]
        public async Task<IActionResult> VehiculosPorTipo()
        {
            var data = await _context.Vehiculos
                .GroupBy(v => v.Tipo)
                .Select(g => new {
                    Tipo = g.Key,
                    Cantidad = g.Count(),
                    PrecioPromedio = g.Average(v => v.Precio),
                    PrecioMin = g.Min(v => v.Precio),
                    PrecioMax = g.Max(v => v.Precio)
                })
                .ToListAsync();

            return Ok(data);
        }

        //Precio promedio general
        [HttpGet("precio-promedio")]
        public async Task<IActionResult> PrecioPromedio()
        {
            var promedio = await _context.Vehiculos
                .AverageAsync(v => v.Precio);

            return Ok(new { promedio });
        }

        //Precio promedio por tipo
        [HttpGet("precio-promedio-por-tipo")]
        public async Task<IActionResult> PrecioPromedioPorTipo()
        {
            var data = await _context.Vehiculos
                .GroupBy(v => v.Tipo)
                .Select(g => new {
                    Tipo = g.Key,
                    Promedio = g.Average(v => v.Precio)
                })
                .ToListAsync();

            return Ok(data);
        }

        //Vehículos por estado
        [HttpGet("vehiculos-por-estado")]
        public async Task<IActionResult> VehiculosPorEstado()
        {
            var data = await _context.Vehiculos
                .GroupBy(v => v.Estatus)
                .Select(g => new {
                    Estado = g.Key,
                    Cantidad = g.Count()
                })
                .ToListAsync();

            return Ok(data);
        }

        //Vehículos más recientes
        [HttpGet("recientes")]
        public async Task<IActionResult> Recientes()
        {
            var data = await _context.Vehiculos
                .OrderByDescending(v => v.Id)
                .Take(5)
                .Include(v => v.Marca)
                .ToListAsync();

            return Ok(data);
        }
    }
}