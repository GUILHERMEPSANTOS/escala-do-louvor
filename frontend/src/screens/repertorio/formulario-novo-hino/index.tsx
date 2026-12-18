"use client";

import { useState } from "react";
import type { FormularioNovoHinoProps } from "../tipos";

export function FormularioNovoHino({
  busy,
  onAdicionar,
  onCancelar,
}: FormularioNovoHinoProps) {
  const [titulo, setTitulo] = useState("");

  const handleSubmit = async (
    event: React.FormEvent<HTMLFormElement>,
  ): Promise<void> => {
    event.preventDefault();
    const trimmed = titulo.trim();
    if (trimmed === "" || busy) return;
    try {
      await onAdicionar(trimmed);
      setTitulo("");
    } catch {
      // Erro já exibido via onErrorMessage em useModificacoes
    }
  };

  return (
    <form
      className="hinos-add-form"
      onSubmit={(event) => {
        void handleSubmit(event);
      }}
    >
      <label className="hinos-add-field" htmlFor="novo-hino-nome">
        Nome do hino
        <input
          id="novo-hino-nome"
          type="text"
          value={titulo}
          placeholder="Ex.: Grande é o Senhor"
          disabled={busy}
          autoFocus
          onChange={(event) => setTitulo(event.target.value)}
        />
      </label>
      <div className="hinos-add-actions">
        <button type="button" disabled={busy} onClick={onCancelar}>
          Cancelar
        </button>
        <button
          type="submit"
          className="primary"
          disabled={busy || titulo.trim() === ""}
        >
          Adicionar
        </button>
      </div>
    </form>
  );
}
