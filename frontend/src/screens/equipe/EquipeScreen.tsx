"use client";

import { useState } from "react";
import { INSTRUMENTS, type Instrument, type Musician } from "@/shared/types/types";
import { formatDate } from "@/shared/lib/format";

export interface EquipeScreenProps {
  musicos: Musician[];
  indisponiveis: Record<string, string[]>;
  busy: boolean;
  onCreate: (payload: Pick<Musician, "name" | "instrumentos">) => Promise<void>;
  onRemove: (id: number) => Promise<void>;
  onSetUnavailable: (musicoId: number, datas: string[]) => Promise<void>;
}

/** Equipe: músicos e cantores por função, com indisponibilidades. */
export function EquipeScreen({
  musicos,
  indisponiveis,
  busy,
  onCreate,
  onRemove,
  onSetUnavailable,
}: EquipeScreenProps) {
  const [name, setName] = useState("");
  const [instrumentos, setInstruments] = useState<Instrument[]>([]);
  const [unavailableDate, setUnavailableDate] = useState<Record<number, string>>({});

  const toggleInstrument = (instrumento: Instrument): void => {
    setInstruments((current) =>
      current.includes(instrumento)
        ? current.filter((item) => item !== instrumento)
        : [...current, instrumento],
    );
  };

  const add = async (): Promise<void> => {
    if (name.trim() === "" || instrumentos.length === 0) return;
    await onCreate({ name: name.trim(), instrumentos });
    setName("");
    setInstruments([]);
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
                            void onSetUnavailable(musician.id, [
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
                            onClick={() => void onSetUnavailable(musician.id, [])}
                          >
                            Limpar
                          </button>
                        )}
                        <button
                          type="button"
                          className="danger"
                          disabled={busy}
                          onClick={() => void onRemove(musician.id)}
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
