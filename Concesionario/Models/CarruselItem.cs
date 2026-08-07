namespace Concesionario.Models
{
    public class CarruselItem
    {
        public int Id { get; set; }
        public string? ImagenUrl { get; set; }
        public string? Titulo { get; set; }
        public string? Descripción { get; set; }
        public int Orden {  get; set; }
        public bool Activo { get; set; }
    }
}
