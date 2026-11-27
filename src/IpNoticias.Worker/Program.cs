using IpNoticias.Application;
using IpNoticias.Infrastructure;
using IpNoticias.Infrastructure.Persistencia;
using IpNoticias.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = Host.CreateApplicationBuilder(args);

builder.Configuration.AddUserSecrets<Program>(optional: true);

builder.Services.AgregarInfraestructura(builder.Configuration);
builder.Services.AgregarAplicacion();
builder.Services.AddHostedService<InformesWorker>();
builder.Services.AddHostedService<LatidoWorkerService>();

var host = builder.Build();

await using (var scope = host.Services.CreateAsyncScope())
{
    var inicializador = scope.ServiceProvider.GetRequiredService<InicializadorDatos>();
    await inicializador.InicializarAsync();
}

await host.RunAsync();
