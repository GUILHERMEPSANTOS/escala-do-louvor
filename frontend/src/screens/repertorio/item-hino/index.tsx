"use client";

import { useEffect, useRef } from "react";
import { Pencil, Trash2 } from "lucide-react";
import { useRepertorioLista } from "../hooks/useRepertorioLista";
import type { ItemHinoProps } from "../tipos";
import { formatarUsoHino, MAX_CHIPS_VISIVEIS } from "../utilidades";
import { ItemHinoEdicao } from "./ItemHinoEdicao";
import { ItemHinoRemocao } from "./ItemHinoRemocao";

export function ItemHino({ hino }: ItemHinoProps) {
  const {
    busy,
    editandoId,
    removendoId,
    iniciarEdicao,
    cancelarEdicao: cancelarEdicaoLista,
    marcarEdicaoSuja,
    iniciarRemocao,
    cancelarRemocao: cancelarRemocaoLista,
  } = useRepertorioLista();

  const editando = editandoId === hino.id;
  const confirmandoRemocao = removendoId === hino.id;

  const editarBtnRef = useRef<HTMLButtonElement | null>(null);
  const removerBtnRef = useRef<HTMLButtonElement | null>(null);
  const focoRetornoRef = useRef<"editar" | "remover" | null>(null);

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
    marcarEdicaoSuja(null);
    iniciarEdicao(hino.id);
  };

  const cancelarEdicao = (): void => {
    focoRetornoRef.current = "editar";
    cancelarEdicaoLista();
  };

  const cancelarRemocao = (): void => {
    focoRetornoRef.current = "remover";
    cancelarRemocaoLista();
  };

  if (editando) {
    return (
      <ItemHinoEdicao
        hino={hino}
        onCancelar={cancelarEdicao}
        onSalvo={() => {
          focoRetornoRef.current = "editar";
        }}
      />
    );
  }

  if (confirmandoRemocao) {
    return <ItemHinoRemocao hino={hino} onCancelar={cancelarRemocao} />;
  }

  const tomReferencia =
    hino.tomReferencia.trim() !== "" ? hino.tomReferencia.trim() : "a definir";
  const temTomEquipe = hino.tomMusical.trim() !== "";
  const chipsVisiveis = hino.palavrasChave.slice(0, MAX_CHIPS_VISIVEIS);
  const chipsOcultos = Math.max(
    0,
    hino.palavrasChave.length - MAX_CHIPS_VISIVEIS,
  );

  return (
    <tr className="hinos-row">
      <td className="hinos-col-nome">
        <strong className="hinos-item-title">{hino.titulo}</strong>
      </td>

      <td className="hinos-col-ref muted">
        <span className="hinos-mobile-label">Referência: </span>
        {tomReferencia}
      </td>

      <td className="hinos-col-equipe">
        {temTomEquipe ? (
          <span className="key-badge hinos-tone-team">
            <span className="hinos-mobile-label">Equipe: </span>
            {hino.tomMusical.trim()}
          </span>
        ) : (
          <span className="key-badge hinos-tone-pending">
            <span className="hinos-mobile-label">Equipe: </span>a definir
          </span>
        )}
      </td>

      <td className="hinos-col-tags">
        {chipsVisiveis.length > 0 ? (
          <ul className="hinos-tags" aria-label="Palavras-chave">
            {chipsVisiveis.map((palavra) => (
              <li key={palavra} className="hinos-tag">
                {palavra}
              </li>
            ))}
            {chipsOcultos > 0 && (
              <li className="hinos-tag hinos-tag-more">+{chipsOcultos}</li>
            )}
          </ul>
        ) : (
          <span className="muted hinos-empty-dash" aria-hidden="true">
            —
          </span>
        )}
      </td>

      <td className="hinos-col-uso muted">
        <span className="hinos-usage">
          {formatarUsoHino(hino.vezesUsado, hino.ultimaDataUso)}
        </span>
      </td>

      <td className="hinos-col-acoes">
        <div className="hinos-item-actions">
          <button
            ref={editarBtnRef}
            type="button"
            className="hinos-icon-btn"
            aria-label="Editar"
            title={`Editar "${hino.titulo}"`}
            disabled={busy}
            onClick={abrirEdicao}
          >
            <Pencil size={18} aria-hidden />
          </button>
          <button
            ref={removerBtnRef}
            type="button"
            className="danger hinos-icon-btn"
            aria-label="Remover"
            title={`Remover "${hino.titulo}"`}
            disabled={busy}
            onClick={() => iniciarRemocao(hino.id)}
          >
            <Trash2 size={18} aria-hidden />
          </button>
        </div>
      </td>
    </tr>
  );
}
