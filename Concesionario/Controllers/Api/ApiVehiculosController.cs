using Concesionario.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Swashbuckle.AspNetCore.Annotations;

namespace Concesionario.Controllers
{
    [ApiController]
    [Route("api/vehiculos")]
    [Produces("application/json")]
    public class ApiVehiculosController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ApiVehiculosController(AppDbContext context)
        {
            _context = context;
        }

        /// <summary>Obtiene todos los vehículos disponibles</summary>
        [HttpGet]
        [SwaggerOperation(Summary = "Lista todos los vehículos", Description = "Devuelve el catálogo completo de vehículos con su marca.")]
        [SwaggerResponse(200, "Lista de vehículos obtenida correctamente")]
        public async Task<IActionResult> GetAll()
        {
            var vehiculos = await _context.Vehiculos
                .Include(v => v.Marca)
                .Select(v => new {
                    v.Id,
                    v.Modelo,
                    v.Year,
                    v.Precio,
                    v.Tipo,
                    v.Estatus,
                    Marca = v.Marca != null ? v.Marca.Nombre : null
                })
                .ToListAsync();

            return Ok(new { success = true, total = vehiculos.Count, data = vehiculos });
        }

        /// <summary>Obtiene un vehículo por su ID</summary>
        [HttpGet("{id}")]
        [SwaggerOperation(Summary = "Obtiene un vehículo por ID", Description = "Devuelve los detalles de un vehículo específico.")]
        [SwaggerResponse(200, "Vehículo encontrado")]
        [SwaggerResponse(404, "Vehículo no encontrado")]
        public async Task<IActionResult> GetById(int id)
        {
            var vehiculo = await _context.Vehiculos
                .Include(v => v.Marca)
                .Where(v => v.Id == id)
                .Select(v => new {
                    v.Id,
                    v.Modelo,
                    v.Year,
                    v.Precio,
                    v.Tipo,
                    v.Estatus,
                    Marca = v.Marca != null ? v.Marca.Nombre : null
                })
                .FirstOrDefaultAsync();

            if (vehiculo == null)
                return NotFound(new { success = false, message = "Vehículo no encontrado." });

            return Ok(new { success = true, data = vehiculo });
        }

        /// <summary>Busca vehículos con filtros</summary>
        [HttpGet("buscar")]
        [SwaggerOperation(Summary = "Busca vehículos con filtros", Description = "Permite filtrar por texto, tipo, marca, precio, estado y año.")]
        [SwaggerResponse(200, "Resultados de búsqueda obtenidos correctamente")]
        public async Task<IActionResult> Buscar(
            string? texto,
            string? tipo,
            string? marca,
            decimal? precioMin,
            decimal? precioMax,
            string? estado,
            int? year)
        {
            var query = _context.Vehiculos
                .Include(v => v.Marca)
                .AsQueryable();

            if (!string.IsNullOrEmpty(tipo))
                query = query.Where(v => v.Tipo == tipo);

            if (!string.IsNullOrEmpty(marca))
                query = query.Where(v => v.Marca != null && v.Marca.Nombre.ToLower() == marca.ToLower());

            if (!string.IsNullOrEmpty(texto))
                query = query.Where(v =>
                    (v.Marca != null && v.Marca.Nombre.ToLower().Contains(texto.ToLower())) ||
                    v.Modelo.ToLower().Contains(texto.ToLower()));

            if (precioMin.HasValue)
                query = query.Where(v => v.Precio >= precioMin);

            if (precioMax.HasValue)
                query = query.Where(v => v.Precio <= precioMax);

            if (!string.IsNullOrEmpty(estado))
                query = query.Where(v => v.Estatus != null && v.Estatus.ToLower() == estado.ToLower());

            if (year.HasValue)
                query = query.Where(v => v.Year == year.Value);

            var resultado = await query
                .Select(v => new {
                    v.Id,
                    v.Modelo,
                    v.Year,
                    v.Precio,
                    v.Tipo,
                    v.Estatus,
                    Marca = v.Marca != null ? v.Marca.Nombre : null
                })
                .ToListAsync();

            return Ok(new { success = true, total = resultado.Count, data = resultado });
        }

        /// <summary>Obtiene todas las marcas disponibles</summary>
        [HttpGet("marcas")]
        [SwaggerOperation(Summary = "Lista todas las marcas", Description = "Devuelve el catálogo de marcas de vehículos disponibles.")]
        [SwaggerResponse(200, "Lista de marcas obtenida correctamente")]
        public async Task<IActionResult> GetMarcas()
        {
            var marcas = await _context.Marcas
                .Select(m => new { m.Id, m.Nombre })
                .ToListAsync();

            return Ok(new { success = true, total = marcas.Count, data = marcas });
        }
    }
}