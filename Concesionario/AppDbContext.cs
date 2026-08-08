using Microsoft.EntityFrameworkCore;
using Concesionario.Models;
using Microsoft.EntityFrameworkCore.Internal;
using System.Diagnostics.Contracts;

namespace Concesionario.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) 
            : base(options)
        {
        }
        public DbSet<Vehiculo> Vehiculos { get; set; }
        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<CarruselItem> CarruselItems { get; set; }
        public DbSet<TipoVehiculo> TiposVehiculos { get; set; }
        public DbSet<Marca> Marcas { get; set; }
        public DbSet<OtpCode> OtpCodes { get; set; }
        public DbSet<SesionUsuario> SesionesUsuarios { get; set; }
        public DbSet<MFARequest> MFARequests { get; set; }
        public DbSet<Auditoria> Auditorias { get; set; }
        public DbSet<SobreNosotros> SobreNosotros { get; set; }
        public DbSet<Color> Colores {  get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Vehiculo>()
                .Property(v => v.Precio)
                .HasPrecision(10, 2);
        }

    }
}
