"use client";

import { useState } from "react";
import { FileSpreadsheet } from "lucide-react";
import { formatDate, hymnTitle } from "@/shared/lib/format";
import { useBuscas } from "@/shared/hooks/useBuscas";
import { fetchState } from "@/shared/lib/api";
import { APP_STATE_QUERY_KEY } from "@/shared/lib/queryKeys";
import { useUi } from "@/shared/context/UiContext";
import { useDataSelecionada } from "./hooks/useDataSelecionada";
import { useEscalasActions } from "./hooks/useEscalasActions";
import { Calendario } from "./calendario";
import { MontagemGuiada } from "./montagem-guiada";
import { DetalheDomingo } from "./detalhe-domingo";
import type { ViewMode } from "./tipos";

export function EscalasScreen() {
  const { loadState } = useBuscas({
    queryKey: APP_STATE_QUERY_KEY,
    queryFn: fetchState,
  });
  const { showGuided, setShowGuided } = useUi();
  const { busy, exportar } = useEscalasActions();
  const { selectedDate: activeDate, setSelectedDate } = useDataSelecionada(
    loadState.status === "success" ? loadState.data.escalas : [],
  );
  const [viewMode, setViewMode] = useState<ViewMode>("calendar");

  if (loadState.status !== "success") return null;
  const { escalas, hinos } = loadState.data;
  const selectedPlan = escalas.find((plan) => plan.date === activeDate) ?? null;

  return (
    <>
      {showGuided ? (
        <MontagemGuiada />
      ) : (
        <section className="card toolbar" aria-label="Montar e exportar">
          <button type="button" className="primary" onClick={() => setShowGuided(true)}>
            Montar ou ajustar a escala
          </button>
          <div className="view-toggle" role="group" aria-label="Modo de visualização">
            <button
              type="button"
              className={viewMode === "calendar" ? "toggle active" : "toggle"}
              onClick={() => setViewMode("calendar")}
            >
              Calendário
            </button>
            <button
              type="button"
              className={viewMode === "list" ? "toggle active" : "toggle"}
              onClick={() => setViewMode("list")}
            >
              Lista
            </button>
          </div>
          <button
            type="button"
            disabled={busy || escalas.length === 0}
            onClick={() => void exportar(escalas.map((plan) => plan.date))}
          >
            <FileSpreadsheet size={18} aria-hidden /> Exportar Excel
          </button>
        </section>
      )}

      {escalas.length === 0 ? (
        <p className="card empty">
          Nenhuma escala montada ainda. Use “Montar ou ajustar a escala”.
        </p>
      ) : viewMode === "calendar" ? (
        <Calendario />
      ) : (
        <section className="card" aria-labelledby="lista-titulo">
          <h2 id="lista-titulo">Domingos montados</h2>
          <ul className="plan-list">
            {escalas.map((plan) => (
              <li key={plan.date}>
                <button
                  type="button"
                  className={activeDate === plan.date ? "plan-row selected" : "plan-row"}
                  onClick={() => setSelectedDate(plan.date)}
                >
                  <span>
                    <strong>{formatDate(plan.date)}</strong> ·{" "}
                    {plan.status === "confirmed" ? "Confirmada" : "Rascunho"}
                  </span>
                  <span className="plan-hymns">
                    {plan.hinosIds.map((id) => hymnTitle(hinos, id)).join(" + ")}
                  </span>
                </button>
              </li>
            ))}
          </ul>
        </section>
      )}

      {selectedPlan !== null && (
        <DetalheDomingo
          key={`${selectedPlan.date}-${selectedPlan.hinosIds.join("-")}-${selectedPlan.status}`}
          plano={selectedPlan}
        />
      )}
    </>
  );
}
