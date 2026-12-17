using EscalaDoLouvor.Domain.Common;

namespace EscalaDoLouvor.Application;

/// <summary>
/// Catálogo de erros dos casos de uso. As mensagens em português são as
/// mesmas da API original; os códigos são estáveis para clientes e logs.
/// </summary>
public static class AppErrors
{
    public static Error HymnNotFound() =>
        Error.NotFound("hymn.not_found", "Hino não encontrado.");

    public static Error MusicianNotFound() =>
        Error.NotFound("musician.not_found", "Músico não encontrado.");

    public static Error PlanNotFound() =>
        Error.NotFound("plan.not_found", "Domingo não encontrado na escala.");

    public static Error HymnInUse() => Error.Conflict(
        "hymn.in_use",
        "Este hino já está em alguma escala. Ajuste as escalas antes de removê-lo.");

    public static Error HymnMinRepertoire() => Error.Conflict(
        "hymn.min_repertoire",
        "O repertório precisa de pelo menos 2 hinos.");

    public static Error InvalidHymnId() =>
        Error.Validation("hymn.invalid_id", "Identificador de hino inválido.");

    public static Error InvalidMusicianId() =>
        Error.Validation("musician.invalid_id", "Identificador de músico inválido.");

    public static Error MusicianIdMustBeInteger() => Error.Validation(
        "musician.id_must_be_integer",
        "O campo \"musicianId\" deve ser um número inteiro.");

    public static Error InvalidMode() => Error.Validation(
        "generate.invalid_mode",
        "O campo \"mode\" deve ser \"quarter\", \"month\" ou \"date\".");

    public static Error InvalidMonthParams() => Error.Validation(
        "generate.invalid_month",
        "Informe \"year\" e \"month\" (1 a 12) para gerar por mês.");

    public static Error NoSundays() => Error.Validation(
        "generate.no_sundays",
        "Não há domingos restantes neste período.");

    public static Error HymnNotInRepertoire(int id) => Error.Validation(
        "plan.hymn_not_in_repertoire",
        $"Hino {id} não existe no repertório.");

    public static Error MusicianNotFoundById(int id) => Error.Validation(
        "plan.musician_not_found",
        $"Músico {id} não encontrado.");

    public static Error MusicianCannotPlay(string name, string instrument) =>
        Error.Validation(
            "plan.musician_cannot_play",
            $"{name} não toca/canta \"{instrument}\".");

    public static Error InvalidPlanStatus() => Error.Validation(
        "plan.invalid_status",
        "O campo \"status\" deve ser \"draft\" ou \"confirmed\".");

    public static Error InvalidInstrument() => Error.Validation(
        "response.invalid_instrument",
        "O campo \"instrument\" deve ser uma função válida.");

    public static Error InvalidResponseStatus() => Error.Validation(
        "response.invalid_status",
        "O campo \"status\" deve ser \"can\" ou \"cannot\".");

    public static Error MusicianNotAssigned(string name, string instrument) =>
        Error.Validation(
            "response.not_assigned",
            $"{name} não está escalado em {instrument} neste domingo.");

    public static Error InvalidAssistantKind() => Error.Validation(
        "assistant.invalid_kind",
        "O campo \"kind\" deve ser \"problems\", \"explain\", \"ask\" ou \"whatsapp\".");

    public static Error IsoDateFormat(string field) => Error.Validation(
        "validation.date_format",
        $"O campo \"{field}\" deve ser uma data no formato AAAA-MM-DD.");

    public static Error IsoDateInvalid(string field) => Error.Validation(
        "validation.date_invalid",
        $"O campo \"{field}\" não é uma data válida.");
}
