"use client";

import { useState } from "react";
import type { Hymn } from "@/domain/types";

interface RepertorioProps {
  hymns: Hymn[];
  busy: boolean;
  onSave: (hymn: Hymn) => Promise<void>;
  onCreate: (payload: Omit<Hymn, "id" | "timesUsed" | "lastUsedDate">) => Promise<void>;
  onRemove: (id: number) => Promise<void>;
}

/** Repertório: tom da equipe e palavras-chave editáveis por hino. */
export function Repertorio({ hymns, busy, onSave, onCreate, onRemove }: RepertorioProps) {
  const [newTitle, setNewTitle] = useState("");
  const [drafts, setDrafts] = useState<Record<number, { musicalKey: string; keywords: string }>>({});

  const draftOf = (hymn: Hymn): { musicalKey: string; keywords: string } =>
    drafts[hymn.id] ?? {
      musicalKey: hymn.musicalKey,
      keywords: hymn.keywords.join(", "),
    };

  const save = async (hymn: Hymn): Promise<void> => {
    const draft = draftOf(hymn);
    await onSave({
      ...hymn,
      musicalKey: draft.musicalKey.trim(),
      keywords: draft.keywords
        .split(",")
        .map((word) => word.trim())
        .filter(Boolean),
    });
  };

  const add = async (): Promise<void> => {
    if (newTitle.trim() === "") return;
    await onCreate({
      title: newTitle.trim(),
      musicalKey: "",
      referenceKey: "",
      lyrics: "",
      keywords: [],
    });
    setNewTitle("");
  };

  return (
    <section className="card" aria-labelledby="repertorio-titulo">
      <h2 id="repertorio-titulo">Repertório</h2>
      {hymns.length === 0 ? (
        <p className="empty">Nenhum hino cadastrado ainda.</p>
      ) : (
        <ul className="repertoire-list">
          {hymns.map((hymn) => {
            const draft = draftOf(hymn);
            return (
              <li key={hymn.id} className="repertoire-item">
                <div>
                  <strong>{hymn.title}</strong>
                  <span className="muted">
                    {" "}
                    · referência {hymn.referenceKey !== "" ? hymn.referenceKey : "—"} ·
                    cantado {hymn.timesUsed}×
                  </span>
                </div>
                <label>
                  Tom da equipe
                  <input
                    type="text"
                    value={draft.musicalKey}
                    placeholder="a definir"
                    onChange={(event) =>
                      setDrafts((current) => ({
                        ...current,
                        [hymn.id]: { ...draft, musicalKey: event.target.value },
                      }))
                    }
                  />
                </label>
                <label>
                  Palavras-chave (separadas por vírgula)
                  <input
                    type="text"
                    value={draft.keywords}
                    onChange={(event) =>
                      setDrafts((current) => ({
                        ...current,
                        [hymn.id]: { ...draft, keywords: event.target.value },
                      }))
                    }
                  />
                </label>
                <div className="actions">
                  <button type="button" disabled={busy} onClick={() => void save(hymn)}>
                    Salvar
                  </button>
                  <button
                    type="button"
                    className="danger"
                    disabled={busy}
                    onClick={() => void onRemove(hymn.id)}
                  >
                    Remover
                  </button>
                </div>
              </li>
            );
          })}
        </ul>
      )}

      <form
        className="add-row"
        onSubmit={(event) => {
          event.preventDefault();
          void add();
        }}
      >
        <label>
          Novo hino
          <input
            type="text"
            value={newTitle}
            placeholder="Nome do hino"
            onChange={(event) => setNewTitle(event.target.value)}
          />
        </label>
        <button type="submit" className="primary" disabled={busy}>
          Adicionar hino
        </button>
      </form>
    </section>
  );
}
