"use client";

import { useState } from "react";
import { Plus } from "lucide-react";
import type { Hymn } from "@/shared/types/types";
import { FormularioNovoHino } from "../formulario-novo-hino";
import { ItemHino } from "../item-hino";
import type { ListaRepertorioProps } from "../tipos";

export function ListaRepertorio({
  hinos,
  busy,
  onSalvar,
  onCriar,
  onRemover,
}: ListaRepertorioProps) {
  const [adicionando, setAdicionando] = useState(false);
  const [editandoId, setEditandoId] = useState<number | null>(null);
  const [removendoId, setRemovendoId] = useState<number | null>(null);

  const handleAdicionar = async (titulo: string): Promise<void> => {
    await onCriar(titulo);
    setAdicionando(false);
  };

  const handleSalvar = async (hinoAtualizado: Hymn): Promise<void> => {
    await onSalvar(hinoAtualizado);
    setEditandoId(null);
  };

  const handleConfirmarRemocao = async (id: number): Promise<void> => {
    await onRemover(id);
    setRemovendoId(null);
  };

  return (
    <div className="hinos-repertorio">
      <div className="hinos-toolbar">
        {!adicionando && (
          <button
            type="button"
            className="primary"
            disabled={busy}
            onClick={() => {
              setEditandoId(null);
              setRemovendoId(null);
              setAdicionando(true);
            }}
          >
            <Plus size={18} aria-hidden /> Adicionar hino
          </button>
        )}
      </div>

      {adicionando && (
        <FormularioNovoHino
          busy={busy}
          onAdicionar={handleAdicionar}
          onCancelar={() => setAdicionando(false)}
        />
      )}

      {hinos.length === 0 ? (
        <p className="empty">Nenhum hino cadastrado ainda.</p>
      ) : (
        <ul className="hinos-list">
          {hinos.map((hino) => (
            <ItemHino
              key={hino.id}
              hino={hino}
              busy={busy}
              editando={editandoId === hino.id}
              confirmandoRemocao={removendoId === hino.id}
              onIniciarEdicao={() => {
                setAdicionando(false);
                setRemovendoId(null);
                setEditandoId(hino.id);
              }}
              onCancelarEdicao={() => setEditandoId(null)}
              onSalvar={handleSalvar}
              onIniciarRemocao={() => {
                setAdicionando(false);
                setEditandoId(null);
                setRemovendoId(hino.id);
              }}
              onCancelarRemocao={() => setRemovendoId(null)}
              onConfirmarRemocao={() => handleConfirmarRemocao(hino.id)}
            />
          ))}
        </ul>
      )}
    </div>
  );
}
