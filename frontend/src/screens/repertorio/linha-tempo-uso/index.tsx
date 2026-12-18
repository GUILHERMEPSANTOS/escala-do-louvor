"use client";

import { GrupoDomingo } from "../grupo-domingo";
import type { LinhaTempoUsoProps } from "../tipos";
import { agruparUsoPorDomingo, hojeIso } from "../utilidades";

export function LinhaTempoUso({ escalas, hinos }: LinhaTempoUsoProps) {
  if (escalas.length === 0) {
    return <p className="empty">Nenhuma escala montada ainda.</p>;
  }

  const { proximos, anteriores } = agruparUsoPorDomingo(
    escalas,
    hinos,
    hojeIso(),
  );

  return (
    <div className="hinos-timeline">
      {proximos.length > 0 && (
        <section
          className="hinos-timeline-section"
          aria-labelledby="hinos-proximos-titulo"
        >
          <h3 id="hinos-proximos-titulo" className="hinos-timeline-heading">
            Próximos domingos
          </h3>
          <div className="hinos-timeline-track">
            {proximos.map((grupo) => (
              <GrupoDomingo key={grupo.date} grupo={grupo} />
            ))}
          </div>
        </section>
      )}

      {anteriores.length > 0 && (
        <section
          className="hinos-timeline-section"
          aria-labelledby="hinos-anteriores-titulo"
        >
          <h3 id="hinos-anteriores-titulo" className="hinos-timeline-heading">
            Domingos anteriores
          </h3>
          <div className="hinos-timeline-track">
            {anteriores.map((grupo) => (
              <GrupoDomingo key={grupo.date} grupo={grupo} />
            ))}
          </div>
        </section>
      )}
    </div>
  );
}
