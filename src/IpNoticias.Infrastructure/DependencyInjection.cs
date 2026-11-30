using IpNoticias.Application.Abstractions;
using IpNoticias.Application.Configuracion;
using IpNoticias.Infrastructure.Archivos;
using IpNoticias.Infrastructure.Configuracion;
using IpNoticias.Infrastructure.Correo;
using IpNoticias.Infrastructure.Persistencia;
using IpNoticias.Infrastructure.Persistencia.Repositorios;
using IpNoticias.Infrastructure.Reportes;
using IpNoticias.Infrastructure.Servicios;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using QuestPDF.Infrastructure;

namespace IpNoticias.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AgregarInfraestructura(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var rutas = RutasApp.Crear(configuration["Datos:Root"]);

        services.AddSingleton(rutas);
        services.AddSingleton<ISqliteConnectionFactory>(
            new SqliteConnectionFactory(rutas.ConnectionString));
        services.AddSingleton<IClock, RelojSistema>();
        services.AddSingleton(CrearZonaHoraria(configuration["ZonaHoraria"]));

        services.AddSingleton(configuration.GetSection("Procesamiento").Get<OpcionesProcesamiento>()
            ?? new OpcionesProcesamiento());
        services.AddSingleton(configuration.GetSection("Monitoreo").Get<OpcionesMonitoreo>()
            ?? new OpcionesMonitoreo());
        services.AddSingleton(configuration.GetSection("Seed").Get<OpcionesSeed>()
            ?? new OpcionesSeed());
        services.AddSingleton(configuration.GetSection("Smtp").Get<OpcionesSmtp>()
            ?? new OpcionesSmtp());

        services.AddScoped<IEmpresaRepository, EmpresaRepository>();
        services.AddScoped<IGrupoRepository, GrupoRepository>();
        services.AddScoped<IPlantillaRepository, PlantillaRepository>();
        services.AddScoped<IInformeRepository, InformeRepository>();
        services.AddScoped<IProgramacionRepository, ProgramacionRepository>();
        services.AddScoped<IEjecucionRepository, EjecucionRepository>();
        services.AddScoped<IMencionRepository, MencionRepository>();
        services.AddScoped<IServicioRepository, ServicioRepository>();

        services.AddSingleton<IFileStorage, LocalFileStorage>();
        services.AddSingleton<RenderizadorHtml>();
        services.AddSingleton<GeneradorPdf>();
        services.AddSingleton<GeneradorExcel>();
        services.AddSingleton<IGeneradorDocumentos, GeneradorDocumentos>();
        services.AddSingleton<IEmailSender, SmtpEmailSender>();

        services.AddSingleton<InicializadorDatos>();

        QuestPDF.Settings.License = LicenseType.Community;

        return services;
    }

    private static TimeZoneInfo CrearZonaHoraria(string? configurada)
    {
        var id = string.IsNullOrWhiteSpace(configurada) ? "America/Lima" : configurada!;

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(id);
        }
        catch (TimeZoneNotFoundException)
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time");
            }
            catch (TimeZoneNotFoundException)
            {
                return TimeZoneInfo.Utc;
            }
        }
    }
}
