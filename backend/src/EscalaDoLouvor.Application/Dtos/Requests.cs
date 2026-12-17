namespace EscalaDoLouvor.Application.Dtos;

/// <summary>
/// Corpos de requisição. Campos anuláveis distinguem "ausente" de
/// "presente", como a API original fazia com <c>undefined</c>.
/// </summary>
public sealed record GenerateRequestDto(
    string? Modo,
    string? Date,
    int? Ano,
    int? Mes,
    string? PalavraDoLider);

public sealed record UpdatePlanRequestDto(
    IReadOnlyList<int>? HinosIds,
    IReadOnlyDictionary<string, int?>? Alocacoes,
    string? PalavraDoLider,
    string? Status);

public sealed record HymnRequestDto(
    string? Titulo,
    string? TomMusical,
    string? TomReferencia,
    string? Letra,
    IReadOnlyList<string>? PalavrasChave);

public sealed record MusicianRequestDto(
    string? Name,
    IReadOnlyList<string>? Instrumentos);

public sealed record SetUnavailableRequestDto(
    int? MusicoId,
    IReadOnlyList<string>? Datas);

public sealed record SetResponseRequestDto(
    string? Date,
    int? MusicoId,
    string? Instrumento,
    string? Status);

public sealed record ApplySubstituteRequestDto(
    string? Date,
    string? Instrumento,
    int? MusicoId);

public sealed record AssistantRequestDto(
    string? Kind,
    string? Date,
    string? Pergunta);

public sealed record ExportRequestDto(
    IReadOnlyList<string>? Datas);
