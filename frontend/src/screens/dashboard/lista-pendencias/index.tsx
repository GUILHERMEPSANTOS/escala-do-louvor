"use client";

import { useQuery } from "@tanstack/react-query";
import { Wrench } from "lucide-react";
import { buscarProblemas } from "../api/buscas";
import { useAppState } from "@/shared/hooks/useAppState";
import { useDashboardActions } from "../hooks/useDashboardActions";

export function ListaPendencias() {
  const { loadState } = useAppState();
  const { busy, corrigirProblema } = useDashboardActions();
  const escalas = loadState.status === "success" ? loadState.data.escalas : null;

  const { data } = useQuery({
    queryKey: ["dashboard", "problemas", escalas],
    queryFn: buscarProblemas,
    enabled: escalas !== null,
  });

  const problemas = data?.problemas ?? [];
  if (problemas.length === 0) return null;

  return (
    <section className="card" aria-labelledby="pendencias">
      <h2 id="pendencias">Pendências ({problemas.length})</h2>
      <ul className="problem-list">
        {problemas.map((problem, index) => (
          <li
            className="problem-item"
            key={`${problem.kind}-${problem.date ?? "geral"}-${index}`}
          >
            <div className="problem-text">
              <p className="problem-title">{problem.titulo}</p>
              <p className="problem-detail">{problem.detail}</p>
            </div>
            {problem.correcao !== null && (
              <button
                type="button"
                disabled={busy}
                onClick={() => void corrigirProblema(problem)}
              >
                <Wrench size={18} aria-hidden /> {problem.correcao.rotulo}
              </button>
            )}
          </li>
        ))}
      </ul>
    </section>
  );
}
