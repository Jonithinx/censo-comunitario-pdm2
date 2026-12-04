using Censo.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Censo.Infrastructure.Persistence.Configurations;

public class PersonaConfiguration : IEntityTypeConfiguration<Persona>
{
    public void Configure(EntityTypeBuilder<Persona> builder)
    {
        builder.ToTable("Personas");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();

        builder.Property(p => p.Dni)
            .IsRequired()
            .HasMaxLength(15);

        builder.HasIndex(p => p.Dni)
            .IsUnique();

        builder.Property(p => p.Nombres)
            .IsRequired()
            .HasMaxLength(80);

        builder.Property(p => p.Apellidos)
            .IsRequired()
            .HasMaxLength(80);

        builder.Property(p => p.FechaNacimiento)
            .IsRequired();

        builder.Property(p => p.Sexo)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(p => p.Telefono)
            .HasMaxLength(9);

        builder.Property(p => p.Direccion)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(p => p.FotoBase64)
            .IsRequired();

        builder.Property(p => p.FechaRegistro)
            .IsRequired();

        builder.Property(p => p.FechaModificacion)
            .IsRequired();

        builder.Property(p => p.Eliminado)
            .IsRequired()
            .HasDefaultValue(false);

        builder.HasOne(p => p.Sector)
            .WithMany(s => s.Personas)
            .HasForeignKey(p => p.SectorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.RegistradoPor)
            .WithMany(u => u.PersonasRegistradas)
            .HasForeignKey(p => p.RegistradoPorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(p => p.FechaModificacion);
        builder.HasIndex(p => p.SectorId);
        builder.HasIndex(p => p.Eliminado);
    }
}

public class SectorConfiguration : IEntityTypeConfiguration<Sector>
{
    public void Configure(EntityTypeBuilder<Sector> builder)
    {
        builder.ToTable("Sectores");

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Nombre)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(s => s.Nombre)
            .IsUnique();
    }
}

public class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("Usuarios");

        builder.HasKey(u => u.Id);

        builder.Property(u => u.NombreCompleto)
            .IsRequired()
            .HasMaxLength(120);

        builder.Property(u => u.NombreUsuario)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(u => u.NombreUsuario)
            .IsUnique();

        builder.Property(u => u.PasswordHash)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(u => u.Rol)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);
    }
}

