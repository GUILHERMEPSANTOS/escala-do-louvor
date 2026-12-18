"use client";

import { useMemo, useState } from "react";
import {
  INSTRUMENTS,
  type Instrument,
  type ResponseStatus,
} from "@/shared/types/types";
import { useBuscas } from "@/shared/hooks/useBuscas";
import { fetchState } from "@/shared/lib/api";
import { APP_STATE_QUERY_KEY } from "@/shared/lib/queryKeys";
import { useMinhaEscalaActions } from "./hooks/useMinhaEscalaActions";
import type { SuggestionState } from "./tipos";
import { CartaoMeuDomingo } from "./cartao-meu-domingo";

export function MinhaEscalaScreen() {
  const { loadState } = useBuscas({
    queryKey: APP_STATE_QUERY_KEY,
    queryFn: fetchState,
  });
  const { busy, responder, substituir } = useMinhaEscalaActions();
  const [musicoId, setMusicoId] = useState<number | null>(null);
  const [sugestao, setSugestao] = useState<SuggestionState | null>(null);

  const myPlans = useMemo(() => {
    if (loadState.status !== "success" || musicoId === null) return [];
    return loadState.data.escalas
      .filter((plan) => Object.values(plan.alocacoes).includes(musicoId))
      .sort((a, b) => a.date.localeCompare(b.date));
  }, [loadState, musicoId]);

  if (loadState.status !== "success") return null;
  const { hinos, musicos, respostas } = loadState.data;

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
            className={
              musicoId === musician.id ? "name-button active" : "name-button"
            }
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
            <p className="empty">
              Você não está escalado em nenhum domingo por enquanto.
            </p>
          ) : (
            myPlans.map((plan) => {
              const instrumento = INSTRUMENTS.find(
                (item) => plan.alocacoes[item] === musicoId,
              );
              if (instrumento === undefined) return null;
              return (
                <CartaoMeuDomingo
                  key={plan.date}
                  plan={plan}
                  instrumento={instrumento}
                  hinos={hinos}
                  response={responseOf(plan.date, instrumento)}
                  sugestao={sugestao}
                  busy={busy}
                  onResponder={respond}
                  onSubstituir={substituir}
                />
              );
            })
          )}
        </div>
      )}
    </section>
  );
}
