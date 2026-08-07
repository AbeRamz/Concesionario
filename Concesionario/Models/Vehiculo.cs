using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Concesionario.Models
{
    public class Vehiculo
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Debes de asignar una marca")]
        public int MarcaId { get; set; }
        public Marca? Marca { get; set; }

        [Required(ErrorMessage = "Debes de asignar el modelo")]
        [StringLength(50)]
        public string Modelo { get; set; }

        [Required(ErrorMessage = "Debes de asignar un tipo")]
        public string Tipo { get; set; }

        [Required(ErrorMessage = "Debes de asignar el año")]
        [Range(1900, 2100)]
        public int? Year { get; set; }

        public string Estatus { get; set; }

        [Required(ErrorMessage = "Debes de ingresar un precio")]
        [Range(0, 200000000, ErrorMessage = "El precio debe ser mayor a 0.")]
        [Precision(18, 2)]
        public decimal? Precio { get; set; }

        public string? ImagenUrl { get; set; }

        [NotMapped]
        public IFormFile? ImagenFile { get; set; }
    }
}
