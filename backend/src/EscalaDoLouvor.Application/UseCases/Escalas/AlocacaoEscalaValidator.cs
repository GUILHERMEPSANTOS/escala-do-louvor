using EscalaDoLouvor.Application.Abstractions;
using EscalaDoLouvor.Domain;
using EscalaDoLouvor.Domain.Common;

namespace EscalaDoLouvor.Application.UseCases;

/// <summary>
/// Validação das atribuições de um domingo contra o estado atual da
/// equipe: o músico existe, toca a função e não está duplicado. A
/// invariante "ninguém em duas funções" também é garantida pela entidade
/// <see cref="EscalaDomingo"/>; aqui ela é checada na ordem das funções para
/// a mensagem apontar o primeiro conflito, como na API original.
/// </summary>
public sealed class AlocacaoEscalaValidator(IMusicoRepository musicos)
{
    public async Task<Result<IReadOnlyDictionary<Instrumento, int>>> ValidateAsync(
        IReadOnlyDictionary<string, int?> requested,
        CancellationToken cancellationToken)
    {
        var alocacoes = new Dictionary<Instrumento, int>();
        var usados = new HashSet<int>();

        foreach (var instrumento in Instrumentos.Todos)
        {
            if (!requested.TryGetValue(Instrumentos.ParaNome(instrumento), out var musicoId)
                || musicoId is null)
            {
                continue;
            }

            var musico = await musicos.GetByIdAsync(musicoId.Value, cancellationToken);
            if (musico is null)
            {
                return Result.Failure<IReadOnlyDictionary<Instrumento, int>>(
                    AppErrors.MusicoNaoEncontradoPorId(musicoId.Value));
            }

            if (!musico.Toca(instrumento))
            {
                return Result.Failure<IReadOnlyDictionary<Instrumento, int>>(
                    AppErrors.MusicoNaoTocaInstrumento(
                        musico.Name, Instrumentos.ParaNome(instrumento)));
            }

            if (!usados.Add(musicoId.Value))
            {
                return Result.Failure<IReadOnlyDictionary<Instrumento, int>>(
                    Error.Validation(
                        "escala.double_instrument",
                        "A mesma pessoa não pode ocupar duas funções no mesmo domingo."));
            }

            alocacoes[instrumento] = musicoId.Value;
        }

        return Result.Success<IReadOnlyDictionary<Instrumento, int>>(alocacoes);
    }
}
