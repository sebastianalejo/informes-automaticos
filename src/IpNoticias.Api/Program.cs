using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json.Serialization;
using IpNoticias.Api.Endpoints;
using IpNoticias.Application;
using IpNoticias.Application.Exceptions;
using IpNoticias.Domain.Exceptions;
using IpNoticias.Infrastructure;
using IpNoticias.Infrastructure.Persistencia;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration.AddUserSecrets<Program>(optional: true);

builder.Services.AgregarInfraestructura(builder.Configuration);
builder.Services.AgregarAplicacion();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var inicializador = scope.ServiceProvider.GetRequiredService<InicializadorDatos>();
    await inicializador.InicializarAsync();
}

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var feature = context.Features.Get<IExceptionHandlerFeature>();
        var excepcion = feature?.Error;

        var (estado, titulo) = excepcion switch
        {
            EntidadNoEncontradaException => (StatusCodes.Status404NotFound, "Recurso no encontrado"),
            TransicionEstadoInvalidaException => (StatusCodes.Status409Conflict, "Transición de estado inválida"),
            ArgumentException => (StatusCodes.Status400BadRequest, "Solicitud inválida"),
            InvalidOperationException => (StatusCodes.Status409Conflict, "Operación no permitida"),
            _ => (StatusCodes.Status500InternalServerError, "Error interno del servidor")
        };

        var problema = new ProblemDetails
        {
            Status = estado,
            Title = titulo,
            Detail = excepcion?.Message,
            Instance = context.Request.Path
        };
        problema.Extensions["traceId"] = context.TraceIdentifier;

        context.Response.StatusCode = estado;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsJsonAsync(problema);
    });
});

app.UseSwagger();
app.UseSwaggerUI();

app.MapGet("/", () => Results.Redirect("/swagger"));
app.MapGet("/api/health", () => Results.Ok(new
{
    estado = "ok",
    servicio = "IpNoticias.Informes.Api",
    utc = DateTime.UtcNow
})).WithTags("Salud");

app.MapEmpresasEndpoints();
app.MapGruposEndpoints();
app.MapPlantillasEndpoints();
app.MapInformesEndpoints();
app.MapEjecucionesEndpoints();
app.MapDashboardEndpoints();
app.MapDemoEndpoints();

app.Run();
