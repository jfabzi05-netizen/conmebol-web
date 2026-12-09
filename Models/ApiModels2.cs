namespace CONMEBOL_Web.Models;

public record EstadoTemporadaDto(
    long TemporadaId,
    string Torneo,
    string Edicion,
    string Estado,
    int CupoDirectoLiga,
    int CupoPrevia,
    int TotalEsperadoLiga,
    long ClasificadosLigaActuales
);

public record EquipoDisponibleDto(
    string Id,
    string Nombre,
    string Pais,
    int? RankingConmebol,
    string? EscudoUrl
);

public record EquipoInscritoRequest(
    string EquipoId,
    string EtiquetaCampeon = "NINGUNA"
);

public record InscripcionRequest(
    List<EquipoInscritoRequest> DirectosLiga,
    List<EquipoInscritoRequest> FasePrevia
);

public record ResultadoRequest(
    int GolesLocal,
    int GolesVisitante,
    int? PenalesLocal = null,
    int? PenalesVisitante = null,
    List<string>? GoleadoresLocal = null,
    List<string>? GoleadoresVisita = null
);

public record InstanciaFiltroItem(string Fase, string Jornada, string Etiqueta);

public enum TabSorteo
{
    Bolilleros,
    Resultados
}

public record RondaSorteoOpcion(string Codigo, string Etiqueta);

public record ActualizarPartidoRequest(DateTime? FechaHora, string? Estadio);

public record VideoDestacadoDto(
    string VideoId,
    string Titulo,
    string Subtitulo,
    string Duracion
);

public sealed record HistorialEdicionDto(
    long TemporadaId,
    string Edicion,
    bool Activa,
    string Estado,
    EquipoResumenDto? Campeon,
    EquipoResumenDto? Subcampeon
);