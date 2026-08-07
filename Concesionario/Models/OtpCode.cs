namespace Concesionario.Models
{
    public class OtpCode
    {
        public int Id { get; set; }
        public string UserId { get; set; }
        public string Codigo { get; set; }
        public DateTime Expiracion { get; set; }
        public bool Usado { get; set; }
        public int Intentos { get; set; } = 0;
    }
}
