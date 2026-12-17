"use client";

import { useState } from "react";
import { FileSpreadsheet } from "lucide-react";
import { formatDate, hymnTitle } from "@/shared/lib/format";
import type { GeneratePayload, Hymn, Musician, SundayPlan } from "@/shared/types/types";
import { CalendarView } from "./components/CalendarView";
import { GuidedGenerate } from "./components/GuidedGenerate";
import { SundayDetail } from "./components/SundayDetail";

type ViewMode = "calendar" | "list";

export interface EscalasScreenProps {
  escalas: SundayPlan[];
  hinos: Hymn[];
  musicos: Musician[];
  selectedDate: string | null;
  showGuided: boolean;
  busy: boolean;
  onSelectDate: (date: string) => void;
  onOpenGuided: () => void;
  onGenerate: (payload: GeneratePayload) => Promise<void>;
  onUpdatePlan: (date: string, patch: Record<string, unknown>) => Promise<void>;
  onWhatsApp: (date: string) => Promise<void>;
  onExportExcel: (datas: string[]) => Promise<void>;
}

export function EscalasScreen({
  escalas,
  hinos,
  musicos,
  selectedDate,
  showGuided,
  busy,
  onSelectDate,
  onOpenGuided,
  onGenerate,
  onUpdatePlan,
  onWhatsApp,
  onExportExcel,
}: EscalasScreenProps) {
  const [viewMode, setViewMode] = useState<ViewMode>("calendar");
  const selectedPlan = escalas.find((plan) => plan.date === selectedDate) ?? null;

  return (
    <>
      {showGuided ? (
        <GuidedGenerate busy={busy} onGenerate={onGenerate} />
      ) : (
        <section className="card toolbar" aria-label="Montar e exportar">
          <button type="button" className="primary" onClick={onOpenGuided}>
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
            onClick={() => void onExportExcel(escalas.map((plan) => plan.date))}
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
        <CalendarView
          escalas={escalas}
          hinos={hinos}
          selectedDate={selectedDate}
          onSelect={onSelectDate}
        />
      ) : (
        <section className="card" aria-labelledby="lista-titulo">
          <h2 id="lista-titulo">Domingos montados</h2>
          <ul className="plan-list">
            {escalas.map((plan) => (
              <li key={plan.date}>
                <button
                  type="button"
                  className={selectedDate === plan.date ? "plan-row selected" : "plan-row"}
                  onClick={() => onSelectDate(plan.date)}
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
        <SundayDetail
          key={`${selectedPlan.date}-${selectedPlan.hinosIds.join("-")}-${selectedPlan.status}`}
          plan={selectedPlan}
          hinos={hinos}
          musicos={musicos}
          busy={busy}
          onUpdate={onUpdatePlan}
          onWhatsApp={onWhatsApp}
        />
      )}
    </>
  );
}
