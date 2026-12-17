namespace EscalaDoLouvor.Application.Dtos;

public sealed record GenerateResponseDto(IReadOnlyList<SundayPlanDto> Escalas);

public sealed record ResponseResultDto(
    VolunteerResponseDto Response,
    MusicianDto? Sugestao);

public sealed record AssistantProblemsDto(IReadOnlyList<ProblemDto> Problemas);

public sealed record AssistantExplainDto(IReadOnlyList<string> Linhas);

public sealed record AssistantAskDto(string Resposta);

public sealed record AssistantWhatsAppDto(string Text);

public sealed record OkDto(bool Ok);
