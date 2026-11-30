namespace IpNoticias.Api.Contracts;

public sealed record CrearEmpresaRequest(string? Nombre);

public sealed record CrearGrupoRequest(string? Nombre);

public sealed record CrearDestinatarioRequest(string? Nombre, string? Email);

public sealed record CrearInformeRequest(
    Guid EmpresaId,
    string? Nombre,
    Guid PlantillaId,
    Guid GrupoId,
    string? Periodicidad,
    bool RequiereRevision,
    bool Activo = true,
    string? Hora = null,
    int? DiaDelMes = null);

public sealed record ActualizarInformeRequest(
    Guid EmpresaId,
    string? Nombre,
    Guid PlantillaId,
    Guid GrupoId,
    string? Periodicidad,
    bool RequiereRevision,
    bool Activo,
    string? Hora = null,
    int? DiaDelMes = null);

public sealed record ProgramarRequest(string? Hora, int? DiaDelMes = null);

public sealed record EjecutarAhoraRequest(DateTime? Desde = null, DateTime? Hasta = null);

public sealed record NuevaVersionPlantillaRequest(
    string? Nombre,
    string? Html,
    bool ActualizarInformes = true,
    string? Descripcion = null);

public sealed record CrearPlantillaRequest(string? Nombre, string? Descripcion, string? Html);

public sealed record ActualizarPlantillaRequest(string? Nombre, string? Descripcion, string? Html);
