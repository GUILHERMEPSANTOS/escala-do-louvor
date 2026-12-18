"use client";

import { Search, X } from "lucide-react";
import type { BarraBuscaRepertorioProps } from "../tipos";

export function BarraBuscaRepertorio({
  busca,
  onBuscaChange,
  onLimpar,
  resumoContagem,
}: BarraBuscaRepertorioProps) {
  const temTexto = busca.trim() !== "";

  return (
    <div className="hinos-search-bar">
      <div className="hinos-search-field">
        <label htmlFor="hinos-busca">Buscar hino</label>
        <div className="hinos-search-input-row">
          <div className="hinos-search-input-wrap">
            <Search size={18} className="hinos-search-icon" aria-hidden />
            <input
              id="hinos-busca"
              type="search"
              value={busca}
              placeholder="Nome, palavra-chave ou tom (ex.: louvor, G)"
              onChange={(event) => onBuscaChange(event.target.value)}
            />
          </div>
          {temTexto && (
            <button
              type="button"
              className="hinos-clear-btn"
              onClick={onLimpar}
            >
              <X size={16} aria-hidden /> Limpar busca
            </button>
          )}
        </div>
      </div>
      <p className="hinos-count muted" aria-live="polite">
        {resumoContagem}
      </p>
    </div>
  );
}
