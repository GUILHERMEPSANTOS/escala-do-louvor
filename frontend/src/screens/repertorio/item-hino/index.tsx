"use client";

import { useEffect, useRef, useState } from "react";
import { Pencil, Trash2 } from "lucide-react";
import type { ItemHinoProps, RascunhoHino } from "../tipos";
import { formatarUsoHino, rascunhoAlterado } from "../utilidades";

export function ItemHino({
  hino,
  busy,
  editando,
  confirmandoRemocao,
  onIniciarEdicao,
  onCancelarEdicao,
  onAlteracaoSuja,
  onSalvar,
  onIniciarRemocao,
  onCancelarRemocao,
  onConfirmarRemocao,
}: ItemHinoProps) {
  const [rascunho, setRascunho] = useState<RascunhoHino>({
    tomMusical: hino.tomMusical,
    palavrasChave: hino.palavrasChave.join(", "),
  });

  const tomInputRef = useRef<HTMLInputElement | null>(null);
  const editarBtnRef = useRef<HTMLButtonElement | null>(null);
  const removerBtnRef = useRef<HTMLButtonElement | null>(null);
  const focoRetornoRef = useRef<"editar" | "remover" | null>(null);

  useEffect(() => {
    if (editando) {
      tomInputRef.current?.focus();
    }
  }, [editando]);

  useEffect(() => {
    if (editando || confirmandoRemocao) return;
    if (focoRetornoRef.current === "editar") {
      focoRetornoRef.current = null;
      editarBtnRef.current?.focus();
    } else if (focoRetornoRef.current === "remover") {
      focoRetornoRef.current = null;
      removerBtnRef.current?.focus();
    }
  }, [editando, confirmandoRemocao]);

  const abrirEdicao = (): void => {
    const inicial: RascunhoHino = {
      tomMusical: hino.tomMusical,
      palavrasChave: hino.palavrasChave.join(", "),
    };
    setRascunho(inicial);
    onAlteracaoSuja(false);
    onIniciarEdicao();
  };

  const atualizarRascunho = (proximo: RascunhoHino): void => {
    setRascunho(proximo);
    onAlteracaoSuja(rascunhoAlterado(hino, proximo));
  };

  const cancelarEdicao = (): void => {
    focoRetornoRef.current = "editar";
    onAlteracaoSuja(false);
    onCancelarEdicao();
  };

  const cancelarRemocao = (): void => {
    focoRetornoRef.current = "remover";
    onCancelarRemocao();
  };

  const salvarEdicao = async (
    event: React.FormEvent<HTMLFormElement>,
  ): Promise<void> => {
    event.preventDefault();
    if (busy) return;
    try {
      await onSalvar({
        ...hino,
        tomMusical: rascunho.tomMusical.trim(),
        palavrasChave: rascunho.palavrasChave
          .split(",")
          .map((word) => word.trim())
          .filter(Boolean),
      });
      onAlteracaoSuja(false);
    } catch {
      // Erro já exibido via onErrorMessage em useModificacoes
    }
  };

  const confirmarRemocao = async (): Promise<void> => {
    if (busy) return;
    try {
      await onConfirmarRemocao();
    } catch {
      // Erro já exibido via onErrorMessage em useModificacoes
    }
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
              ref={tomInputRef}
              id={`tom-equipe-${hino.id}`}
              type="text"
              value={rascunho.tomMusical}
              placeholder="a definir"
              disabled={busy}
              onChange={(event) =>
                atualizarRascunho({
                  ...rascunho,
                  tomMusical: event.target.value,
                })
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
                atualizarRascunho({
                  ...rascunho,
                  palavrasChave: event.target.value,
                })
              }
            />
          </label>

          <div className="hinos-edit-actions">
            <button type="button" disabled={busy} onClick={cancelarEdicao}>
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
    <li className="hinos-item hinos-item-grid">
      <div className="hinos-item-content">
        <strong className="hinos-item-title">{hino.titulo}</strong>

        <div className="hinos-tones">
          <span className="muted">Referência: {tomReferencia}</span>
          <span className="muted" aria-hidden="true">
            ·
          </span>
          {temTomEquipe ? (
            <span className="key-badge hinos-tone-team">
              Equipe: {hino.tomMusical.trim()}
            </span>
          ) : (
            <span className="key-badge hinos-tone-pending">
              Equipe: a definir
            </span>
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
            {formatarUsoHino(hino.vezesUsado, hino.ultimaDataUso)}
          </p>
        </div>
      </div>

      {confirmandoRemocao ? (
        <div className="hinos-confirm-row" role="alert">
          <span>Remover &ldquo;{hino.titulo}&rdquo;?</span>
          <div className="hinos-item-actions">
            <button type="button" disabled={busy} onClick={cancelarRemocao}>
              Manter hino
            </button>
            <button
              type="button"
              className="danger"
              disabled={busy}
              onClick={() => void confirmarRemocao()}
            >
              Remover
            </button>
          </div>
        </div>
      ) : (
        <div className="hinos-item-actions">
          <button
            ref={editarBtnRef}
            type="button"
            disabled={busy}
            onClick={abrirEdicao}
          >
            <Pencil size={16} aria-hidden /> Editar
          </button>
          <button
            ref={removerBtnRef}
            type="button"
            className="danger"
            disabled={busy}
            onClick={onIniciarRemocao}
          >
            <Trash2 size={16} aria-hidden /> Remover
          </button>
        </div>
      )}
    </li>
  );
}
