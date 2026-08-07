using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Net.Mail;

namespace Concesionario.Controllers
{
    public class ContactanosController : Controller
    {
        private readonly IConfiguration _config;

        public ContactanosController(IConfiguration config)
        {
            _config = config;
        }

        public IActionResult Correo()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Correo(string mensaje)
        {
            var email = _config["EmailSettings:Email"];
            var password = _config["EmailSettings:Password"];
            var host = _config["EmailSettings:Host"];
            var port = int.Parse(_config["EmailSettings:Port"]);

            var mail = new MailMessage();
            mail.From = new MailAddress(email);
            mail.To.Add(email);
            mail.Subject = "Mensaje desde Concesionario";
            mail.Body = mensaje;

            var smtp = new SmtpClient(host, port)
            {
                Credentials = new NetworkCredential(email, password),
                EnableSsl = true
            };

            smtp.Send(mail);

            TempData["correoSucces"] = "Mensaje enviado correctamente";
            return RedirectToAction("Correo");
        }
    }
}
