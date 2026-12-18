"use client";

import { ChevronLeft, ChevronRight } from "lucide-react";
import type { PaginacaoRepertorioProps } from "../tipos";

export function PaginacaoRepertorio({
  paginaAtual,
  totalPaginas,
  resumoContagem,
  onAnterior,
  onProxima,
}: PaginacaoRepertorioProps) {
  return (
    <nav className="hinos-pagination" aria-label="Paginação do repertório">
      <span className="hinos-pagination-summary muted">{resumoContagem}</span>
      <div className="hinos-pagination-controls">
        <button
          type="button"
          className="hinos-page-btn"
          disabled={paginaAtual <= 1}
          onClick={onAnterior}
        >
          <ChevronLeft size={16} aria-hidden /> Anterior
        </button>
        <span className="hinos-pagination-pages muted">
          Página {paginaAtual} de {totalPaginas}
        </span>
        <button
          type="button"
          className="hinos-page-btn"
          disabled={paginaAtual >= totalPaginas}
          onClick={onProxima}
        >
          Próxima <ChevronRight size={16} aria-hidden />
        </button>
      </div>
    </nav>
  );
}
