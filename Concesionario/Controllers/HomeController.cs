using Concesionario.Data;
using Concesionario.Models;
using Concesionario.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace Concesionario.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly AppDbContext _context;

        public HomeController(ILogger<HomeController> logger, AppDbContext context)
        {
            _context = context;
            _logger = logger;
        }

        public IActionResult Index()
        {
            var viewModel = new HomeViewModel
            {
                CarruselItems = _context.CarruselItems.ToList(),
                TiposVehiculos = _context.TiposVehiculos.ToList()
            };

            return View(viewModel);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        //Errores
        public IActionResult Error404()
        {
            Response.StatusCode = 404;
            return View();
        }

        public IActionResult Error500()
        {
            Response.StatusCode = 500;
            return View();
        }
        public IActionResult ProvocarError()
        {
            throw new Exception("Error 500 de prueba");
        }
    }
}
