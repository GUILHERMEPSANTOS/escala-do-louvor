"use client";

import { useState } from "react";
import { INSTRUMENTS, type Instrument, type Musician } from "@/domain/types";
import { formatDate } from "@/lib/format";

interface EquipeProps {
  musicians: Musician[];
  unavailable: Record<string, string[]>;
  busy: boolean;
  onCreate: (payload: Pick<Musician, "name" | "instruments">) => Promise<void>;
  onRemove: (id: number) => Promise<void>;
  onSetUnavailable: (musicianId: number, dates: string[]) => Promise<void>;
}

/** Equipe: músicos e cantores por função, com indisponibilidades. */
export function Equipe({
  musicians,
  unavailable,
  busy,
  onCreate,
  onRemove,
  onSetUnavailable,
}: EquipeProps) {
  const [name, setName] = useState("");
  const [instruments, setInstruments] = useState<Instrument[]>([]);
  const [unavailableDate, setUnavailableDate] = useState<Record<number, string>>({});

  const toggleInstrument = (instrument: Instrument): void => {
    setInstruments((current) =>
      current.includes(instrument)
        ? current.filter((item) => item !== instrument)
        : [...current, instrument],
    );
  };

  const add = async (): Promise<void> => {
    if (name.trim() === "" || instruments.length === 0) return;
    await onCreate({ name: name.trim(), instruments });
    setName("");
    setInstruments([]);
  };

  return (
    <section className="card" aria-labelledby="equipe-titulo">
      <h2 id="equipe-titulo">Equipe</h2>
      {INSTRUMENTS.map((instrument) => {
        const members = musicians.filter((musician) =>
          musician.instruments.includes(instrument),
        );
        return (
          <div key={instrument} className="team-group">
            <h3>{instrument}</h3>
            {members.length === 0 ? (
              <p className="empty">Ninguém nesta função ainda.</p>
            ) : (
              <ul>
                {members.map((musician) => {
                  const dates = unavailable[String(musician.id)] ?? [];
                  return (
                    <li key={musician.id} className="team-member">
                      <span>
                        <strong>{musician.name}</strong>
                        <span className="muted">
                          {" "}
                          · {musician.instruments.join(", ")} · escalado{" "}
                          {musician.timesScheduled}×
                        </span>
                      </span>
                      {dates.length > 0 && (
                        <span className="muted">
                          Indisponível: {dates.map(formatDate).join(", ")}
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
                              ...dates,
                              unavailableDate[musician.id] ?? "",
                            ])
                          }
                        >
                          Marcar indisponível
                        </button>
                        {dates.length > 0 && (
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
            {INSTRUMENTS.map((instrument) => (
              <label key={instrument} className="checkbox">
                <input
                  type="checkbox"
                  checked={instruments.includes(instrument)}
                  onChange={() => toggleInstrument(instrument)}
                />
                {instrument}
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
