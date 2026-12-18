"use client";

import { useState } from "react";
import type { Hymn } from "@/shared/types/types";
import { useBuscas } from "@/shared/hooks/useBuscas";
import { fetchState } from "@/shared/lib/api";
import { APP_STATE_QUERY_KEY } from "@/shared/lib/queryKeys";
import { useRepertorioActions } from "./hooks/useRepertorioActions";

export function RepertorioScreen() {
  const { loadState } = useBuscas({
    queryKey: APP_STATE_QUERY_KEY,
    queryFn: fetchState,
  });
  const { busy, salvar, criar, remover } = useRepertorioActions();
  const [newTitle, setNewTitle] = useState("");
  const [drafts, setDrafts] = useState<
    Record<number, { tomMusical: string; palavrasChave: string }>
  >({});

  if (loadState.status !== "success") return null;
  const { hinos } = loadState.data;

  const draftOf = (hymn: Hymn): { tomMusical: string; palavrasChave: string } =>
    drafts[hymn.id] ?? {
      tomMusical: hymn.tomMusical,
      palavrasChave: hymn.palavrasChave.join(", "),
    };

  const save = async (hymn: Hymn): Promise<void> => {
    const draft = draftOf(hymn);
    await salvar({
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
    await criar({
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
                    onClick={() => void remover(hymn.id)}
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
