using FluentAssertions;
using IpNoticias.Domain.Entities;
using IpNoticias.Domain.Enums;
using IpNoticias.Domain.Exceptions;

namespace IpNoticias.Tests.Domain;

public sealed class EjecucionTests
{
    private static readonly DateTime Ahora = new(2026, 11, 21, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Flujo_feliz_llega_a_enviado()
    {
        var ejecucion = NuevaEncolada();

        ejecucion.IniciarGeneracion(Ahora);
        ejecucion.RegistrarDocumentos("html", "pdf", "excel", Ahora);
        ejecucion.MarcarPendienteEnvio(Ahora);
        ejecucion.MarcarEnviado(Ahora);

        ejecucion.Estado.Should().Be(EstadoEjecucion.Enviado);
        ejecucion.EnviadoEn.Should().Be(Ahora);
        ejecucion.PdfPath.Should().Be("pdf");
        ejecucion.ExcelPath.Should().Be("excel");
        ejecucion.UltimoError.Should().BeNull();
    }

    [Fact]
    public void Un_fallo_reencola_con_espera_y_agota_intentos()
    {
        var ejecucion = NuevaEncolada();

        ejecucion.IniciarGeneracion(Ahora);
        ejecucion.RegistrarFallo("error 1", Ahora);

        ejecucion.Estado.Should().Be(EstadoEjecucion.EnCola);
        ejecucion.Intentos.Should().Be(1);
        ejecucion.ProximoIntentoEn.Should().Be(Ahora.AddMinutes(1));

        var segundo = Ahora.AddMinutes(1);
        ejecucion.IniciarGeneracion(segundo);
        ejecucion.RegistrarFallo("error 2", segundo);

        ejecucion.Estado.Should().Be(EstadoEjecucion.EnCola);
        ejecucion.ProximoIntentoEn.Should().Be(segundo.AddMinutes(5));

        var tercero = segundo.AddMinutes(5);
        ejecucion.IniciarGeneracion(tercero);
        ejecucion.RegistrarFallo("error 3", tercero);

        ejecucion.Estado.Should().Be(EstadoEjecucion.Error);
        ejecucion.Intentos.Should().Be(3);
        ejecucion.ProximoIntentoEn.Should().BeNull();
        ejecucion.UltimoError.Should().Be("error 3");
    }

    [Fact]
    public void Revision_requiere_aprobacion_antes_del_envio()
    {
        var ejecucion = NuevaEncolada();
        ejecucion.IniciarGeneracion(Ahora);
        ejecucion.RegistrarDocumentos("html", "pdf", "excel", Ahora);
        ejecucion.MarcarPendienteRevision(Ahora);

        ejecucion.Estado.Should().Be(EstadoEjecucion.PendienteRevision);
        ejecucion.Aprobar(Ahora);

        ejecucion.Estado.Should().Be(EstadoEjecucion.PendienteEnvio);
        ejecucion.AprobadoEn.Should().Be(Ahora);
    }

    [Fact]
    public void No_se_puede_enviar_sin_generar()
    {
        var ejecucion = NuevaEncolada();

        var accion = () => ejecucion.MarcarEnviado(Ahora);

        accion.Should().Throw<TransicionEstadoInvalidaException>();
    }

    [Fact]
    public void No_se_puede_cancelar_un_informe_enviado()
    {
        var ejecucion = NuevaEncolada();
        ejecucion.IniciarGeneracion(Ahora);
        ejecucion.RegistrarDocumentos("html", "pdf", "excel", Ahora);
        ejecucion.MarcarPendienteEnvio(Ahora);
        ejecucion.MarcarEnviado(Ahora);

        var accion = () => ejecucion.Cancelar(Ahora);

        accion.Should().Throw<TransicionEstadoInvalidaException>();
    }

    [Fact]
    public void Regenerar_limpia_documentos_y_vuelve_a_cola()
    {
        var ejecucion = NuevaEncolada();
        ejecucion.IniciarGeneracion(Ahora);
        ejecucion.RegistrarDocumentos("html", "pdf", "excel", Ahora);
        ejecucion.MarcarPendienteRevision(Ahora);

        ejecucion.Regenerar(Ahora.AddMinutes(5));

        ejecucion.Estado.Should().Be(EstadoEjecucion.EnCola);
        ejecucion.Intentos.Should().Be(0);
        ejecucion.HtmlPath.Should().BeNull();
        ejecucion.PdfPath.Should().BeNull();
        ejecucion.ExcelPath.Should().BeNull();
        ejecucion.AprobadoEn.Should().BeNull();
    }

    private static Ejecucion NuevaEncolada()
    {
        var ejecucion = new Ejecucion
        {
            Id = Guid.NewGuid(),
            InformeId = Guid.NewGuid(),
            PeriodoDesde = Ahora.AddDays(-1),
            PeriodoHasta = Ahora,
            MaxIntentos = 3,
            CreadoEn = Ahora,
            ActualizadoEn = Ahora
        };
        ejecucion.Encolar(Ahora);
        return ejecucion;
    }
}
