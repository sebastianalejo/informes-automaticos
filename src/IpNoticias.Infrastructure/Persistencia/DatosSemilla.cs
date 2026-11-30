using System.Data.Common;
using System.Text;
using Dapper;
using IpNoticias.Application.Servicios;
using IpNoticias.Domain.Enums;
using Microsoft.Data.Sqlite;

namespace IpNoticias.Infrastructure.Persistencia;

/// <summary>Datos de demostración: empresas, grupos, plantilla, informes y menciones simuladas.</summary>
internal static class DatosSemilla
{
    private const string RecursoPlantilla = "IpNoticias.Infrastructure.Templates.informe.html";

    public static readonly Guid EmpresaAndina = Guid.Parse("11111111-1111-1111-1111-111111111111");
    public static readonly Guid EmpresaBanco = Guid.Parse("22222222-2222-2222-2222-222222222222");
    public static readonly Guid EmpresaTelecom = Guid.Parse("33333333-3333-3333-3333-333333333333");

    public static readonly Guid GrupoGerenciaComercial = Guid.Parse("44444444-4444-4444-4444-444444444444");
    public static readonly Guid GrupoComunicacionesAndina = Guid.Parse("44444444-4444-4444-4444-444444444445");
    public static readonly Guid GrupoComunicacionesBanco = Guid.Parse("22222222-2222-2222-2222-222222222221");
    public static readonly Guid GrupoMarketingTelecom = Guid.Parse("33333333-3333-3333-3333-333333333331");

    public static readonly Guid PlantillaMonitoreo = Guid.Parse("55555555-5555-5555-5555-555555555555");

    public static readonly Guid InformeDiarioAndina = Guid.Parse("66666666-6666-6666-6666-666666666666");
    public static readonly Guid InformeMensualBanco = Guid.Parse("77777777-7777-7777-7777-777777777777");
    public static readonly Guid InformeDiarioTelecom = Guid.Parse("88888888-8888-8888-8888-888888888888");

    private static readonly string[] Fuentes =
    [
        "X (Twitter)", "Facebook", "Instagram", "TikTok", "Portal web", "Radio", "TV"
    ];

    private static readonly string[] Autores =
    [
        "@usuario_andino", "@reportes_peru", "@actualidad_lima", "@noticias_sur", "@cliente_verificado",
        "El Comercio", "RPP Noticias", "Gestión", "La República", "TV Perú", "Canal N", "Exitosa"
    ];

    private static readonly string[] TopicOs =
    [
        "Marca", "Producto", "Servicio", "Campaña", "Crisis", "Competencia"
    ];

    private static readonly string[] PlantillasPositivas =
    [
        "{0} destacó por su nueva campaña y recibió comentarios favorables en redes sociales.",
        "Usuarios elogian la atención al cliente de {0} y la rapidez de respuesta.",
        "La última acción de {0} generó una buena recepción entre los consumidores.",
        "Clientes valoran la calidad del producto de {0} en las reseñas de esta semana.",
        "Especialistas resaltan la estrategia de comunicación de {0} en el sector."
    ];

    private static readonly string[] PlantillasNeutras =
    [
        "{0} anunció una actualización de su servicio sin cambios relevantes para los clientes.",
        "Se difundió un comunicado de {0} sobre el horario de atención de sus tiendas.",
        "El portal de {0} publicó una nota informativa sobre su participación en un evento.",
        "Usuarios mencionan a {0} en conversaciones sobre el mercado local.",
        "{0} recordó a sus clientes los canales oficiales de atención."
    ];

    private static readonly string[] PlantillasNegativas =
    [
        "Usuarios reportan demoras en la atención de {0} a través de sus canales digitales.",
        "Clientes expresaron molestias por un cobro no reconocido de {0}.",
        "Se registraron reclamos por la disponibilidad del servicio de {0} durante la mañana.",
        "Comentarios negativos sobre la respuesta de {0} a una solicitud masiva de soporte.",
        "Consumidores cuestionan la comunicación de {0} tras un cambio en sus condiciones."
    ];

