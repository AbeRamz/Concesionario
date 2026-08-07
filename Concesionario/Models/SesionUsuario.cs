namespace Concesionario.Models
{
    public class SesionUsuario
    {
        public int Id { get; set; }
        public string UsuarioId { get; set; }
        public string Token { get; set; }
        public string Dispositivo { get; set; }
        public string Ip {  get; set; }
        public DateTime FechaInicio { get; set; }
        public DateTime? FechaExpiracion { get; set; }
        public bool Activa {  get; set; }
        public string Jti { get; set; }
    }
}
