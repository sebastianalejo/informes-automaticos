using IpNoticias.Application.Servicios;
using Microsoft.Extensions.DependencyInjection;

namespace IpNoticias.Application;

public static class DependencyInjection
{
    public static IServiceCollection AgregarAplicacion(this IServiceCollection services)
    {
        services.AddScoped<ConstructorModeloReporte>();
        services.AddScoped<ProgramadorInformes>();
        services.AddScoped<ProcesadorEjecucion>();
        services.AddScoped<ServicioInformes>();
        services.AddScoped<ServicioEjecuciones>();
        services.AddScoped<ServicioMonitoreo>();
        services.AddScoped<ServicioDashboard>();

        return services;
    }
}
