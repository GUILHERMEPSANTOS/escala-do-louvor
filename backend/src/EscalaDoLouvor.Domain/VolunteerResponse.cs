namespace EscalaDoLouvor.Domain;

/// <summary>Resposta do voluntário: "Posso" ou "Não posso".</summary>
public enum ResponseStatus
{
    Can,
    Cannot,
}

/// <summary>
/// Resposta de um voluntário para uma função em um domingo. Existe no
/// máximo uma resposta por (data, músico, função); responder de novo
/// substitui a anterior.
/// </summary>
public sealed class VolunteerResponse
{
    private VolunteerResponse()
    {
    }

    public VolunteerResponse(
        DateOnly date,
        int musicianId,
        Instrument instrument,
        ResponseStatus status)
    {
        Date = date;
        MusicianId = musicianId;
        Instrument = instrument;
        Status = status;
    }

    /// <summary>Identificador surrogate; preserva a ordem de registro das respostas.</summary>
    public long Id { get; private set; }

    public DateOnly Date { get; private set; }

    public int MusicianId { get; private set; }

    public Instrument Instrument { get; private set; }

    public ResponseStatus Status { get; private set; }
}
