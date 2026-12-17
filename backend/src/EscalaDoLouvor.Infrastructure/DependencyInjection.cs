using EscalaDoLouvor.Application.Abstractions;
using EscalaDoLouvor.Infrastructure.Excel;
using EscalaDoLouvor.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EscalaDoLouvor.Infrastructure;

/// <summary>Registro da persistência (EF Core + PostgreSQL) e do exportador Excel.</summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string connectionString)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(connectionString).UseSnakeCaseNamingConvention());

        services.AddScoped<IHinoRepository, HinoRepository>();
        services.AddScoped<IMusicoRepository, MusicoRepository>();
        services.AddScoped<IEscalaRepository, EscalaRepository>();
        services.AddScoped<IRespostaVoluntarioRepository, RespostaVoluntarioRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddSingleton<IExcelExporter, ClosedXmlExcelExporter>();

        return services;
    }
}
