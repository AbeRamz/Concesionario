using Concesionario.Data;
using Concesionario.Models;
using Microsoft.AspNetCore.Identity;

public static class DbInitializer
{
    public static void SeedSuperAdmin(AppDbContext context)
    {
        // Verifica si ya existe
        if (!context.Usuarios.Any(u => u.Rol == "SuperAdmin"))
        {
            var hasher = new PasswordHasher<Usuario>();

            var superAdmin = new Usuario
            {
                Name = "SuperAdmin",
                Email = "super@admin.com",
                Telefono = "0000000000",
                Rol = "SuperAdmin",
                MFA_Activo = false
            };

            superAdmin.Contraseña = hasher.HashPassword(superAdmin, "TuPasswordSegura123!");

            context.Usuarios.Add(superAdmin);
            context.SaveChanges();

            Console.WriteLine("SuperAdmin creado automáticamente");
        }
    }
}