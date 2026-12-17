using System.Text.Json.Serialization;

namespace EscalaDoLouvor.Application.Dtos;

/// <summary>
/// Contratos JSON devolvidos pela API, idênticos aos que a interface já
/// consome (camelCase, datas ISO, status em inglês).
/// </summary>
public sealed record HymnDto(
    int Id,
    string Title,
    string MusicalKey,
    string ReferenceKey,
    string Lyrics,
    IReadOnlyList<string> Keywords,
    int TimesUsed,
    string? LastUsedDate);

public sealed record MusicianDto(
    int Id,
    string Name,
    IReadOnlyList<string> Instruments,
    int TimesScheduled,
    string? LastScheduledDate);

public sealed record SundayPlanDto(
    string Date,
    string LeaderWords,
    IReadOnlyList<int> HymnIds,
    IReadOnlyDictionary<string, int> Assignments,
    string Status);

public sealed record VolunteerResponseDto(
    string Date,
    int MusicianId,
    string Instrument,
    string Status);

public sealed record AppStateDto(
    IReadOnlyList<HymnDto> Hymns,
    IReadOnlyList<MusicianDto> Musicians,
    IReadOnlyList<SundayPlanDto> Plans,
    IReadOnlyDictionary<string, IReadOnlyList<string>> Unavailable,
    IReadOnlyList<VolunteerResponseDto> Responses);

public sealed record ProblemFixDto(
    string Kind,
    string Date,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Instrument,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    int? MusicianId,
    string Label);

public sealed record ProblemDto(
    string Kind,
    string? Date,
    string Title,
    string Detail,
    ProblemFixDto? Fix);
