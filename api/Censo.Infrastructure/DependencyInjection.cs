using Censo.Application.Interfaces;
using Censo.Application.Services;
using Censo.Infrastructure.Persistence;
using Censo.Infrastructure.Repositories;
using Censo.Infrastructure.Security;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Censo.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var defaultConnection = configuration.GetConnectionString("DefaultConnection");
        var sqlServerDisponible = ResolverConexionSqlServer(defaultConnection);

        services.AddDbContext<CensoDbContext>(options =>
        {
            if (!string.IsNullOrWhiteSpace(sqlServerDisponible))
            {
                options.UseSqlServer(sqlServerDisponible);
            }
            else
            {
                var sqlitePath = Path.Combine(AppContext.BaseDirectory, "CensoRiveraHernandez.db");
                options.UseSqlite($"Data Source={sqlitePath}");
            }
        });

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));

        services.AddScoped<IPersonaRepository, PersonaRepository>();
        services.AddScoped<ISectorRepository, SectorRepository>();
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();

        services.AddScoped<IPasswordHasher, BcryptPasswordHasher>();
        services.AddScoped<IJwtTokenService, JwtTokenService>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IPersonaService, PersonaService>();
        services.AddScoped<ISectorService, SectorService>();
        services.AddScoped<IReporteService, ReporteService>();

        return services;
    }

    private static string? ResolverConexionSqlServer(string? configuredConnection)
    {
        var candidatas = new List<string>();
        if (!string.IsNullOrWhiteSpace(configuredConnection))
        {
            candidatas.Add(configuredConnection);
        }

        if (OperatingSystem.IsWindows())
        {
            candidatas.Add("Server=(localdb)\\mssqllocaldb;Database=CensoRiveraHernandezDb;Trusted_Connection=True;TrustServerCertificate=True;");
            candidatas.Add("Server=.\\SQLEXPRESS;Database=CensoRiveraHernandezDb;Trusted_Connection=True;TrustServerCertificate=True;");
            candidatas.Add("Server=localhost;Database=CensoRiveraHernandezDb;Trusted_Connection=True;TrustServerCertificate=True;");
        }

        foreach (var cadena in candidatas)
        {
            if (ProbarConexionSqlServer(cadena))
            {
                return cadena;
            }
        }

        return null;
    }

    private static bool ProbarConexionSqlServer(string connectionString)
    {
        try
        {
            var builder = new SqlConnectionStringBuilder(connectionString)
            {
                ConnectTimeout = 2,
                InitialCatalog = "master"
            };
            using var connection = new SqlConnection(builder.ConnectionString);
            connection.Open();
            return true;
        }
        catch
        {
            return false;
        }
    }
}
