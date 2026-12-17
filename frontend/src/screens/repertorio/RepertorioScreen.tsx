"use client";

import { useState } from "react";
import type { Hymn } from "@/shared/types/types";

export interface RepertorioScreenProps {
  hinos: Hymn[];
  busy: boolean;
  onSave: (hymn: Hymn) => Promise<void>;
  onCreate: (payload: Omit<Hymn, "id" | "vezesUsado" | "ultimaDataUso">) => Promise<void>;
  onRemove: (id: number) => Promise<void>;
}

/** Repertório: tom da equipe e palavras-chave editáveis por hino. */
export function RepertorioScreen({
  hinos,
  busy,
  onSave,
  onCreate,
  onRemove,
}: RepertorioScreenProps) {
  const [newTitle, setNewTitle] = useState("");
  const [drafts, setDrafts] = useState<Record<number, { tomMusical: string; palavrasChave: string }>>({});

  const draftOf = (hymn: Hymn): { tomMusical: string; palavrasChave: string } =>
    drafts[hymn.id] ?? {
      tomMusical: hymn.tomMusical,
      palavrasChave: hymn.palavrasChave.join(", "),
    };

  const save = async (hymn: Hymn): Promise<void> => {
    const draft = draftOf(hymn);
    await onSave({
      ...hymn,
      tomMusical: draft.tomMusical.trim(),
      palavrasChave: draft.palavrasChave
        .split(",")
        .map((word) => word.trim())
        .filter(Boolean),
    });
  };

  const add = async (): Promise<void> => {
    if (newTitle.trim() === "") return;
    await onCreate({
      titulo: newTitle.trim(),
      tomMusical: "",
      tomReferencia: "",
      letra: "",
      palavrasChave: [],
    });
    setNewTitle("");
  };

  return (
    <section className="card" aria-labelledby="repertorio-titulo">
      <h2 id="repertorio-titulo">Repertório</h2>
      {hinos.length === 0 ? (
        <p className="empty">Nenhum hino cadastrado ainda.</p>
      ) : (
        <ul className="repertoire-list">
          {hinos.map((hymn) => {
            const draft = draftOf(hymn);
            return (
              <li key={hymn.id} className="repertoire-item">
                <div>
                  <strong>{hymn.titulo}</strong>
                  <span className="muted">
                    {" "}
                    · referência {hymn.tomReferencia !== "" ? hymn.tomReferencia : "—"} ·
                    cantado {hymn.vezesUsado}×
                  </span>
                </div>
                <label>
                  Tom da equipe
                  <input
                    type="text"
                    value={draft.tomMusical}
                    placeholder="a definir"
                    onChange={(event) =>
                      setDrafts((current) => ({
                        ...current,
                        [hymn.id]: { ...draft, tomMusical: event.target.value },
                      }))
                    }
                  />
                </label>
                <label>
                  Palavras-chave (separadas por vírgula)
                  <input
                    type="text"
                    value={draft.palavrasChave}
                    onChange={(event) =>
                      setDrafts((current) => ({
                        ...current,
                        [hymn.id]: { ...draft, palavrasChave: event.target.value },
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
