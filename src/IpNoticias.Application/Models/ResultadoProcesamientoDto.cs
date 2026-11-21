using IpNoticias.Domain.Enums;

namespace IpNoticias.Application.Models;

public enum ResultadoProcesamiento
{
    NoEncontrada,
    NoProcesable,
    PendienteRevision,
    Enviado,
    Fallo
}

public sealed record ResultadoProcesamientoDto(ResultadoProcesamiento Resultado, string Mensaje)
{
    public bool Exitoso => Resultado is ResultadoProcesamiento.Enviado or ResultadoProcesamiento.PendienteRevision;
}
