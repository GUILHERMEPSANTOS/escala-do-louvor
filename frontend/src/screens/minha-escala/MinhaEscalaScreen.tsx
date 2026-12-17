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
} from "@/shared/types/types";
import { formatDate, hymnKeyLabel, hymnTitle } from "@/shared/lib/format";

export interface MinhaEscalaScreenProps {
  escalas: SundayPlan[];
  hinos: Hymn[];
  musicos: Musician[];
  respostas: VolunteerResponse[];
  busy: boolean;
  onRespond: (
    date: string,
    musicoId: number,
    instrumento: Instrument,
    status: ResponseStatus,
  ) => Promise<Musician | null>;
  onApplySubstitute: (
    date: string,
    instrumento: Instrument,
    musicoId: number,
  ) => Promise<void>;
}

interface SuggestionState {
  date: string;
  instrumento: Instrument;
  substitute: Musician;
}

/** Modo voluntário: a pessoa toca no próprio nome e vê só os domingos dela. */
export function MinhaEscalaScreen({
  escalas,
  hinos,
  musicos,
  respostas,
  busy,
  onRespond,
  onApplySubstitute,
}: MinhaEscalaScreenProps) {
  const [musicoId, setMusicianId] = useState<number | null>(null);
  const [sugestao, setSuggestion] = useState<SuggestionState | null>(null);

  const myPlans = useMemo(() => {
    if (musicoId === null) return [];
    return escalas
      .filter((plan) => Object.values(plan.alocacoes).includes(musicoId))
      .sort((a, b) => a.date.localeCompare(b.date));
  }, [escalas, musicoId]);

  const responseOf = (
    date: string,
    instrumento: Instrument,
  ): ResponseStatus | null =>
    respostas.find(
      (item) =>
        item.date === date &&
        item.musicoId === musicoId &&
        item.instrumento === instrumento,
    )?.status ?? null;

  const handleRespond = async (
    date: string,
    instrumento: Instrument,
    status: ResponseStatus,
  ): Promise<void> => {
    if (musicoId === null) return;
    const substitute = await onRespond(date, musicoId, instrumento, status);
    setSuggestion(
      substitute !== null ? { date, instrumento, substitute } : null,
    );
  };

  return (
    <section className="card" aria-labelledby="minha-escala">
      <h2 id="minha-escala">Só a minha escala</h2>
      <p className="muted">Toque no seu nome para ver os seus domingos.</p>

      <div className="name-grid" role="group" aria-label="Escolha o seu nome">
        {musicos.map((musician) => (
          <button
            key={musician.id}
            type="button"
            className={musicoId === musician.id ? "name-button active" : "name-button"}
            aria-pressed={musicoId === musician.id}
            onClick={() => {
              setMusicianId(musician.id);
              setSuggestion(null);
            }}
          >
            {musician.name}
          </button>
        ))}
      </div>

      {musicoId !== null && (
        <div style={{ marginTop: "1rem" }}>
          {myPlans.length === 0 ? (
            <p className="empty">Você não está escalado em nenhum domingo por enquanto.</p>
          ) : (
            myPlans.map((plan) => {
              const instrumento = INSTRUMENTS.find(
                (item) => plan.alocacoes[item] === musicoId,
              );
              if (instrumento === undefined) return null;
              const response = responseOf(plan.date, instrumento);
              return (
                <article className="my-sunday" key={plan.date}>
                  <div className="my-sunday-head">
                    <strong>Domingo {formatDate(plan.date)}</strong>
                    <span className={plan.status === "confirmed" ? "badge confirmed" : "badge draft"}>
                      {plan.status === "confirmed" ? "Confirmado" : "Rascunho"}
                    </span>
                  </div>
                  <p>
                    Você toca/canta: <strong>{instrumento}</strong>
                  </p>
                  <p className="muted">
                    Hinos:{" "}
                    {plan.hinosIds
                      .map(
                        (id) =>
                          `${hymnTitle(hinos, id)} (${hymnKeyLabel(hinos.find((h) => h.id === id))})`,
                      )
                      .join(" · ")}
                  </p>

                  <div className="response-actions">
                    <button
                      type="button"
                      className={response === "can" ? "can-active" : ""}
                      disabled={busy}
                      onClick={() => void handleRespond(plan.date, instrumento, "can")}
                    >
                      <Check size={18} aria-hidden /> Posso
                    </button>
                    <button
                      type="button"
                      className={response === "cannot" ? "cannot-active" : ""}
                      disabled={busy}
                      onClick={() => void handleRespond(plan.date, instrumento, "cannot")}
                    >
                      <X size={18} aria-hidden /> Não posso neste domingo
                    </button>
                  </div>

                  {sugestao !== null &&
                    sugestao.date === plan.date &&
                    sugestao.instrumento === instrumento && (
                      <div className="suggestion" role="status">
                        <p>
                          Sem problema. <strong>{sugestao.substitute.name}</strong>{" "}
                          pode tocar {instrumento} neste domingo.
                        </p>
                        <div className="actions">
                          <button
                            type="button"
                            className="primary"
                            disabled={busy}
                            onClick={() =>
                              void onApplySubstitute(
                                plan.date,
                                instrumento,
                                sugestao.substitute.id,
                              )
                            }
                          >
                            Trocar por {sugestao.substitute.name}
                          </button>
                          <button
                            type="button"
                            onClick={() => void handleRespond(plan.date, instrumento, "can")}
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
