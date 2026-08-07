using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Stripe.Checkout;
using Concesionario.Data;
using Microsoft.EntityFrameworkCore;

namespace Concesionario.Controllers
{
    public class PagoController : Controller
    {
        private readonly IConfiguration _configuration;
        private readonly AppDbContext _context;

        public PagoController(IConfiguration configuration, AppDbContext context)
        {
            _configuration = configuration;
            _context = context;
        }

        // Crear sesión de pago para apartar un vehículo
        [Authorize]
        public async Task<IActionResult> ApartarVehiculo(int vehiculoId)
        {
            var vehiculo = await _context.Vehiculos.Include(v => v.Marca).FirstOrDefaultAsync(v => v.Id == vehiculoId);

            if (vehiculo == null)
                return NotFound();

            var domain = $"{Request.Scheme}://{Request.Host}";

            var options = new SessionCreateOptions
            {
                PaymentMethodTypes = new List<string> { "card" },
                LineItems = new List<SessionLineItemOptions>
                {
                    new SessionLineItemOptions
                    {
                        PriceData = new SessionLineItemPriceDataOptions
                        {
                            Currency = "mxn",
                            ProductData = new SessionLineItemPriceDataProductDataOptions
                            {
                                Name = $"Apartar: {vehiculo.Marca?.Nombre} {vehiculo.Modelo}",
                                Description = $"Depósito para apartar el vehículo {vehiculo.Modelo} año {vehiculo.Year}"
                            },
                            UnitAmount = 500000, // $5,000 MXN en centavos
                        },
                        Quantity = 1,
                    }
                },
                Mode = "payment",
                SuccessUrl = $"{domain}/Pago/Exito?vehiculoId={vehiculoId}",
                CancelUrl = $"{domain}/Pago/Cancelado?vehiculoId={vehiculoId}",
            };

            var service = new SessionService();
            var session = await service.CreateAsync(options);

            return Redirect(session.Url);
        }

        // Pago exitoso
        public async Task<IActionResult> Exito(int vehiculoId)
        {
            var vehiculo = await _context.Vehiculos.Include(v => v.Marca).FirstOrDefaultAsync(v => v.Id == vehiculoId);
            ViewBag.Vehiculo = vehiculo;
            return View();
        }

        // Pago cancelado
        public async Task<IActionResult> Cancelado(int vehiculoId)
        {
            var vehiculo = await _context.Vehiculos.Include(v => v.Marca).FirstOrDefaultAsync(v => v.Id == vehiculoId);
            ViewBag.Vehiculo = vehiculo;
            return View();
        }
    }
}