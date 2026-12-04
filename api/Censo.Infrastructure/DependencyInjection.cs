using Censo.Application.Interfaces;
using Censo.Application.Services;
using Censo.Infrastructure.Persistence;
using Censo.Infrastructure.Repositories;
using Censo.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Censo.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("No se encontró la cadena de conexión DefaultConnection.");

        services.AddDbContext<CensoDbContext>(options =>
            options.UseSqlServer(connectionString));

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
}

