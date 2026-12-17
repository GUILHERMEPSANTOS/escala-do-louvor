using EscalaDoLouvor.Application.Dtos;
using FluentValidation;

namespace EscalaDoLouvor.Application.Validation;

/// <summary>
/// Validadores de formato dos corpos de requisição. Regras que dependem
/// do estado (existência, capacidade, conflitos) ficam nos casos de uso e
/// no domínio.
/// </summary>
public sealed class HymnRequestValidator : AbstractValidator<HymnRequestDto>
{
    public HymnRequestValidator()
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

public sealed class MusicianRequestValidator : AbstractValidator<MusicianRequestDto>
{
    public MusicianRequestValidator()
    {
        RuleFor(requisicao => requisicao.Name)
            .RequiredString("nome", 120);
        RuleFor(requisicao => requisicao.Instrumentos)
            .StringArray("instruments", maxItems: 6);
    }
}

public sealed class GenerateRequestValidator : AbstractValidator<GenerateRequestDto>
{
    public GenerateRequestValidator()
    {
        RuleFor(requisicao => requisicao.Modo)
            .Must(modo => modo is "quarter" or "mes" or "data")
            .WithMessage("O campo \"modo\" deve ser \"quarter\", \"mes\" ou \"data\".");
        RuleFor(requisicao => requisicao.PalavraDoLider)
            .OptionalString("palavraDoLider", 200);
    }
}

public sealed class UpdatePlanRequestValidator : AbstractValidator<UpdatePlanRequestDto>
{
    public UpdatePlanRequestValidator()
    {
        RuleFor(requisicao => requisicao.PalavraDoLider)
            .OptionalString("palavraDoLider", 200);
        RuleFor(requisicao => requisicao.Status)
            .Must(status => status is null or "draft" or "confirmed")
            .WithMessage("O campo \"status\" deve ser \"draft\" ou \"confirmed\".");
    }
}

public sealed class SetUnavailableRequestValidator
    : AbstractValidator<SetUnavailableRequestDto>
{
    public SetUnavailableRequestValidator()
    {
        RuleFor(requisicao => requisicao.MusicoId)
            .NotNull()
            .WithMessage("O campo \"musicoId\" deve ser um número inteiro.");
        RuleFor(requisicao => requisicao.Datas)
            .StringArray("datas");
    }
}

public sealed class SetResponseRequestValidator : AbstractValidator<SetResponseRequestDto>
{
    public SetResponseRequestValidator()
    {
        RuleFor(requisicao => requisicao.MusicoId)
            .NotNull()
            .WithMessage("O campo \"musicoId\" deve ser um número inteiro.");
    }
}

public sealed class ApplySubstituteRequestValidator
    : AbstractValidator<ApplySubstituteRequestDto>
{
    public ApplySubstituteRequestValidator()
    {
        RuleFor(requisicao => requisicao.MusicoId)
            .NotNull()
            .WithMessage("O campo \"musicoId\" deve ser um número inteiro.");
    }
}

public sealed class AssistantRequestValidator : AbstractValidator<AssistantRequestDto>
{
    public AssistantRequestValidator()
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

public sealed class ExportRequestValidator : AbstractValidator<ExportRequestDto>
{
    public ExportRequestValidator()
    {
        RuleFor(requisicao => requisicao.Datas)
            .StringArray("datas");
    }
}
