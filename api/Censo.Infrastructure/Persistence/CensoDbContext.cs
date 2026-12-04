using Censo.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Censo.Infrastructure.Persistence;

public class CensoDbContext : DbContext
{
    public CensoDbContext(DbContextOptions<CensoDbContext> options) : base(options)
    {
    }

    public DbSet<Persona> Personas => Set<Persona>();
    public DbSet<Sector> Sectores => Set<Sector>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CensoDbContext).Assembly);
    }
}

