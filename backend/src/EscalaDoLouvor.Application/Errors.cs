using EscalaDoLouvor.Domain.Common;

namespace EscalaDoLouvor.Application;

/// <summary>
/// Catálogo de erros dos casos de uso. As mensagens em português são as
/// mesmas da API original; os códigos são estáveis para clientes e logs.
/// </summary>
public static class AppErrors
{
    public static Error HinoNaoEncontrado() =>
        Error.NotFound("hino.not_found", "Hino não encontrado.");

    public static Error MusicoNaoEncontrado() =>
        Error.NotFound("musico.not_found", "Músico não encontrado.");

    public static Error EscalaNaoEncontrada() =>
        Error.NotFound("plan.not_found", "Domingo não encontrado na escala.");

    public static Error HinoEmUso() => Error.Conflict(
        "hino.in_use",
        "Este hino já está em alguma escala. Ajuste as escalas antes de removê-lo.");

    public static Error RepertorioMinimoHinos() => Error.Conflict(
        "hino.min_repertoire",
        "O repertório precisa de pelo menos 2 hinos.");

    public static Error HinoIdInvalido() =>
        Error.Validation("hino.invalid_id", "Identificador de hino inválido.");

    public static Error MusicoIdInvalido() =>
        Error.Validation("musico.invalid_id", "Identificador de músico inválido.");

    public static Error MusicoIdDeveSerInteiro() => Error.Validation(
        "musico.id_must_be_integer",
        "O campo \"musicoId\" deve ser um número inteiro.");

    public static Error ModoInvalido() => Error.Validation(
        "generate.invalid_mode",
        "O campo \"mode\" deve ser \"quarter\", \"month\" ou \"date\".");

    public static Error ParametrosMesInvalidos() => Error.Validation(
        "generate.invalid_month",
        "Informe \"year\" e \"month\" (1 a 12) para gerar por mês.");

    public static Error SemDomingosNoPeriodo() => Error.Validation(
        "generate.no_sundays",
        "Não há domingos restantes neste período.");

    public static Error HinoForaDoRepertorio(int id) => Error.Validation(
        "plan.hymn_not_in_repertoire",
        $"Hino {id} não existe no repertório.");

    public static Error MusicoNaoEncontradoPorId(int id) => Error.Validation(
        "plan.musician_not_found",
        $"Músico {id} não encontrado.");

    public static Error MusicoNaoTocaInstrumento(string name, string instrumento) =>
        Error.Validation(
            "plan.musician_cannot_play",
            $"{name} não toca/canta \"{instrumento}\".");

    public static Error StatusEscalaInvalido() => Error.Validation(
        "plan.invalid_status",
        "O campo \"status\" deve ser \"draft\" ou \"confirmed\".");

    public static Error InstrumentoInvalido() => Error.Validation(
        "response.invalid_instrument",
        "O campo \"instrumento\" deve ser uma função válida.");

    public static Error StatusRespostaInvalido() => Error.Validation(
        "response.invalid_status",
        "O campo \"status\" deve ser \"can\" ou \"cannot\".");

    public static Error MusicoNaoEscalado(string name, string instrumento) =>
        Error.Validation(
            "response.not_assigned",
            $"{name} não está escalado em {instrumento} neste domingo.");

    public static Error TipoAssistenteInvalido() => Error.Validation(
        "assistant.invalid_kind",
        "O campo \"kind\" deve ser \"problemas\", \"explain\", \"ask\" ou \"whatsapp\".");

    public static Error FormatoDataIsoInvalido(string field) => Error.Validation(
        "validation.date_format",
        $"O campo \"{field}\" deve ser uma data no formato AAAA-MM-DD.");

    public static Error DataIsoInvalida(string field) => Error.Validation(
        "validation.date_invalid",
        $"O campo \"{field}\" não é uma data válida.");
}
