using IpNoticias.Application.Abstractions;
using IpNoticias.Application.Exceptions;
using IpNoticias.Application.Servicios;
using IpNoticias.Domain.Entities;
using IpNoticias.Domain.Enums;

namespace IpNoticias.Application.Servicios;

public sealed class ServicioInformes
{
    private readonly IInformeRepository _informes;
    private readonly IEmpresaRepository _empresas;
    private readonly IPlantillaRepository _plantillas;
    private readonly IGrupoRepository _grupos;
    private readonly IProgramacionRepository _programaciones;
    private readonly IClock _clock;
    private readonly TimeZoneInfo _zona;

    public ServicioInformes(
        IInformeRepository informes,
        IEmpresaRepository empresas,
        IPlantillaRepository plantillas,
        IGrupoRepository grupos,
        IProgramacionRepository programaciones,
        IClock clock,
        TimeZoneInfo zona)
    {
        _informes = informes;
        _empresas = empresas;
        _plantillas = plantillas;
        _grupos = grupos;
        _programaciones = programaciones;
        _clock = clock;
        _zona = zona;
    }

    public async Task<Guid> CrearAsync(
        Guid empresaId,
        string nombre,
        Guid plantillaId,
        Guid grupoId,
        Periodicidad periodicidad,
        bool requiereRevision,
        bool activo,
        TimeOnly? horaLocal,
        int? diaDelMes,
        CancellationToken cancellationToken = default)
    {
        nombre = ValidarNombre(nombre);
        await ValidarReferenciasAsync(empresaId, plantillaId, grupoId, cancellationToken);

        var ahora = _clock.UtcNow;
        var informe = new Informe
        {
            Id = Guid.NewGuid(),
            EmpresaId = empresaId,
            Nombre = nombre,
            PlantillaId = plantillaId,
            GrupoId = grupoId,
            Periodicidad = periodicidad,
            RequiereRevision = requiereRevision,
            Activo = activo,
            CreadoEn = ahora,
            ActualizadoEn = ahora
        };

        await _informes.CrearAsync(informe, cancellationToken);

        if (horaLocal.HasValue)
        {
            await GuardarProgramacionAsync(informe, horaLocal.Value, diaDelMes, ahora, cancellationToken);
        }

        return informe.Id;
    }

    public async Task ActualizarAsync(
        Guid id,
        Guid empresaId,
        string nombre,
        Guid plantillaId,
        Guid grupoId,
        Periodicidad periodicidad,
        bool requiereRevision,
        bool activo,
        TimeOnly? horaLocal,
        int? diaDelMes,
        CancellationToken cancellationToken = default)
    {
        var informe = await _informes.ObtenerPorIdAsync(id, cancellationToken)
            ?? throw new EntidadNoEncontradaException("informe", id);

        nombre = ValidarNombre(nombre);
        await ValidarReferenciasAsync(empresaId, plantillaId, grupoId, cancellationToken);

        var ahora = _clock.UtcNow;
        informe.EmpresaId = empresaId;
        informe.Nombre = nombre;
        informe.PlantillaId = plantillaId;
        informe.GrupoId = grupoId;
        informe.Periodicidad = periodicidad;
        informe.RequiereRevision = requiereRevision;
        informe.Activo = activo;
        informe.ActualizadoEn = ahora;

        await _informes.ActualizarAsync(informe, cancellationToken);

        if (horaLocal.HasValue)
        {
            await GuardarProgramacionAsync(informe, horaLocal.Value, diaDelMes, ahora, cancellationToken);
        }
        else
        {
            var programacion = await _programaciones.ObtenerPorInformeAsync(informe.Id, cancellationToken);
            if (programacion is not null)
            {
                programacion.ProximaEjecucionUtc = CalculadoraProgramacion.CalcularProxima(
                    informe.Periodicidad,
                    programacion.HoraLocal,
                    programacion.DiaDelMes,
                    ahora,
                    _zona);
                programacion.ActualizadoEn = ahora;
                await _programaciones.ActualizarAsync(programacion, cancellationToken);
            }
        }
    }

    public async Task ProgramarAsync(
        Guid informeId,
        TimeOnly horaLocal,
        int? diaDelMes,
        CancellationToken cancellationToken = default)
    {
        var informe = await _informes.ObtenerPorIdAsync(informeId, cancellationToken)
            ?? throw new EntidadNoEncontradaException("informe", informeId);

        await GuardarProgramacionAsync(informe, horaLocal, diaDelMes, _clock.UtcNow, cancellationToken);
    }

    public async Task<Guid> CrearVersionPlantillaAsync(
        Guid plantillaBaseId,
        string? nombre,
        string html,
        bool actualizarInformes,
        string? descripcion = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(html))
        {
            throw new ArgumentException("La plantilla HTML no puede estar vacía.", nameof(html));
        }

        var plantillaBase = await _plantillas.ObtenerPorIdAsync(plantillaBaseId, cancellationToken)
            ?? throw new EntidadNoEncontradaException("plantilla", plantillaBaseId);

        var nombreFinal = string.IsNullOrWhiteSpace(nombre) ? plantillaBase.Nombre : nombre.Trim();
        var version = await _plantillas.ObtenerSiguienteVersionAsync(plantillaBase.ClavePlantilla, cancellationToken);
        var ahora = _clock.UtcNow;

        var nueva = new Plantilla
        {
            Id = Guid.NewGuid(),
            ClavePlantilla = plantillaBase.ClavePlantilla,
            Nombre = nombreFinal,
            Descripcion = descripcion ?? plantillaBase.Descripcion,
            Version = version,
            Html = html,
            Activa = true,
            CreadoEn = ahora,
            ActualizadoEn = ahora
        };

