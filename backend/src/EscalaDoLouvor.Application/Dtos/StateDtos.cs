using System.Text.Json.Serialization;

namespace EscalaDoLouvor.Application.Dtos;

/// <summary>
/// Contratos JSON devolvidos pela API, idênticos aos que a interface já
/// consome (camelCase, datas ISO, status em inglês).
/// </summary>
public sealed record HymnDto(
    int Id,
    string Titulo,
    string TomMusical,
    string TomReferencia,
    string Letra,
    IReadOnlyList<string> PalavrasChave,
    int VezesUsado,
    string? UltimaDataUso);

public sealed record MusicianDto(
    int Id,
    string Name,
    IReadOnlyList<string> Instrumentos,
    int VezesEscalado,
    string? UltimaDataEscalado);

public sealed record SundayPlanDto(
    string Date,
    string PalavraDoLider,
    IReadOnlyList<int> HinosIds,
    IReadOnlyDictionary<string, int> Alocacoes,
    string Status);

public sealed record VolunteerResponseDto(
    string Date,
    int MusicoId,
    string Instrumento,
    string Status);

public sealed record AppStateDto(
    IReadOnlyList<HymnDto> Hinos,
    IReadOnlyList<MusicianDto> Musicos,
    IReadOnlyList<SundayPlanDto> Escalas,
    IReadOnlyDictionary<string, IReadOnlyList<string>> Indisponiveis,
    IReadOnlyList<VolunteerResponseDto> Respostas);

public sealed record ProblemFixDto(
    string Kind,
    string Date,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Instrumento,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    int? MusicoId,
    string Rotulo);

public sealed record ProblemDto(
    string Kind,
    string? Date,
    string Titulo,
    string Detalhe,
    ProblemFixDto? Correcao);