    public static async Task SembrarAsync(
        SqliteConnection connection,
        DbTransaction transaction,
        string emailDestino,
        TimeZoneInfo zona,
        CancellationToken cancellationToken)
    {
        var ahora = DateTime.UtcNow;

        await connection.ExecuteAsync(
            """
            INSERT INTO CO_MA_EMPRESA (Id, Nombre, Activa, CreadoEn) VALUES
                (@Andina, 'Grupo Andino S.A.', 1, @Ahora),
                (@Banco, 'Banco Pacífico', 1, @Ahora),
                (@Telecom, 'Telecom Sur', 1, @Ahora);
            """,
            new
            {
                Andina = EmpresaAndina.ToString("D"),
                Banco = EmpresaBanco.ToString("D"),
                Telecom = EmpresaTelecom.ToString("D"),
                Ahora = Db.Iso(ahora)
            },
            transaction);

        await connection.ExecuteAsync(
            """
            INSERT INTO CO_MA_GRUPO_CONTACTO (Id, EmpresaId, Nombre, Activo, CreadoEn) VALUES
                (@Gerencia, @Andina, 'Gerencia Comercial', 1, @Ahora),
                (@ComAndina, @Andina, 'Comunicaciones', 1, @Ahora),
                (@ComBanco, @Banco, 'Comunicaciones', 1, @Ahora),
                (@Marketing, @Telecom, 'Marketing', 1, @Ahora);
            """,
            new
            {
                Gerencia = GrupoGerenciaComercial.ToString("D"),
                ComAndina = GrupoComunicacionesAndina.ToString("D"),
                ComBanco = GrupoComunicacionesBanco.ToString("D"),
                Marketing = GrupoMarketingTelecom.ToString("D"),
                Andina = EmpresaAndina.ToString("D"),
                Banco = EmpresaBanco.ToString("D"),
                Telecom = EmpresaTelecom.ToString("D"),
                Ahora = Db.Iso(ahora)
            },
            transaction);

        var destinatarios = new List<object>();
        void AgregarDestinatario(Guid grupo, string nombre)
        {
            destinatarios.Add(new
            {
                Id = Guid.NewGuid().ToString("D"),
                GrupoId = grupo.ToString("D"),
                Nombre = nombre,
                Email = emailDestino,
                Activo = 1
            });
        }

        AgregarDestinatario(GrupoGerenciaComercial, "Gerente Comercial");
        AgregarDestinatario(GrupoGerenciaComercial, "Jefe de Ventas");
        AgregarDestinatario(GrupoGerenciaComercial, "Analista de Mercado");
        AgregarDestinatario(GrupoComunicacionesAndina, "Jefa de Comunicaciones");
        AgregarDestinatario(GrupoComunicacionesAndina, "Analista de Medios");
        AgregarDestinatario(GrupoComunicacionesBanco, "Gerente de Comunicaciones");
        AgregarDestinatario(GrupoComunicacionesBanco, "Analista de Reputación");
        AgregarDestinatario(GrupoMarketingTelecom, "Gerente de Marketing");
        AgregarDestinatario(GrupoMarketingTelecom, "Coordinador de Marca");

        await connection.ExecuteAsync(
            """
            INSERT INTO CO_MA_DESTINATARIO (Id, GrupoId, Nombre, Email, Activo)
            VALUES (@Id, @GrupoId, @Nombre, @Email, @Activo);
            """,
            destinatarios,
            transaction);

        var html = LeerPlantilla();
        await connection.ExecuteAsync(
            """
            INSERT INTO CO_MA_PLANTILLA
                (Id, ClavePlantilla, Nombre, Descripcion, Version, Html, Activa, CreadoEn, ActualizadoEn)
            VALUES (@Id, @Id, 'Informe de monitoreo', 'Plantilla inicial de informes de monitoreo', 1, @Html, 1, @Ahora, @Ahora);
            """,
            new
            {
                Id = PlantillaMonitoreo.ToString("D"),
                Html = html,
                Ahora = Db.Iso(ahora)
            },
            transaction);

        await connection.ExecuteAsync(
            """
            INSERT INTO CO_RE_INFORME
                (Id, EmpresaId, Nombre, PlantillaId, GrupoId, Periodicidad, RequiereRevision, Activo, CreadoEn, ActualizadoEn)
            VALUES
                (@DiarioAndina, @Andina, 'Informe diario de menciones', @Plantilla, @Gerencia, @Diario, 0, 1, @Ahora, @Ahora),
                (@MensualBanco, @Banco, 'Informe mensual consolidado', @Plantilla, @ComBanco, @Mensual, 1, 1, @Ahora, @Ahora),
                (@DiarioTelecom, @Telecom, 'Reporte diario de marca', @Plantilla, @Marketing, @Diario, 0, 1, @Ahora, @Ahora);
            """,
            new
            {
                DiarioAndina = InformeDiarioAndina.ToString("D"),
                MensualBanco = InformeMensualBanco.ToString("D"),
                DiarioTelecom = InformeDiarioTelecom.ToString("D"),
                Andina = EmpresaAndina.ToString("D"),
                Banco = EmpresaBanco.ToString("D"),
                Telecom = EmpresaTelecom.ToString("D"),
                Plantilla = PlantillaMonitoreo.ToString("D"),
                Gerencia = GrupoGerenciaComercial.ToString("D"),
                ComBanco = GrupoComunicacionesBanco.ToString("D"),
                Marketing = GrupoMarketingTelecom.ToString("D"),
                Diario = (int)Periodicidad.Diario,
                Mensual = (int)Periodicidad.Mensual,
                Ahora = Db.Iso(ahora)
            },
            transaction);

        var programaciones = new[]
        {
            (Id: Guid.NewGuid(), InformeId: InformeDiarioAndina, Hora: new TimeOnly(8, 0), Dia: (int?)null, Periodicidad: Periodicidad.Diario),
            (Id: Guid.NewGuid(), InformeId: InformeMensualBanco, Hora: new TimeOnly(9, 0), Dia: (int?)1, Periodicidad: Periodicidad.Mensual),
            (Id: Guid.NewGuid(), InformeId: InformeDiarioTelecom, Hora: new TimeOnly(18, 0), Dia: (int?)null, Periodicidad: Periodicidad.Diario)
        };

        foreach (var programacion in programaciones)
        {
            var proxima = CalculadoraProgramacion.CalcularProxima(
                programacion.Periodicidad,
                programacion.Hora,
                programacion.Dia,
                ahora,
                zona);

            await connection.ExecuteAsync(
                """
                INSERT INTO CO_RE_PROGRAMACION
                    (Id, InformeId, HoraLocal, DiaDelMes, ProximaEjecucionUtc, Activa, ActualizadoEn)
                VALUES
                    (@Id, @InformeId, @Hora, @Dia, @Proxima, 1, @Ahora);
                """,
                new
                {
                    Id = programacion.Id.ToString("D"),
                    InformeId = programacion.InformeId.ToString("D"),
                    Hora = programacion.Hora.ToString("HH:mm:ss"),
                    Dia = programacion.Dia,
                    Proxima = Db.Iso(proxima),
                    Ahora = Db.Iso(ahora)
                },
                transaction);
        }

        await SembrarMencionesAsync(connection, transaction, ahora, zona, cancellationToken);
    }

