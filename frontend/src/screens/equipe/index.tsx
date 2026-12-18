"use client";

import { INSTRUMENTS } from "@/shared/types/types";
import { formatDate } from "@/shared/lib/format";
import { useBuscas } from "@/shared/hooks/useBuscas";
import { fetchState } from "@/shared/lib/api";
import { APP_STATE_QUERY_KEY } from "@/shared/lib/queryKeys";
import { useEquipeActions } from "./hooks/useEquipeActions";
import { ControleIndisponibilidade } from "./controle-indisponibilidade";
import { FormularioNovoMusico } from "./formulario-novo-musico";

export function EquipeScreen() {
  const { loadState } = useBuscas({
    queryKey: APP_STATE_QUERY_KEY,
    queryFn: fetchState,
  });
  const { busy, criar, remover, definirIndisponiveis } = useEquipeActions();

  if (loadState.status !== "success") return null;
  const { musicos, indisponiveis } = loadState.data;

  return (
    <section className="card" aria-labelledby="equipe-titulo">
      <h2 id="equipe-titulo">Equipe</h2>
      {INSTRUMENTS.map((instrumento) => {
        const members = musicos.filter((musician) =>
          musician.instrumentos.includes(instrumento),
        );
        return (
          <div key={instrumento} className="team-group">
            <h3>{instrumento}</h3>
            {members.length === 0 ? (
              <p className="empty">Ninguém nesta função ainda.</p>
            ) : (
              <ul>
                {members.map((musician) => {
                  const datas = indisponiveis[String(musician.id)] ?? [];
                  return (
                    <li key={musician.id} className="team-member">
                      <span>
                        <strong>{musician.name}</strong>
                        <span className="muted">
                          {" "}
                          · {musician.instrumentos.join(", ")} · escalado{" "}
                          {musician.vezesEscalado}×
                        </span>
                      </span>
                      {datas.length > 0 && (
                        <span className="muted">
                          Indisponível: {datas.map(formatDate).join(", ")}
                        </span>
                      )}
                      <ControleIndisponibilidade
                        musicianId={musician.id}
                        musicianName={musician.name}
                        datas={datas}
                        busy={busy}
                        onDefinirIndisponiveis={definirIndisponiveis}
                        onRemover={remover}
                      />
                    </li>
                  );
                })}
              </ul>
            )}
          </div>
        );
      })}

      <FormularioNovoMusico busy={busy} onCriar={criar} />
    </section>
  );
}
