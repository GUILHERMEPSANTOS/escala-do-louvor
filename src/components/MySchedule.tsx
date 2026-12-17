"use client";

import { useMemo, useState } from "react";
import { Check, Undo2, X } from "lucide-react";
import {
  INSTRUMENTS,
  type Hymn,
  type Instrument,
  type Musician,
  type ResponseStatus,
  type SundayPlan,
  type VolunteerResponse,
} from "@/domain/types";
import { formatDate, hymnKeyLabel, hymnTitle } from "@/lib/format";

interface MyScheduleProps {
  plans: SundayPlan[];
  hymns: Hymn[];
  musicians: Musician[];
  responses: VolunteerResponse[];
  busy: boolean;
  onRespond: (
    date: string,
    musicianId: number,
    instrument: Instrument,
    status: ResponseStatus,
  ) => Promise<Musician | null>;
  onApplySubstitute: (
    date: string,
    instrument: Instrument,
    musicianId: number,
  ) => Promise<void>;
}

interface SuggestionState {
  date: string;
  instrument: Instrument;
  substitute: Musician;
}

/** Modo voluntário: a pessoa toca no próprio nome e vê só os domingos dela. */
export function MySchedule({
  plans,
  hymns,
  musicians,
  responses,
  busy,
  onRespond,
  onApplySubstitute,
}: MyScheduleProps) {
  const [musicianId, setMusicianId] = useState<number | null>(null);
  const [suggestion, setSuggestion] = useState<SuggestionState | null>(null);

  const myPlans = useMemo(() => {
    if (musicianId === null) return [];
    return plans
      .filter((plan) => Object.values(plan.assignments).includes(musicianId))
      .sort((a, b) => a.date.localeCompare(b.date));
  }, [plans, musicianId]);

  const responseOf = (
    date: string,
    instrument: Instrument,
  ): ResponseStatus | null =>
    responses.find(
      (item) =>
        item.date === date &&
        item.musicianId === musicianId &&
        item.instrument === instrument,
    )?.status ?? null;

  const handleRespond = async (
    date: string,
    instrument: Instrument,
    status: ResponseStatus,
  ): Promise<void> => {
    if (musicianId === null) return;
    const substitute = await onRespond(date, musicianId, instrument, status);
    setSuggestion(
      substitute !== null ? { date, instrument, substitute } : null,
    );
  };

  return (
    <section className="card" aria-labelledby="minha-escala">
      <h2 id="minha-escala">Só a minha escala</h2>
      <p className="muted">Toque no seu nome para ver os seus domingos.</p>

      <div className="name-grid" role="group" aria-label="Escolha o seu nome">
        {musicians.map((musician) => (
          <button
            key={musician.id}
            type="button"
            className={musicianId === musician.id ? "name-button active" : "name-button"}
            aria-pressed={musicianId === musician.id}
            onClick={() => {
              setMusicianId(musician.id);
              setSuggestion(null);
            }}
          >
            {musician.name}
          </button>
        ))}
      </div>

      {musicianId !== null && (
        <div style={{ marginTop: "1rem" }}>
          {myPlans.length === 0 ? (
            <p className="empty">Você não está escalado em nenhum domingo por enquanto.</p>
          ) : (
            myPlans.map((plan) => {
              const instrument = INSTRUMENTS.find(
                (item) => plan.assignments[item] === musicianId,
              );
              if (instrument === undefined) return null;
              const response = responseOf(plan.date, instrument);
              return (
                <article className="my-sunday" key={plan.date}>
                  <div className="my-sunday-head">
                    <strong>Domingo {formatDate(plan.date)}</strong>
                    <span className={plan.status === "confirmed" ? "badge confirmed" : "badge draft"}>
                      {plan.status === "confirmed" ? "Confirmado" : "Rascunho"}
                    </span>
                  </div>
                  <p>
                    Você toca/canta: <strong>{instrument}</strong>
                  </p>
                  <p className="muted">
                    Hinos:{" "}
                    {plan.hymnIds
                      .map(
                        (id) =>
                          `${hymnTitle(hymns, id)} (${hymnKeyLabel(hymns.find((h) => h.id === id))})`,
                      )
                      .join(" · ")}
                  </p>

                  <div className="response-actions">
                    <button
                      type="button"
                      className={response === "can" ? "can-active" : ""}
                      disabled={busy}
                      onClick={() => void handleRespond(plan.date, instrument, "can")}
                    >
                      <Check size={18} aria-hidden /> Posso
                    </button>
                    <button
                      type="button"
                      className={response === "cannot" ? "cannot-active" : ""}
                      disabled={busy}
                      onClick={() => void handleRespond(plan.date, instrument, "cannot")}
                    >
                      <X size={18} aria-hidden /> Não posso neste domingo
                    </button>
                  </div>

                  {suggestion !== null &&
                    suggestion.date === plan.date &&
                    suggestion.instrument === instrument && (
                      <div className="suggestion" role="status">
                        <p>
                          Sem problema. <strong>{suggestion.substitute.name}</strong>{" "}
                          pode tocar {instrument} neste domingo.
                        </p>
                        <div className="actions">
                          <button
                            type="button"
                            className="primary"
                            disabled={busy}
                            onClick={() =>
                              void onApplySubstitute(
                                plan.date,
                                instrument,
                                suggestion.substitute.id,
                              )
                            }
                          >
                            Trocar por {suggestion.substitute.name}
                          </button>
                          <button
                            type="button"
                            onClick={() => void handleRespond(plan.date, instrument, "can")}
                          >
                            <Undo2 size={18} aria-hidden /> Desfazer (eu posso)
                          </button>
                        </div>
                      </div>
                    )}
                </article>
              );
            })
          )}
        </div>
      )}
    </section>
  );
}
