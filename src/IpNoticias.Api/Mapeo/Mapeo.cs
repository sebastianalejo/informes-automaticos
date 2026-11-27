using System.Globalization;
using IpNoticias.Api.Contracts;
using IpNoticias.Application.Models;
using IpNoticias.Domain.Entities;

namespace IpNoticias.Api.Mapeo;

public static class Mapeador
{
    public static EmpresaResponse ToResponse(Empresa empresa)
        => new(empresa.Id, empresa.Nombre, empresa.Activa, empresa.CreadoEn);

    public static GrupoResponse ToResponse(GrupoContacto grupo)
        => new(grupo.Id, grupo.EmpresaId, grupo.Nombre, grupo.Activo, grupo.CreadoEn);

    public static DestinatarioResponse ToResponse(Destinatario destinatario)
        => new(destinatario.Id, destinatario.GrupoId, destinatario.Nombre, destinatario.Email, destinatario.Activo);

    public static PlantillaResponse ToResumen(Plantilla plantilla)
        => new(plantilla.Id, plantilla.Nombre, plantilla.Version, plantilla.Activa, plantilla.CreadoEn);

    public static PlantillaDetalleResponse ToDetalle(Plantilla plantilla)
        => new(plantilla.Id, plantilla.Nombre, plantilla.Version, plantilla.Html, plantilla.Activa, plantilla.CreadoEn);

    public static InformeResponse ToResponse(
        InformeResumen resumen,
        Programacion? programacion = null,
        TimeZoneInfo? zonaHoraria = null)
        => new(
            resumen.Id,
            resumen.Nombre,
            resumen.EmpresaId,
            resumen.Empresa,
            resumen.PlantillaId,
            resumen.Plantilla,
            resumen.GrupoId,
            resumen.Grupo,
            resumen.Periodicidad.ToString(),
            resumen.RequiereRevision,
            resumen.Activo,
            resumen.ProximaEjecucionUtc,
            resumen.UltimoEstado?.ToString(),
            resumen.UltimaEjecucionUtc,
            programacion is null ? null : ToResponse(programacion, zonaHoraria),
            zonaHoraria?.Id);

    public static ProgramacionResponse ToResponse(Programacion programacion, TimeZoneInfo? zonaHoraria)
        => new(
            programacion.HoraLocal.ToString("HH:mm", CultureInfo.InvariantCulture),
            programacion.DiaDelMes,
            programacion.ProximaEjecucionUtc,
            programacion.Activa,
            zonaHoraria is null
                ? null
                : TimeZoneInfo.ConvertTime(new DateTimeOffset(programacion.ProximaEjecucionUtc), zonaHoraria));

    public static EjecucionResponse ToResponse(EjecucionResumen resumen)
        => new(
            resumen.Id,
            resumen.InformeId,
            resumen.Informe,
            resumen.EmpresaId,
            resumen.Empresa,
            resumen.PeriodoDesde,
            resumen.PeriodoHasta,
            resumen.Estado.ToString(),
            resumen.Origen.ToString(),
            resumen.Intentos,
            resumen.MaxIntentos,
            resumen.UltimoError,
            resumen.CreadoEn,
            resumen.EnviadoEn,
            resumen.TieneDocumentos);

    public static EjecucionResponse ToResponse(Ejecucion ejecucion, Informe informe, Empresa empresa)
        => new(
            ejecucion.Id,
            ejecucion.InformeId,
            informe.Nombre,
            empresa.Id,
            empresa.Nombre,
            ejecucion.PeriodoDesde,
            ejecucion.PeriodoHasta,
            ejecucion.Estado.ToString(),
            ejecucion.Origen.ToString(),
            ejecucion.Intentos,
            ejecucion.MaxIntentos,
            ejecucion.UltimoError,
            ejecucion.CreadoEn,
            ejecucion.EnviadoEn,
            ejecucion.TieneDocumentos);

    public static DestinatarioEjecucionResponse ToResponse(EjecucionDestinatario destinatario)
        => new(
            destinatario.Id,
            destinatario.Nombre,
            destinatario.Email,
            destinatario.Enviado,
            destinatario.Error,
            destinatario.EnviadoEn);

    public static EstadoServicioResponse ToResponse(EstadoServicio estado)
        => new(
            estado.Nombre,
            estado.Estado,
            estado.UltimaSenalUtc,
            estado.SegundosSinSenal,
            estado.Detalle);

    public static EstadoServiciosResponse ToResponse(EstadoServicios estados)
        => new(
            ToResponse(estados.Api),
            ToResponse(estados.Worker),
            estados.GeneradoEnUtc);

    public static TotalesEjecucionesResponse ToResponse(TotalesEjecuciones totales)
        => new(
            totales.Total,
            totales.Pendientes,
            totales.Enviados,
            totales.Fallidos,
            totales.Cancelados);

    public static DashboardResponse ToResponse(DashboardResumen resumen)
        => new(
            resumen.Empresas,
            resumen.Informes,
            ToResponse(resumen.Totales),
            resumen.Recientes.Select(ToResponse).ToList(),
            resumen.Listado.Select(ToResponse).ToList(),
            ToResponse(resumen.Servicios),
            resumen.GeneradoEnUtc);
}
