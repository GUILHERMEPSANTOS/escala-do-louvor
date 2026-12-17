"use client";

import { useEffect, useState } from "react";
import {
  CalendarCheck,
  CalendarPlus,
  MessageCircle,
  Wrench,
} from "lucide-react";
import { INSTRUMENTS, type Hymn, type Musician, type SundayPlan } from "@/domain/types";
import type { Problem } from "@/domain/assistant";
import { assistantProblems } from "@/lib/api";
import { formatDate, hymnKeyLabel, musicianName } from "@/lib/format";

interface DashboardProps {
  plans: SundayPlan[];
  hymns: Hymn[];
  musicians: Musician[];
  busy: boolean;
  onOpenSchedules: () => void;
  onOpenGuided: () => void;
  onSelectPlan: (date: string) => void;
  onConfirmPlan: (date: string) => Promise<void>;
  onWhatsApp: (date: string) => Promise<void>;
  onFixProblem: (problem: Problem) => Promise<void>;
}

function todayIso(): string {
  const now = new Date();
  const month = String(now.getMonth() + 1).padStart(2, "0");
  const day = String(now.getDate()).padStart(2, "0");
  return `${now.getFullYear()}-${month}-${day}`;
}

/** Painel de trabalho: próximo domingo, pendências e próximos domingos. */
export function Dashboard({
  plans,
  hymns,
  musicians,
  busy,
  onOpenSchedules,
  onOpenGuided,
  onSelectPlan,
  onConfirmPlan,
  onWhatsApp,
  onFixProblem,
}: DashboardProps) {
  const [problems, setProblems] = useState<Problem[]>([]);
  const today = todayIso();
  const ordered = [...plans].sort((a, b) => a.date.localeCompare(b.date));
  const next = ordered.find((plan) => plan.date >= today) ?? ordered[ordered.length - 1];
  const upcoming = ordered.filter((plan) => plan.date >= today).slice(0, 6);

  useEffect(() => {
    let cancelled = false;
    assistantProblems()
      .then((data) => {
        if (!cancelled) setProblems(data.problems);
      })
      .catch(() => {
        if (!cancelled) setProblems([]);
      });
    return () => {
      cancelled = true;
    };
  }, [plans]);

  if (next === undefined) {
    return (
      <section className="card empty">
        <h2>Nenhuma escala montada ainda</h2>
        <p>Monte o primeiro trimestre em 3 passos guiados.</p>
        <div className="actions" style={{ justifyContent: "center" }}>
          <button type="button" className="primary" onClick={onOpenGuided}>
            <CalendarPlus size={18} aria-hidden /> Montar a primeira escala
          </button>
        </div>
      </section>
    );
  }

  return (
    <>
      <section className="card" aria-labelledby="proximo-domingo">
        <div className="next-sunday-head">
          <div>
            <p className="muted">Próximo domingo</p>
            <p className="next-sunday-date" id="proximo-domingo">
              {formatDate(next.date)}
            </p>
          </div>
          <span className={next.status === "confirmed" ? "badge confirmed" : "badge draft"}>
            {next.status === "confirmed"
              ? "Confirmado"
              : "Rascunho — a equipe ainda não foi avisada"}
          </span>
        </div>

        <ul className="hymn-lines">
          {next.hymnIds.map((id) => {
            const hymn = hymns.find((item) => item.id === id);
            return (
              <li key={id}>
                <span>{hymn?.title ?? "Hino removido"}</span>
                <span className="key-badge">{hymnKeyLabel(hymn)}</span>
              </li>
            );
          })}
        </ul>

        <div className="team-grid" aria-label="Equipe do próximo domingo">
          {INSTRUMENTS.map((instrument) => (
            <div className="team-item" key={instrument}>
              <span>{instrument}</span>
              <strong>{musicianName(musicians, next.assignments[instrument])}</strong>
            </div>
          ))}
        </div>

        <div className="actions">
          {next.status === "draft" && (
            <button
              type="button"
              className="primary"
              disabled={busy}
              onClick={() => void onConfirmPlan(next.date)}
            >
              <CalendarCheck size={18} aria-hidden /> Confirmar este domingo
            </button>
          )}
          <button type="button" onClick={onOpenSchedules}>
            Ver a escala completa
          </button>
          <button type="button" onClick={() => void onWhatsApp(next.date)}>
            <MessageCircle size={18} aria-hidden /> Avisar a equipe no WhatsApp
          </button>
        </div>
      </section>

      {problems.length > 0 && (
        <section className="card" aria-labelledby="pendencias">
          <h2 id="pendencias">Pendências ({problems.length})</h2>
          <ul className="problem-list">
            {problems.map((problem, index) => (
              <li className="problem-item" key={`${problem.kind}-${problem.date ?? "geral"}-${index}`}>
                <div className="problem-text">
                  <p className="problem-title">{problem.title}</p>
                  <p className="problem-detail">{problem.detail}</p>
                </div>
                {problem.fix !== null && (
                  <button
                    type="button"
                    disabled={busy}
                    onClick={() => void onFixProblem(problem)}
                  >
                    <Wrench size={18} aria-hidden /> {problem.fix.label}
                  </button>
                )}
              </li>
            ))}
          </ul>
        </section>
      )}

      <section className="card" aria-labelledby="proximos">
        <h2 id="proximos">Próximos domingos</h2>
        <ul className="upcoming-list">
          {upcoming.map((plan) => (
            <li key={plan.date}>
              <button
                type="button"
                className="upcoming-row"
                onClick={() => onSelectPlan(plan.date)}
              >
                <span>
                  <strong>{formatDate(plan.date)}</strong> ·{" "}
                  {plan.hymnIds
                    .map((id) => hymns.find((h) => h.id === id)?.title ?? "")
                    .join(" + ")}
                </span>
                <span className={plan.status === "confirmed" ? "badge confirmed" : "badge draft"}>
                  {plan.status === "confirmed" ? "Confirmado" : "Rascunho"}
                </span>
              </button>
            </li>
          ))}
        </ul>
      </section>
    </>
  );
}
