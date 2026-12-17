namespace EscalaDoLouvor.Application.Dtos;

/// <summary>
/// Corpos de requisição. Campos anuláveis distinguem "ausente" de
/// "presente", como a API original fazia com <c>undefined</c>.
/// </summary>
public sealed record GerarEscalasRequestDto(
    string? Modo,
    string? Date,
    int? Ano,
    int? Mes,
    string? PalavraDoLider);

public sealed record AtualizarEscalaRequestDto(
    IReadOnlyList<int>? HinosIds,
    IReadOnlyDictionary<string, int?>? Alocacoes,
    string? PalavraDoLider,
    string? Status);

public sealed record HinoRequestDto(
    string? Titulo,
    string? TomMusical,
    string? TomReferencia,
    string? Letra,
    IReadOnlyList<string>? PalavrasChave);

public sealed record MusicoRequestDto(
    string? Name,
    IReadOnlyList<string>? Instrumentos);

public sealed record DefinirIndisponibilidadeRequestDto(
    int? MusicoId,
    IReadOnlyList<string>? Datas);

public sealed record RegistrarRespostaRequestDto(
    string? Date,
    int? MusicoId,
    string? Instrumento,
    string? Status);

public sealed record AplicarSubstitutoRequestDto(
    string? Date,
    string? Instrumento,
    int? MusicoId);

public sealed record AssistenteRequestDto(
    string? Kind,
    string? Date,
    string? Pergunta);

public sealed record ExportarRequestDto(
    IReadOnlyList<string>? Datas);
