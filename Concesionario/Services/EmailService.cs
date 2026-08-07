using System.Net;
using System.Net.Mail;

public class EmailService
{
    private readonly IConfiguration _config;

    public EmailService(IConfiguration config)
    {
        _config = config;
    }

    //Enviar Otp
    public void EnviarOtp(string destino, string codigo)
    {
        var email = _config["EmailSettings:Email"];
        var password = _config["EmailSettings:Password"];
        var host = _config["EmailSettings:Host"];
        var port = int.Parse(_config["EmailSettings:Port"]);

        var smtp = new SmtpClient(host, port)
        {
            Credentials = new NetworkCredential(email, password),
            EnableSsl = true
        };

        var mensaje = new MailMessage
        {
            From = new MailAddress(email),
            Subject = "Código OTP - Concesionario",
            Body = $"Tu código OTP es: {codigo}",
            IsBodyHtml = false
        };

        mensaje.To.Add(destino);
        smtp.Send(mensaje);
    }

    //Enviar Correo
    public void EnviarCorreo(string destino, string asunto, string cuerpo)
    {
        var email = _config["EmailSettings:Email"];
        var password = _config["EmailSettings:Password"];
        var host = _config["EmailSettings:Host"];
        var port = int.Parse(_config["EmailSettings:Port"]);

        var smtp = new SmtpClient(host, port)
        {
            Credentials = new NetworkCredential(email, password),
            EnableSsl = true
        };

        var mensaje = new MailMessage
        {
            From = new MailAddress(email),
            Subject = asunto,
            Body = cuerpo,
            IsBodyHtml = true
        };

        mensaje.To.Add(destino);
        smtp.Send(mensaje);
    }
}