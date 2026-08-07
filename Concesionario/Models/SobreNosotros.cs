using Microsoft.Identity.Client;
using System.ComponentModel.DataAnnotations;

namespace Concesionario.Models
{
    public class SobreNosotros
    {
        public int Id { get; set; }

        [Required]
        [StringLength(500)]
        public string Mision {  get; set; }

        [Required]
        [StringLength(500)]
        public string Vision { get; set; }

        [Required]
        public string Valores { get; set; }
    }
}
