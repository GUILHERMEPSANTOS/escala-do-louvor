using EscalaDoLouvor.Application.Abstractions;
using EscalaDoLouvor.Domain;
using EscalaDoLouvor.Domain.Common;

namespace EscalaDoLouvor.Application.UseCases;

/// <summary>
/// Validação das atribuições de um domingo contra o estado atual da
/// equipe: o músico existe, toca a função e não está duplicado. A
/// invariante "ninguém em duas funções" também é garantida pela entidade
/// <see cref="SundayPlan"/>; aqui ela é checada na ordem das funções para
/// a mensagem apontar o primeiro conflito, como na API original.
/// </summary>
public sealed class PlanAssignmentValidator(IMusicianRepository musicians)
{
    public async Task<Result<IReadOnlyDictionary<Instrument, int>>> ValidateAsync(
        IReadOnlyDictionary<string, int?> requested,
        CancellationToken cancellationToken)
    {
        var assignments = new Dictionary<Instrument, int>();
        var used = new HashSet<int>();

        foreach (var instrument in Instruments.All)
        {
            if (!requested.TryGetValue(Instruments.ToName(instrument), out var musicianId)
                || musicianId is null)
            {
                continue;
            }

            var musician = await musicians.GetByIdAsync(musicianId.Value, cancellationToken);
            if (musician is null)
            {
                return Result.Failure<IReadOnlyDictionary<Instrument, int>>(
                    AppErrors.MusicianNotFoundById(musicianId.Value));
            }

            if (!musician.Plays(instrument))
            {
                return Result.Failure<IReadOnlyDictionary<Instrument, int>>(
                    AppErrors.MusicianCannotPlay(
                        musician.Name, Instruments.ToName(instrument)));
            }

            if (!used.Add(musicianId.Value))
            {
                return Result.Failure<IReadOnlyDictionary<Instrument, int>>(
                    Error.Validation(
                        "plan.double_instrument",
                        "A mesma pessoa não pode ocupar duas funções no mesmo domingo."));
            }

            assignments[instrument] = musicianId.Value;
        }

        return Result.Success<IReadOnlyDictionary<Instrument, int>>(assignments);
    }
}
