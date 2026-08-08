using System.ComponentModel.DataAnnotations;

namespace Concesionario.Models
{
    public class Usuario
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "El nombre de usuario es obligatorio")]
        public string Name { get; set; }

        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        [ValidacionPassword]
        public string Contraseña { get; set; }
        
        public string Telefono { get; set; }

        public string Rol { get; set; } = "Usuario";

        public string? RefreshToken { get; set; }

        public DateTime? RefreshTokenExpiryTime { get; set; }

        public bool MFA_Activo { get; set; } = false;

        public ICollection<SesionUsuario>? Sesiones { get; set; }

        //Recuperar Contraseña
        public bool EmailConfirmado { get; set; } = false;
        public string? TokenConfirmacion { get; set; }
        public string? TokenRecuperación { get; set; }
        public DateTime? TokenRecuperacionExpira { get; set; }
    }
}
