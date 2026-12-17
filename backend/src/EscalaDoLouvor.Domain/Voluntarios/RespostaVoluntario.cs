namespace EscalaDoLouvor.Domain;

/// <summary>Resposta do voluntário: "Posso" ou "Não posso".</summary>
public enum StatusResposta
{
    Can,
    Cannot,
}

/// <summary>
/// Resposta de um voluntário para uma função em um domingo. Existe no
/// máximo uma resposta por (data, músico, função); responder de novo
/// substitui a anterior.
/// </summary>
public sealed class RespostaVoluntario
{
    private RespostaVoluntario()
    {
    }

    public RespostaVoluntario(
        DateOnly data,
        int musicoId,
        Instrumento instrumento,
        StatusResposta status)
    {
        Date = data;
        MusicoId = musicoId;
        Instrumento = instrumento;
        Status = status;
    }

    /// <summary>Identificador surrogate; preserva a ordem de registro das respostas.</summary>
    public long Id { get; private set; }

    public DateOnly Date { get; private set; }

    public int MusicoId { get; private set; }

    public Instrumento Instrumento { get; private set; }

    public StatusResposta Status { get; private set; }
}
