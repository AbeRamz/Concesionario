using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Concesionario.Controllers
{
    public class ReportesController : Controller
    {
        [Authorize(Roles ="Admin, SuperAdmin")]
        public IActionResult Index()
        {
            ViewBag.EsAdmin = User.IsInRole("Admin");
            ViewBag.EsSuperAdmin = User.IsInRole("SuperAdmin");

            return View();
        }
    }
}