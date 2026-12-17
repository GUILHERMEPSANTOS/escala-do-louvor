using EscalaDoLouvor.Application.Abstractions;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.Mapping;
using EscalaDoLouvor.Domain.Common;

namespace EscalaDoLouvor.Application.UseCases;

/// <summary>Estado completo do aplicativo (GET /api/state).</summary>
public sealed class GetStateUseCase(
    IHymnRepository hymns,
    IMusicianRepository musicians,
    IPlanRepository plans,
    IVolunteerResponseRepository responses)
{
    public async Task<Result<AppStateDto>> ExecuteAsync(CancellationToken cancellationToken)
    {
        var state = StateMapper.ToAppState(
            await hymns.GetAllReadOnlyAsync(cancellationToken),
            await musicians.GetAllReadOnlyAsync(cancellationToken),
            await plans.GetAllReadOnlyAsync(cancellationToken),
            await responses.GetAllReadOnlyAsync(cancellationToken));
        return Result.Success(state);
    }
}
