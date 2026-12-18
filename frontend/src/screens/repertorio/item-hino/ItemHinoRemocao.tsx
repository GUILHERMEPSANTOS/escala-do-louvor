"use client";

import { useRepertorioLista } from "../hooks/useRepertorioLista";
import type { ItemHinoRemocaoProps } from "./tipos";

export function ItemHinoRemocao({ hino, onCancelar }: ItemHinoRemocaoProps) {
  const { busy, confirmarRemocao } = useRepertorioLista();

  const handleConfirmar = async (): Promise<void> => {
    if (busy) return;
    try {
      await confirmarRemocao(hino.id);
    } catch {
      // Erro já exibido via onErrorMessage em useModificacoes
    }
  };

  return (
    <tr className="hinos-row hinos-row-confirm">
      <td colSpan={6} className="hinos-confirm-cell">
        <div className="hinos-confirm-row" role="alert">
          <span>Remover &ldquo;{hino.titulo}&rdquo;?</span>
          <div className="hinos-item-actions">
            <button type="button" disabled={busy} onClick={onCancelar}>
              Manter hino
            </button>
            <button
              type="button"
              className="danger"
              disabled={busy}
              onClick={() => void handleConfirmar()}
            >
              Remover
            </button>
          </div>
        </div>
      </td>
    </tr>
  );
}
