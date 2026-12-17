namespace EscalaDoLouvor.Application.Dtos;

/// <summary>
/// Corpos de requisição. Campos anuláveis distinguem "ausente" de
/// "presente", como a API original fazia com <c>undefined</c>.
/// </summary>
public sealed record GenerateRequestDto(
    string? Mode,
    string? Date,
    int? Year,
    int? Month,
    string? LeaderWords);

public sealed record UpdatePlanRequestDto(
    IReadOnlyList<int>? HymnIds,
    IReadOnlyDictionary<string, int?>? Assignments,
    string? LeaderWords,
    string? Status);

public sealed record HymnRequestDto(
    string? Title,
    string? MusicalKey,
    string? ReferenceKey,
    string? Lyrics,
    IReadOnlyList<string>? Keywords);

public sealed record MusicianRequestDto(
    string? Name,
    IReadOnlyList<string>? Instruments);

public sealed record SetUnavailableRequestDto(
    int? MusicianId,
    IReadOnlyList<string>? Dates);

public sealed record SetResponseRequestDto(
    string? Date,
    int? MusicianId,
    string? Instrument,
    string? Status);

public sealed record ApplySubstituteRequestDto(
    string? Date,
    string? Instrument,
    int? MusicianId);

public sealed record AssistantRequestDto(
    string? Kind,
    string? Date,
    string? Question);

public sealed record ExportRequestDto(
    IReadOnlyList<string>? Dates);