    private static async Task SembrarMencionesAsync(
        SqliteConnection connection,
        DbTransaction transaction,
        DateTime ahora,
        TimeZoneInfo zona,
        CancellationToken cancellationToken)
    {
        var random = new Random(20261121);
        var hoyLocal = TimeZoneInfo.ConvertTimeFromUtc(ahora, zona).Date;
        var empresas = new[]
        {
            (Id: EmpresaAndina, Nombre: "Grupo Andino"),
            (Id: EmpresaBanco, Nombre: "Banco Pacífico"),
            (Id: EmpresaTelecom, Nombre: "Telecom Sur")
        };

        var menciones = new List<object>(4200);

        foreach (var empresa in empresas)
        {
            for (var diasAtras = 74; diasAtras >= 0; diasAtras--)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var fechaBase = hoyLocal.AddDays(-diasAtras);
                var cantidad = random.Next(18, 31);

                for (var i = 0; i < cantidad; i++)
                {
                    var horaMaxima = diasAtras == 0
                        ? Math.Max(1, TimeZoneInfo.ConvertTimeFromUtc(ahora, zona).Hour)
                        : 23;
                    var hora = random.Next(0, horaMaxima + 1);
                    var local = fechaBase.AddHours(hora).AddMinutes(random.Next(0, 60)).AddSeconds(random.Next(0, 60));
                    var sentimiento = ElegirSentimiento(random);
                    var texto = TextoMencion(random, empresa.Nombre, sentimiento);
                    var alcance = random.Next(1, 30) == 1
                        ? random.Next(120_000, 400_000)
                        : random.Next(500, 120_000);

                    menciones.Add(new
                    {
                        EmpresaId = empresa.Id.ToString("D"),
                        Fuente = Fuentes[random.Next(Fuentes.Length)],
                        Autor = Autores[random.Next(Autores.Length)],
                        Texto = texto,
                        Sentimiento = (int)sentimiento,
                        Topico = TopicOs[random.Next(TopicOs.Length)],
                        Alcance = (long)alcance,
                        Fecha = Db.Iso(CalculadoraProgramacion.AUtc(local, zona))
                    });
                }
            }
        }

        await connection.ExecuteAsync(
            """
            INSERT INTO CO_MA_MENCION (EmpresaId, Fuente, Autor, Texto, Sentimiento, Topico, Alcance, Fecha)
            VALUES (@EmpresaId, @Fuente, @Autor, @Texto, @Sentimiento, @Topico, @Alcance, @Fecha);
            """,
            menciones,
            transaction);
    }

    private static Sentimiento ElegirSentimiento(Random random)
    {
        var valor = random.Next(100);
        return valor switch
        {
            < 42 => Sentimiento.Positivo,
            < 78 => Sentimiento.Neutro,
            _ => Sentimiento.Negativo
        };
    }

    private static string TextoMencion(Random random, string empresa, Sentimiento sentimiento)
    {
        var plantillas = sentimiento switch
        {
            Sentimiento.Positivo => PlantillasPositivas,
            Sentimiento.Negativo => PlantillasNegativas,
            _ => PlantillasNeutras
        };

        return string.Format(plantillas[random.Next(plantillas.Length)], empresa);
    }

    private static string LeerPlantilla()
    {
        var assembly = typeof(DatosSemilla).Assembly;
        using var stream = assembly.GetManifestResourceStream(RecursoPlantilla)
            ?? throw new InvalidOperationException($"No se encontró el recurso embebido '{RecursoPlantilla}'.");
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
