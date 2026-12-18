"use client";

import { useState } from "react";
import { INSTRUMENTS, type Instrument } from "@/shared/types/types";
import { formatDate } from "@/shared/lib/format";
import { useBuscas } from "@/shared/hooks/useBuscas";
import { fetchState } from "@/shared/lib/api";
import { APP_STATE_QUERY_KEY } from "@/shared/lib/queryKeys";
import { useEquipeActions } from "./hooks/useEquipeActions";

export function EquipeScreen() {
  const { loadState } = useBuscas({
    queryKey: APP_STATE_QUERY_KEY,
    queryFn: fetchState,
  });
  const { busy, criar, remover, definirIndisponiveis } = useEquipeActions();
  const [name, setName] = useState("");
  const [instrumentos, setInstrumentos] = useState<Instrument[]>([]);
  const [unavailableDate, setUnavailableDate] = useState<Record<number, string>>({});

  if (loadState.status !== "success") return null;
  const { musicos, indisponiveis } = loadState.data;

  const toggleInstrument = (instrumento: Instrument): void => {
    setInstrumentos((current) =>
      current.includes(instrumento)
        ? current.filter((item) => item !== instrumento)
        : [...current, instrumento],
    );
  };

  const add = async (): Promise<void> => {
    if (name.trim() === "" || instrumentos.length === 0) return;
    await criar({ name: name.trim(), instrumentos });
    setName("");
    setInstrumentos([]);
  };

  return (
    <section className="card" aria-labelledby="equipe-titulo">
      <h2 id="equipe-titulo">Equipe</h2>
      {INSTRUMENTS.map((instrumento) => {
        const members = musicos.filter((musician) =>
          musician.instrumentos.includes(instrumento),
        );
        return (
          <div key={instrumento} className="team-group">
            <h3>{instrumento}</h3>
            {members.length === 0 ? (
              <p className="empty">Ninguém nesta função ainda.</p>
            ) : (
              <ul>
                {members.map((musician) => {
                  const datas = indisponiveis[String(musician.id)] ?? [];
                  return (
                    <li key={musician.id} className="team-member">
                      <span>
                        <strong>{musician.name}</strong>
                        <span className="muted">
                          {" "}
                          · {musician.instrumentos.join(", ")} · escalado{" "}
                          {musician.vezesEscalado}×
                        </span>
                      </span>
                      {datas.length > 0 && (
                        <span className="muted">
                          Indisponível: {datas.map(formatDate).join(", ")}
                        </span>
                      )}
                      <span className="unavailable-controls">
                        <input
                          type="date"
                          aria-label={`Data indisponível de ${musician.name}`}
                          value={unavailableDate[musician.id] ?? ""}
                          onChange={(event) =>
                            setUnavailableDate((current) => ({
                              ...current,
                              [musician.id]: event.target.value,
                            }))
                          }
                        />
                        <button
                          type="button"
                          disabled={busy || (unavailableDate[musician.id] ?? "") === ""}
                          onClick={() =>
                            void definirIndisponiveis(musician.id, [
                              ...datas,
                              unavailableDate[musician.id] ?? "",
                            ])
                          }
                        >
                          Marcar indisponível
                        </button>
                        {datas.length > 0 && (
                          <button
                            type="button"
                            disabled={busy}
                            onClick={() => void definirIndisponiveis(musician.id, [])}
                          >
                            Limpar
                          </button>
                        )}
                        <button
                          type="button"
                          className="danger"
                          disabled={busy}
                          onClick={() => void remover(musician.id)}
                        >
                          Remover
                        </button>
                      </span>
                    </li>
                  );
                })}
              </ul>
            )}
          </div>
        );
      })}

      <form
        className="add-musician"
        onSubmit={(event) => {
          event.preventDefault();
          void add();
        }}
      >
        <label>
          Novo músico ou cantor
          <input
            type="text"
            value={name}
            placeholder="Nome"
            onChange={(event) => setName(event.target.value)}
          />
        </label>
        <fieldset>
          <legend>Funções</legend>
          <div className="checkbox-row">
            {INSTRUMENTS.map((instrumento) => (
              <label key={instrumento} className="checkbox">
                <input
                  type="checkbox"
                  checked={instrumentos.includes(instrumento)}
                  onChange={() => toggleInstrument(instrumento)}
                />
                {instrumento}
              </label>
            ))}
          </div>
        </fieldset>
        <button type="submit" className="primary" disabled={busy}>
          Adicionar à equipe
        </button>
      </form>
    </section>
  );
}
