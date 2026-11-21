using FluentAssertions;
using IpNoticias.Application.Servicios;
using IpNoticias.Domain.Entities;
using IpNoticias.Domain.Enums;

namespace IpNoticias.Tests.Application;

public sealed class ConstructorModeloReporteTests
{
    private static readonly TimeZoneInfo Zona = TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time");

    [Fact]
    public void Construye_resumen_con_porcentajes_y_top_menciones()
    {
        var empresa = new Empresa { Id = Guid.NewGuid(), Nombre = "ACME" };
        var informe = new Informe
        {
            Id = Guid.NewGuid(),
            EmpresaId = empresa.Id,
            Nombre = "Informe diario",
            Periodicidad = Periodicidad.Diario
        };

        var ahora = new DateTime(2026, 11, 21, 17, 0, 0, DateTimeKind.Utc);
        var desde = new DateTime(2026, 11, 20, 5, 0, 0, DateTimeKind.Utc);
        var hasta = new DateTime(2026, 11, 21, 5, 0, 0, DateTimeKind.Utc);

        var menciones = new List<Mencion>
        {
            Nueva(empresa.Id, "X (Twitter)", Sentimiento.Positivo, 1000, hasta.AddHours(-2)),
            Nueva(empresa.Id, "X (Twitter)", Sentimiento.Negativo, 5000, hasta.AddHours(-3)),
            Nueva(empresa.Id, "Facebook", Sentimiento.Neutro, 2000, hasta.AddHours(-4)),
            Nueva(empresa.Id, "Facebook", Sentimiento.Positivo, 3000, hasta.AddHours(-5))
        };

        var constructor = new ConstructorModeloReporte(Zona);
        var modelo = constructor.Construir(informe, empresa, menciones, desde, hasta, ahora);

        modelo.Empresa.Should().Be("ACME");
        modelo.Periodo.Should().Contain("2026");
        modelo.Resumen.TotalMenciones.Should().Be(4);
        modelo.Resumen.Positivas.Should().Be(2);
        modelo.Resumen.Neutras.Should().Be(1);
        modelo.Resumen.Negativas.Should().Be(1);
        modelo.Resumen.PorcentajePositivas.Should().Be(50);
        modelo.Resumen.Fuentes.Should().HaveCount(2);
        modelo.Resumen.Fuentes.Select(f => f.Nombre)
            .Should().BeEquivalentTo(["X (Twitter)", "Facebook"]);
        modelo.Resumen.TopMenciones.Should().HaveCount(4);
        modelo.Resumen.TopMenciones[0].Alcance.Should().Be(5000);
        modelo.Menciones.Should().HaveCount(4);
    }

    private static Mencion Nueva(
        Guid empresaId,
        string fuente,
        Sentimiento sentimiento,
        long alcance,
        DateTime fecha)
        => new()
        {
            EmpresaId = empresaId,
            Fuente = fuente,
            Autor = "@autor",
            Texto = "Texto de prueba",
            Sentimiento = sentimiento,
            Topico = "Marca",
            Alcance = alcance,
            Fecha = fecha
        };
}