        await _plantillas.CrearAsync(nueva, cancellationToken);

        if (actualizarInformes)
        {
            var resumenes = await _informes.ObtenerResumenesAsync(cancellationToken);
            foreach (var resumen in resumenes.Where(r => r.PlantillaId == plantillaBaseId))
            {
                var informe = await _informes.ObtenerPorIdAsync(resumen.Id, cancellationToken);
                if (informe is null)
                {
                    continue;
                }

                informe.PlantillaId = nueva.Id;
                informe.ActualizadoEn = ahora;
                await _informes.ActualizarAsync(informe, cancellationToken);
            }
        }

        return nueva.Id;
    }

    public async Task<Guid> CrearPlantillaAsync(
        string nombre,
        string descripcion,
        string html,
        CancellationToken cancellationToken = default)
    {
        nombre = ValidarNombrePlantilla(nombre);
        if (string.IsNullOrWhiteSpace(html))
        {
            throw new ArgumentException("La plantilla HTML no puede estar vacía.", nameof(html));
        }

        var ahora = _clock.UtcNow;
        var id = Guid.NewGuid();
        await _plantillas.CrearAsync(new Plantilla
        {
            Id = id,
            ClavePlantilla = id,
            Nombre = nombre,
            Descripcion = descripcion?.Trim() ?? string.Empty,
            Version = 1,
            Html = html,
            Activa = true,
            CreadoEn = ahora,
            ActualizadoEn = ahora
        }, cancellationToken);
        return id;
    }

    public async Task<Guid> ActualizarPlantillaAsync(
        Guid id,
        string nombre,
        string descripcion,
        string html,
        CancellationToken cancellationToken = default)
    {
        var actual = await _plantillas.ObtenerPorIdAsync(id, cancellationToken)
            ?? throw new EntidadNoEncontradaException("plantilla", id);
        nombre = ValidarNombrePlantilla(nombre);
        if (string.IsNullOrWhiteSpace(html))
        {
            throw new ArgumentException("La plantilla HTML no puede estar vacía.", nameof(html));
        }

        if (string.Equals(actual.Html, html, StringComparison.Ordinal))
        {
            actual.Nombre = nombre;
            actual.Descripcion = descripcion?.Trim() ?? string.Empty;
            actual.ActualizadoEn = _clock.UtcNow;
            await _plantillas.ActualizarMetadatosAsync(actual, cancellationToken);
            return actual.Id;
        }

        return await CrearVersionPlantillaAsync(id, nombre, html, true, descripcion, cancellationToken);
    }

    public async Task EliminarPlantillaAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var plantilla = await _plantillas.ObtenerPorIdAsync(id, cancellationToken)
            ?? throw new EntidadNoEncontradaException("plantilla", id);

        await _plantillas.EliminarAsync(plantilla.ClavePlantilla, cancellationToken);
    }

    private async Task GuardarProgramacionAsync(
        Informe informe,
        TimeOnly horaLocal,
        int? diaDelMes,
        DateTime ahora,
        CancellationToken cancellationToken)
    {
        var dia = informe.Periodicidad == Periodicidad.Mensual ? diaDelMes ?? 1 : (int?)null;
        if (dia is < 1 or > 31)
        {
            throw new ArgumentException("El día del mes debe estar entre 1 y 31.");
        }

        var programacion = await _programaciones.ObtenerPorInformeAsync(informe.Id, cancellationToken);
        if (programacion is null)
        {
            programacion = new Programacion
            {
                Id = Guid.NewGuid(),
                InformeId = informe.Id,
                HoraLocal = horaLocal,
                DiaDelMes = dia,
                Activa = true,
                ActualizadoEn = ahora
            };
        }

        programacion.HoraLocal = horaLocal;
        programacion.DiaDelMes = dia;
        programacion.Activa = true;
        programacion.ProximaEjecucionUtc = CalculadoraProgramacion.CalcularProxima(
            informe.Periodicidad,
            horaLocal,
            dia,
            ahora,
            _zona);
        programacion.ActualizadoEn = ahora;

        await _programaciones.CrearOActualizarAsync(programacion, cancellationToken);
    }

    private async Task ValidarReferenciasAsync(
        Guid empresaId,
        Guid plantillaId,
        Guid grupoId,
        CancellationToken cancellationToken)
    {
        _ = await _empresas.ObtenerPorIdAsync(empresaId, cancellationToken)
            ?? throw new EntidadNoEncontradaException("empresa", empresaId);
        _ = await _plantillas.ObtenerPorIdAsync(plantillaId, cancellationToken)
            ?? throw new EntidadNoEncontradaException("plantilla", plantillaId);

        var grupo = await _grupos.ObtenerPorIdAsync(grupoId, cancellationToken)
            ?? throw new EntidadNoEncontradaException("grupo de contacto", grupoId);

        if (grupo.EmpresaId != empresaId)
        {
            throw new ArgumentException("El grupo de contacto no pertenece a la empresa indicada.");
        }
    }

    private static string ValidarNombre(string nombre)
    {
        nombre = (nombre ?? string.Empty).Trim();
        if (nombre.Length == 0)
        {
            throw new ArgumentException("El nombre del informe es obligatorio.", nameof(nombre));
        }

        return nombre;
    }

    private static string ValidarNombrePlantilla(string nombre)
    {
        nombre = (nombre ?? string.Empty).Trim();
        if (nombre.Length == 0 || nombre.Length > 150)
        {
            throw new ArgumentException("El nombre de la plantilla es obligatorio y debe tener hasta 150 caracteres.", nameof(nombre));
        }

        return nombre;
    }
}
