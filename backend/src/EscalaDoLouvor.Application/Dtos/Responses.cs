namespace EscalaDoLouvor.Application.Dtos;

public sealed record GenerateResponseDto(IReadOnlyList<SundayPlanDto> Plans);

public sealed record ResponseResultDto(
    VolunteerResponseDto Response,
    MusicianDto? Suggestion);

public sealed record AssistantProblemsDto(IReadOnlyList<ProblemDto> Problems);

public sealed record AssistantExplainDto(IReadOnlyList<string> Lines);

public sealed record AssistantAskDto(string Answer);

public sealed record AssistantWhatsAppDto(string Text);

public sealed record OkDto(bool Ok);
