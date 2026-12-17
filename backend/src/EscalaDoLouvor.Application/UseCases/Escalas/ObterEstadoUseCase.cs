using EscalaDoLouvor.Application.Abstractions;
using EscalaDoLouvor.Application.Dtos;
using EscalaDoLouvor.Application.Mapping;
using EscalaDoLouvor.Domain.Common;

namespace EscalaDoLouvor.Application.UseCases;

/// <summary>Estado completo do aplicativo (GET /api/state).</summary>
public sealed class ObterEstadoUseCase(
    IHinoRepository hinos,
    IMusicoRepository musicos,
    IEscalaRepository escalas,
    IRespostaVoluntarioRepository respostas)
{
    public async Task<Result<EstadoAppDto>> ExecuteAsync(CancellationToken cancellationToken)
    {
        var state = EstadoMapper.ParaEstadoApp(
            await hinos.GetAllReadOnlyAsync(cancellationToken),
            await musicos.GetAllReadOnlyAsync(cancellationToken),
            await escalas.GetAllReadOnlyAsync(cancellationToken),
            await respostas.GetAllReadOnlyAsync(cancellationToken));
        return Result.Success(state);
    }
}
