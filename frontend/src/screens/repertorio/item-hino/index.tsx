"use client";

import { useState } from "react";
import { Pencil, Trash2 } from "lucide-react";
import { formatDate } from "@/shared/lib/format";
import type { ItemHinoProps, RascunhoHino } from "../tipos";

export function ItemHino({
  hino,
  busy,
  editando,
  confirmandoRemocao,
  onIniciarEdicao,
  onCancelarEdicao,
  onSalvar,
  onIniciarRemocao,
  onCancelarRemocao,
  onConfirmarRemocao,
}: ItemHinoProps) {
  const [rascunho, setRascunho] = useState<RascunhoHino>({
    tomMusical: hino.tomMusical,
    palavrasChave: hino.palavrasChave.join(", "),
  });

  const abrirEdicao = (): void => {
    setRascunho({
      tomMusical: hino.tomMusical,
      palavrasChave: hino.palavrasChave.join(", "),
    });
    onIniciarEdicao();
  };

  const salvarEdicao = async (
    event: React.FormEvent<HTMLFormElement>,
  ): Promise<void> => {
    event.preventDefault();
    if (busy) return;
    await onSalvar({
      ...hino,
      tomMusical: rascunho.tomMusical.trim(),
      palavrasChave: rascunho.palavrasChave
        .split(",")
        .map((word) => word.trim())
        .filter(Boolean),
    });
  };

  if (editando) {
    return (
      <li className="hinos-item hinos-item-editing">
        <strong className="hinos-item-title">{hino.titulo}</strong>
        <form
          className="hinos-edit-form"
          onSubmit={(event) => {
            void salvarEdicao(event);
          }}
        >
          <label htmlFor={`tom-equipe-${hino.id}`}>
            Tom da equipe
            <input
              id={`tom-equipe-${hino.id}`}
              type="text"
              value={rascunho.tomMusical}
              placeholder="a definir"
              disabled={busy}
              onChange={(event) =>
                setRascunho((atual) => ({
                  ...atual,
                  tomMusical: event.target.value,
                }))
              }
            />
          </label>

          <label htmlFor={`palavras-chave-${hino.id}`}>
            Palavras-chave (separadas por vírgula)
            <input
              id={`palavras-chave-${hino.id}`}
              type="text"
              value={rascunho.palavrasChave}
              placeholder="Ex.: poder, exaltação"
              disabled={busy}
              onChange={(event) =>
                setRascunho((atual) => ({
                  ...atual,
                  palavrasChave: event.target.value,
                }))
              }
            />
          </label>

          <div className="hinos-edit-actions">
            <button type="button" disabled={busy} onClick={onCancelarEdicao}>
              Cancelar
            </button>
            <button type="submit" className="primary" disabled={busy}>
              Salvar
            </button>
          </div>
        </form>
      </li>
    );
  }

  const tomReferencia =
    hino.tomReferencia.trim() !== "" ? hino.tomReferencia.trim() : "a definir";
  const temTomEquipe = hino.tomMusical.trim() !== "";

  return (
    <li className="hinos-item">
      <div className="hinos-item-top">
        <strong className="hinos-item-title">{hino.titulo}</strong>

        {confirmandoRemocao ? (
          <div className="hinos-confirm-row" role="alert">
            <span>Remover &ldquo;{hino.titulo}&rdquo;?</span>
            <div className="hinos-item-actions">
              <button type="button" disabled={busy} onClick={onCancelarRemocao}>
                Manter hino
              </button>
              <button
                type="button"
                className="danger"
                disabled={busy}
                onClick={() => void onConfirmarRemocao()}
              >
                Remover
              </button>
            </div>
          </div>
        ) : (
          <div className="hinos-item-actions">
            <button type="button" disabled={busy} onClick={abrirEdicao}>
              <Pencil size={16} aria-hidden /> Editar
            </button>
            <button
              type="button"
              className="danger"
              disabled={busy}
              onClick={onIniciarRemocao}
            >
              <Trash2 size={16} aria-hidden /> Remover
            </button>
          </div>
        )}
      </div>

      <div className="hinos-tones">
        <span className="muted">Referência: {tomReferencia}</span>
        <span className="muted" aria-hidden="true">
          ·
        </span>
        {temTomEquipe ? (
          <span className="hinos-tone-team">
            Equipe: {hino.tomMusical.trim()}
          </span>
        ) : (
          <span className="hinos-tone-pending">Equipe: a definir</span>
        )}
      </div>

      <div className="hinos-meta-row">
        {hino.palavrasChave.length > 0 && (
          <ul className="hinos-tags" aria-label="Palavras-chave">
            {hino.palavrasChave.map((palavra) => (
              <li key={palavra} className="hinos-tag">
                {palavra}
              </li>
            ))}
          </ul>
        )}

        <p className="hinos-usage muted">
          cantado {hino.vezesUsado}×
          {hino.ultimaDataUso !== null
            ? ` · último uso em ${formatDate(hino.ultimaDataUso)}`
            : ""}
        </p>
      </div>
    </li>
  );
}
