namespace EscalaDoLouvor.Application.Dtos;

public sealed record GerarEscalasResponseDto(IReadOnlyList<EscalaDomingoDto> Escalas);

public sealed record ResultadoRespostaDto(
    RespostaVoluntarioDto Response,
    MusicoDto? Sugestao);

public sealed record ProblemasAssistenteDto(IReadOnlyList<ProblemaDto> Problemas);

public sealed record ExplicacaoAssistenteDto(IReadOnlyList<string> Linhas);

public sealed record RespostaAssistenteDto(string Resposta);

public sealed record WhatsAppAssistenteDto(string Text);

public sealed record OkDto(bool Ok);
