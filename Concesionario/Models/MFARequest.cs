using System.ComponentModel.DataAnnotations;

namespace Concesionario.Models
{
    public class MFARequest
    {
        public int Id { get; set; }

        [Required]
        public int UsuarioId { get; set; }
        public Usuario Usuario { get; set; }

        [Required]
        public bool SolicitudDesactivación { get; set; } = true;
        public DateTime FechaSolicitud {  get; set; } = DateTime.Now;
        public bool Procesada { get; set; } = false;
    }
}
