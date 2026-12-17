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
        RuleFor(request => request.Titulo)
            .RequiredString("title", 160);
        RuleFor(request => request.TomMusical)
            .OptionalString("tomMusical", 20);
        RuleFor(request => request.TomReferencia)
            .OptionalString("tomReferencia", 20);
        RuleFor(request => request.Letra)
            .OptionalString("letra");
        RuleFor(request => request.PalavrasChave)
            .StringArray("palavrasChave");
    }
}

public sealed class MusicianRequestValidator : AbstractValidator<MusicianRequestDto>
{
    public MusicianRequestValidator()
    {
        RuleFor(request => request.Name)
            .RequiredString("name", 120);
        RuleFor(request => request.Instrumentos)
            .StringArray("instruments", maxItems: 6);
    }
}

public sealed class GenerateRequestValidator : AbstractValidator<GenerateRequestDto>
{
    public GenerateRequestValidator()
    {
        RuleFor(request => request.Modo)
            .Must(mode => mode is "quarter" or "month" or "date")
            .WithMessage("O campo \"mode\" deve ser \"quarter\", \"month\" ou \"date\".");
        RuleFor(request => request.PalavraDoLider)
            .OptionalString("palavraDoLider", 200);
    }
}

public sealed class UpdatePlanRequestValidator : AbstractValidator<UpdatePlanRequestDto>
{
    public UpdatePlanRequestValidator()
    {
        RuleFor(request => request.PalavraDoLider)
            .OptionalString("palavraDoLider", 200);
        RuleFor(request => request.Status)
            .Must(status => status is null or "draft" or "confirmed")
            .WithMessage("O campo \"status\" deve ser \"draft\" ou \"confirmed\".");
    }
}

public sealed class SetUnavailableRequestValidator
    : AbstractValidator<SetUnavailableRequestDto>
{
    public SetUnavailableRequestValidator()
    {
        RuleFor(request => request.MusicoId)
            .NotNull()
            .WithMessage("O campo \"musicoId\" deve ser um número inteiro.");
        RuleFor(request => request.Datas)
            .StringArray("dates");
    }
}

public sealed class SetResponseRequestValidator : AbstractValidator<SetResponseRequestDto>
{
    public SetResponseRequestValidator()
    {
        RuleFor(request => request.MusicoId)
            .NotNull()
            .WithMessage("O campo \"musicoId\" deve ser um número inteiro.");
    }
}

public sealed class ApplySubstituteRequestValidator
    : AbstractValidator<ApplySubstituteRequestDto>
{
    public ApplySubstituteRequestValidator()
    {
        RuleFor(request => request.MusicoId)
            .NotNull()
            .WithMessage("O campo \"musicoId\" deve ser um número inteiro.");
    }
}

public sealed class AssistantRequestValidator : AbstractValidator<AssistantRequestDto>
{
    public AssistantRequestValidator()
    {
        RuleFor(request => request.Kind)
            .Must(kind => kind is "problemas" or "explain" or "ask" or "whatsapp")
            .WithMessage(
                "O campo \"kind\" deve ser \"problemas\", \"explain\", \"ask\" ou \"whatsapp\".");
        RuleFor(request => request.Date)
            .RequiredString("date", 10)
            .When(request => request.Kind is "explain" or "whatsapp");
        RuleFor(request => request.Pergunta)
            .RequiredString("pergunta", 500)
            .When(request => request.Kind is "ask");
    }
}

public sealed class ExportRequestValidator : AbstractValidator<ExportRequestDto>
{
    public ExportRequestValidator()
    {
        RuleFor(request => request.Datas)
            .StringArray("dates");
    }
}
