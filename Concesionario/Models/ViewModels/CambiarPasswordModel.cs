using System.ComponentModel.DataAnnotations;

namespace Concesionario.Models.ViewModels
{
    public class CambiarPasswordModel
    {
        [Required]
        public string PasswordActual {  get; set; }

        [Required]
        [MinLength(6)]
        public string NuevaPassword { get; set; }

        [Required]
        [Compare("NuevaPassword", ErrorMessage = "Las Contaseñas no coincidencias")]
        public string ConfirmarPassword { get; set; }
    }
}
