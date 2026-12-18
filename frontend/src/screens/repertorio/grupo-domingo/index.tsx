"use client";

import { formatDate } from "@/shared/lib/format";
import type { GrupoDomingoProps } from "../tipos";
import { rotuloEstadoDomingo } from "../utilidades";

export function GrupoDomingo({ grupo }: GrupoDomingoProps) {
  const statusLabel =
    grupo.status === "confirmed" ? "Confirmada" : "Rascunho";
  const statusClass =
    grupo.status === "confirmed" ? "badge confirmed" : "badge draft";
  const estadoLabel = rotuloEstadoDomingo(grupo.estado);

  return (
    <article className="hinos-timeline-group">
      <div className="hinos-timeline-head">
        <span className="hinos-timeline-dot" aria-hidden="true" />
        <div className="hinos-timeline-head-text">
          <strong className="hinos-timeline-date">
            Domingo, {formatDate(grupo.date)}
          </strong>
          <div className="hinos-timeline-badges">
            <span className={statusClass}>{statusLabel}</span>
            <span
              className={
                grupo.estado === "hoje" || grupo.estado === "proximo"
                  ? "hinos-state-highlight"
                  : "muted"
              }
            >
              {estadoLabel}
            </span>
          </div>
        </div>
      </div>

      <ol className="hinos-timeline-hymns">
        {grupo.hinos.map((hino) => (
          <li key={`${grupo.date}-${hino.ordem}-${hino.hinoId}`} className="hinos-timeline-hymn">
            <span className="hinos-timeline-order" aria-hidden="true">
              {hino.ordem}
            </span>
            <span
              className={
                hino.removido
                  ? "hinos-timeline-title muted"
                  : "hinos-timeline-title"
              }
            >
              {hino.titulo}
            </span>
            <span className="hinos-timeline-tone">
              {hino.removido
                ? "—"
                : hino.tomEquipe !== null
                  ? `${hino.tomEquipe} (equipe)`
                  : "a definir"}
            </span>
          </li>
        ))}
      </ol>

      <div className="hinos-timeline-end">
        <span className="hinos-timeline-dot hinos-timeline-dot-end" aria-hidden="true" />
        <span className="muted">fim do domingo</span>
      </div>
    </article>
  );
}
