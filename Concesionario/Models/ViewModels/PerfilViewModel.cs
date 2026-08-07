using System.ComponentModel.DataAnnotations;

namespace Concesionario.Models.ViewModels
{
    public class PerfilViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio")] 
        public string Name { get; set; }

        [Required]
        [EmailAddress]
        public string Email { get; set; }
        public string Telefono { get; set; }
        public string Rol {  get; set; }
    }
}
