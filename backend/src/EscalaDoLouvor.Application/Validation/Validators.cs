using EscalaDoLouvor.Application.Dtos;
using FluentValidation;

namespace EscalaDoLouvor.Application.Validation;

/// <summary>
/// Validadores de formato dos corpos de requisição. Regras que dependem
/// do estado (existência, capacidade, conflitos) ficam nos casos de uso e
/// no domínio.
/// </summary>
public sealed class HinoRequestValidator : AbstractValidator<HinoRequestDto>
{
    public HinoRequestValidator()
    {
        RuleFor(requisicao => requisicao.Titulo)
            .RequiredString("titulo", 160);
        RuleFor(requisicao => requisicao.TomMusical)
            .OptionalString("tomMusical", 20);
        RuleFor(requisicao => requisicao.TomReferencia)
            .OptionalString("tomReferencia", 20);
        RuleFor(requisicao => requisicao.Letra)
            .OptionalString("letra");
        RuleFor(requisicao => requisicao.PalavrasChave)
            .StringArray("palavrasChave");
    }
}

public sealed class MusicoRequestValidator : AbstractValidator<MusicoRequestDto>
{
    public MusicoRequestValidator()
    {
        RuleFor(requisicao => requisicao.Name)
            .RequiredString("nome", 120);
        RuleFor(requisicao => requisicao.Instrumentos)
            .StringArray("instruments", maxItems: 6);
    }
}

public sealed class GerarEscalasRequestValidator : AbstractValidator<GerarEscalasRequestDto>
{
    public GerarEscalasRequestValidator()
    {
        RuleFor(requisicao => requisicao.Modo)
            .Must(modo => modo is "quarter" or "mes" or "data")
            .WithMessage("O campo \"modo\" deve ser \"quarter\", \"mes\" ou \"data\".");
        RuleFor(requisicao => requisicao.PalavraDoLider)
            .OptionalString("palavraDoLider", 200);
    }
}

public sealed class AtualizarEscalaRequestValidator : AbstractValidator<AtualizarEscalaRequestDto>
{
    public AtualizarEscalaRequestValidator()
    {
        RuleFor(requisicao => requisicao.PalavraDoLider)
            .OptionalString("palavraDoLider", 200);
        RuleFor(requisicao => requisicao.Status)
            .Must(status => status is null or "draft" or "confirmed")
            .WithMessage("O campo \"status\" deve ser \"draft\" ou \"confirmed\".");
    }
}

public sealed class DefinirIndisponibilidadeRequestValidator
    : AbstractValidator<DefinirIndisponibilidadeRequestDto>
{
    public DefinirIndisponibilidadeRequestValidator()
    {
        RuleFor(requisicao => requisicao.MusicoId)
            .NotNull()
            .WithMessage("O campo \"musicoId\" deve ser um número inteiro.");
        RuleFor(requisicao => requisicao.Datas)
            .StringArray("datas");
    }
}

public sealed class RegistrarRespostaRequestValidator : AbstractValidator<RegistrarRespostaRequestDto>
{
    public RegistrarRespostaRequestValidator()
    {
        RuleFor(requisicao => requisicao.MusicoId)
            .NotNull()
            .WithMessage("O campo \"musicoId\" deve ser um número inteiro.");
    }
}

public sealed class AplicarSubstitutoRequestValidator
    : AbstractValidator<AplicarSubstitutoRequestDto>
{
    public AplicarSubstitutoRequestValidator()
    {
        RuleFor(requisicao => requisicao.MusicoId)
            .NotNull()
            .WithMessage("O campo \"musicoId\" deve ser um número inteiro.");
    }
}

public sealed class AssistenteRequestValidator : AbstractValidator<AssistenteRequestDto>
{
    public AssistenteRequestValidator()
    {
        RuleFor(requisicao => requisicao.Kind)
            .Must(tipo => tipo is "problemas" or "explain" or "ask" or "whatsapp")
            .WithMessage(
                "O campo \"tipo\" deve ser \"problemas\", \"explain\", \"ask\" ou \"whatsapp\".");
        RuleFor(requisicao => requisicao.Date)
            .RequiredString("data", 10)
            .When(requisicao => requisicao.Kind is "explain" or "whatsapp");
        RuleFor(requisicao => requisicao.Pergunta)
            .RequiredString("pergunta", 500)
            .When(requisicao => requisicao.Kind is "ask");
    }
}

public sealed class ExportarRequestValidator : AbstractValidator<ExportarRequestDto>
{
    public ExportarRequestValidator()
    {
        RuleFor(requisicao => requisicao.Datas)
            .StringArray("datas");
    }
}
