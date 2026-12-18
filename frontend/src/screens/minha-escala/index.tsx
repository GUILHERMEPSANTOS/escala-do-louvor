"use client";

import { useMemo, useState } from "react";
import { Check, Undo2, X } from "lucide-react";
import {
  INSTRUMENTS,
  type Instrument,
  type ResponseStatus,
} from "@/shared/types/types";
import { formatDate, hymnKeyLabel, hymnTitle } from "@/shared/lib/format";
import { useBuscas } from "@/shared/hooks/useBuscas";
import { fetchState } from "@/shared/lib/api";
import { APP_STATE_QUERY_KEY } from "@/shared/lib/queryKeys";
import { useMinhaEscalaActions } from "./hooks/useMinhaEscalaActions";
import type { SuggestionState } from "./tipos";

export function MinhaEscalaScreen() {
  const { loadState } = useBuscas({
    queryKey: APP_STATE_QUERY_KEY,
    queryFn: fetchState,
  });
  const { busy, responder, substituir } = useMinhaEscalaActions();
  const [musicoId, setMusicoId] = useState<number | null>(null);
  const [sugestao, setSugestao] = useState<SuggestionState | null>(null);

  const escalas = loadState.status === "success" ? loadState.data.escalas : [];
  const hinos = loadState.status === "success" ? loadState.data.hinos : [];
  const musicos = loadState.status === "success" ? loadState.data.musicos : [];
  const respostas = loadState.status === "success" ? loadState.data.respostas : [];

  const myPlans = useMemo(() => {
    if (musicoId === null) return [];
    return escalas
      .filter((plan) => Object.values(plan.alocacoes).includes(musicoId))
      .sort((a, b) => a.date.localeCompare(b.date));
  }, [escalas, musicoId]);

  if (loadState.status !== "success") return null;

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

  const respond = async (
    date: string,
    instrumento: Instrument,
    status: ResponseStatus,
  ): Promise<void> => {
    if (musicoId === null) return;
    const substitute = await responder({ date, musicoId, instrumento, status });
    setSugestao(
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
              setMusicoId(musician.id);
              setSugestao(null);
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
                      onClick={() => void respond(plan.date, instrumento, "can")}
                    >
                      <Check size={18} aria-hidden /> Posso
                    </button>
                    <button
                      type="button"
                      className={response === "cannot" ? "cannot-active" : ""}
                      disabled={busy}
                      onClick={() => void respond(plan.date, instrumento, "cannot")}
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
                              void substituir({
                                date: plan.date,
                                instrumento,
                                musicoId: sugestao.substitute.id,
                              })
                            }
                          >
                            Trocar por {sugestao.substitute.name}
                          </button>
                          <button
                            type="button"
                            onClick={() => void respond(plan.date, instrumento, "can")}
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
