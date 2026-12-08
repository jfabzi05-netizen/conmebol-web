namespace CONMEBOL_Web.Models;

public record EquipoResumenDto(
    string Id,
    string Nombre,
    string Codigo,
    string Pais,
    string? EscudoUrl,
    string Ranking,
    int? PosicionLiga,
    string? EtiquetaCampeon,
    bool ClasificadoFaseLiga,
    bool TransferidoDesdeLib
);

public record PartidoResumenDto(
    long Id,
    long? LlaveId,
    string Fase,
    string Jornada,
    DateTime? FechaHora,
    string? Estadio,
    string Estado,
    EquipoResumenDto? Local,
    EquipoResumenDto? Visitante,
    int? GolesLocal,
    int? GolesVisitante,
    int? PenalesLocal,
    int? PenalesVisitante,
    List<string>? GoleadoresLocal = null,
    List<string>? GoleadoresVisita = null
);

public record ProyeccionSlotDto(
    string EtiquetaPlaceholder,
    EquipoResumenDto? Candidato1,
    EquipoResumenDto? Candidato2
);

public record LlaveEliminatoriaDto(
    long? LlaveId,
    string Fase,
    int NumeroLlave,
    EquipoResumenDto? EquipoA,
    EquipoResumenDto? EquipoB,
    ProyeccionSlotDto? ProyeccionA,
    ProyeccionSlotDto? ProyeccionB,
    int? GolesGlobalA,
    int? GolesGlobalB,
    bool Resuelta,
    string? GanadorId,
    PartidoResumenDto? PartidoIda,
    PartidoResumenDto? PartidoVuelta,
    PartidoResumenDto? PartidoUnico
);

public record VistaSorteosDto(
    long TemporadaId,
    string Torneo,
    string Edicion,
    string Estado,
    int CupoDirectoLiga,
    int CupoPrevia,
    int TotalEsperadoLiga,
    Dictionary<int, List<EquipoResumenDto>> BombosPrevia,
    Dictionary<int, List<EquipoResumenDto>> BombosLiga,
    Dictionary<int, List<EquipoResumenDto>> BombosFinal,
    List<EquipoResumenDto> EquiposInscritos,
    List<LlaveEliminatoriaDto> LlavesSorteadasPrevia,
    List<LlaveEliminatoriaDto> LlavesSorteadasPlayoff
);

public record VistaFasePreviaDto(
    string Estado,
    bool Disponible,
    int TotalLlaves,
    int LlavesResueltas,
    List<LlaveEliminatoriaDto> Llaves
);

public record TablaPosicionDto(
    int Posicion,
    EquipoResumenDto Equipo,
    int Pj,
    int Pg,
    int Pe,
    int Pp,
    int Gf,
    int Gc,
    int Dg,
    int GolesVisitante,
    int Pts,
    string Zona
);

public record JornadaLigaDto(
    int NumeroJornada,
    string Jornada,
    string Etiqueta,
    bool Completada,
    List<PartidoResumenDto> Partidos
);

public record VistaFaseLigaDto(
    string Estado,
    bool Disponible,
    int JornadaActualSugerida,
    List<TablaPosicionDto> TablaPosiciones,
    List<JornadaLigaDto> Jornadas
);

public record VistaFaseFinalDto(
    string Estado,
    bool FaseLigaDisponible,
    bool FaseFinalDisponible,
    List<LlaveEliminatoriaDto> Playoffs,
    List<LlaveEliminatoriaDto> Octavos,
    List<LlaveEliminatoriaDto> Cuartos,
    List<LlaveEliminatoriaDto> Semifinales,
    LlaveEliminatoriaDto? FinalTorneo
);

public record DetallePartidoDto(
    PartidoResumenDto Partido,
    LlaveEliminatoriaDto? ContextoLlave
);

public record VistaCarruselDto(
    int IndiceFoco,
    List<PartidoResumenDto> Partidos
);

public record VistaPartidosDto(
    string Estado,
    string? FaseSugerida,
    List<string> FasesDisponibles,
    List<EquipoResumenDto> Equipos,
    List<PartidoResumenDto> Partidos
);