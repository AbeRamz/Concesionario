using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Concesionario.Models
{
    public class Marca
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string Nombre { get; set; }

        public string? ImagenUrl {  get; set; }

        [NotMapped]
        public DateTime FechaRegisro { get; set; } = DateTime.Now;
    }
}
