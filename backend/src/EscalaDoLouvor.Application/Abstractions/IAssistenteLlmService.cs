using EscalaDoLouvor.Domain;
using EscalaDoLouvor.Domain.Common;

namespace EscalaDoLouvor.Application.Abstractions;

/// <summary>
/// Serviço de LLM para responder perguntas do assistente em linguagem natural
/// usando os dados reais do contexto da escala.
/// </summary>
public interface IAssistenteLlmService
{
    Task<Result<string>> ResponderAsync(
        string pergunta,
        ContextoAssistente contexto,
        CancellationToken cancellationToken);
}
