using Censo.Application.Interfaces;
using Censo.Domain.Entities;
using Censo.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Censo.Infrastructure.Persistence;

public static class DataSeeder
{
    public static async Task SeedAsync(CensoDbContext context, IPasswordHasher passwordHasher, CancellationToken cancellationToken = default)
    {
        if (context.Database.IsSqlServer())
        {
            await context.Database.MigrateAsync(cancellationToken);
        }
        else
        {
            await context.Database.EnsureCreatedAsync(cancellationToken);
        }

        if (!await context.Sectores.AnyAsync(cancellationToken))
        {
            var sectores = new List<Sector>
            {
                new() { Nombre = "Central" },
                new() { Nombre = "Norte" },
                new() { Nombre = "Sur" },
                new() { Nombre = "Este" },
                new() { Nombre = "Oeste" },
                new() { Nombre = "Bordo" }
            };

            await context.Sectores.AddRangeAsync(sectores, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
        }

        if (!await context.Usuarios.AnyAsync(cancellationToken))
        {
            var usuarios = new List<Usuario>
            {
                new()
                {
                    NombreCompleto = "Administrador General",
                    NombreUsuario = "admin",
                    PasswordHash = passwordHasher.Hash("Admin2026!"),
                    Rol = RolUsuario.Administrador
                },
                new()
                {
                    NombreCompleto = "María Fernanda López",
                    NombreUsuario = "encuestador1",
                    PasswordHash = passwordHasher.Hash("Censo2026!"),
                    Rol = RolUsuario.Encuestador
                },
                new()
                {
                    NombreCompleto = "Carlos Eduardo Mejía",
                    NombreUsuario = "encuestador2",
                    PasswordHash = passwordHasher.Hash("Censo2026!"),
                    Rol = RolUsuario.Encuestador
                }
            };

            await context.Usuarios.AddRangeAsync(usuarios, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
        }
    }
}
