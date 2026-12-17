using System.Text.Json.Serialization;

namespace EscalaDoLouvor.Application.Dtos;

/// <summary>
/// Contratos JSON devolvidos pela API, idênticos aos que a interface já
/// consome (camelCase, datas ISO, status em inglês).
/// </summary>
public sealed record HinoDto(
    int Id,
    string Titulo,
    string TomMusical,
    string TomReferencia,
    string Letra,
    IReadOnlyList<string> PalavrasChave,
    int VezesUsado,
    string? UltimaDataUso);

public sealed record MusicoDto(
    int Id,
    string Name,
    IReadOnlyList<string> Instrumentos,
    int VezesEscalado,
    string? UltimaDataEscalado);

public sealed record EscalaDomingoDto(
    string Date,
    string PalavraDoLider,
    IReadOnlyList<int> HinosIds,
    IReadOnlyDictionary<string, int> Alocacoes,
    string Status);

public sealed record RespostaVoluntarioDto(
    string Date,
    int MusicoId,
    string Instrumento,
    string Status);

public sealed record EstadoAppDto(
    IReadOnlyList<HinoDto> Hinos,
    IReadOnlyList<MusicoDto> Musicos,
    IReadOnlyList<EscalaDomingoDto> Escalas,
    IReadOnlyDictionary<string, IReadOnlyList<string>> Indisponiveis,
    IReadOnlyList<RespostaVoluntarioDto> Respostas);

public sealed record CorrecaoProblemaDto(
    string Kind,
    string Date,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Instrumento,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    int? MusicoId,
    string Rotulo);

public sealed record ProblemaDto(
    string Kind,
    string? Date,
    string Titulo,
    string Detalhe,
    CorrecaoProblemaDto? Correcao);
