using System.ComponentModel.DataAnnotations;

namespace Concesionario.Models
{
    public class Color
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El nombre del color es obligatorio")]
        public string Nombre { get; set; }

        public string? CodigoHex { get; set; }
    }
}