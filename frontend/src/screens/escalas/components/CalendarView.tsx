"use client";

import { useMemo, useState } from "react";
import type { Hymn, SundayPlan } from "@/shared/types/types";
import { hymnTitle, monthName } from "@/shared/lib/format";

interface CalendarViewProps {
  escalas: SundayPlan[];
  hinos: Hymn[];
  selectedDate: string | null;
  onSelect: (date: string) => void;
}

const WEEKDAYS = ["dom", "seg", "ter", "qua", "qui", "sex", "sáb"];

function monthKey(iso: string): string {
  return iso.slice(0, 7);
}

function shiftMonth(key: string, delta: number): string {
  const [ano = 1970, mes = 1] = key.split("-").map(Number);
  const date = new Date(Date.UTC(ano, mes - 1 + delta, 1));
  return `${date.getUTCFullYear()}-${String(date.getUTCMonth() + 1).padStart(2, "0")}`;
}

function daysOfMonth(key: string): { iso: string; day: number; weekday: number }[] {
  const [ano = 1970, mes = 1] = key.split("-").map(Number);
  const total = new Date(Date.UTC(ano, mes, 0)).getUTCDate();
  const days: { iso: string; day: number; weekday: number }[] = [];
  for (let day = 1; day <= total; day++) {
    const date = new Date(Date.UTC(ano, mes - 1, day));
    days.push({
      iso: `${key}-${String(day).padStart(2, "0")}`,
      day,
      weekday: date.getUTCDay(),
    });
  }
  return days;
}

/** Calendário mensal: domingos clicáveis com status e hinos. */
export function CalendarView({
  escalas,
  hinos,
  selectedDate,
  onSelect,
}: CalendarViewProps) {
  const initialMonth = useMemo(() => {
    const first = escalas[0];
    if (first !== undefined) return monthKey(first.date);
    const now = new Date();
    return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, "0")}`;
  }, [escalas]);
  const [visibleMonth, setVisibleMonth] = useState<string>(initialMonth);

  const planByDate = useMemo(
    () => new Map(escalas.map((plan) => [plan.date, plan])),
    [escalas],
  );
  const days = daysOfMonth(visibleMonth);
  const leadingBlanks = days[0]?.weekday ?? 0;
  const [yearText = "", monthText = ""] = visibleMonth.split("-");

  return (
    <section className="card" aria-labelledby="calendario-titulo">
      <div className="calendar-header">
        <h2 id="calendario-titulo">
          {monthName(Number(monthText))} de {yearText}
        </h2>
        <div className="calendar-nav">
          <button type="button" onClick={() => setVisibleMonth(shiftMonth(visibleMonth, -1))}>
            ← Mês anterior
          </button>
          <button type="button" onClick={() => setVisibleMonth(shiftMonth(visibleMonth, 1))}>
            Próximo mês →
          </button>
        </div>
      </div>

      <div className="calendar-grid" role="grid" aria-label="Calendário do mês">
        {WEEKDAYS.map((weekday) => (
          <div key={weekday} className="calendar-weekday" aria-hidden="true">
            {weekday}
          </div>
        ))}
        {Array.from({ length: leadingBlanks }, (_, index) => (
          <div key={`blank-${index}`} className="calendar-blank" />
        ))}
        {days.map(({ iso, day, weekday }) => {
          const plan = planByDate.get(iso);
          if (weekday !== 0) {
            return (
              <div key={iso} className="calendar-day muted">
                {day}
              </div>
            );
          }
          const statusClass =
            plan === undefined
              ? "not-built"
              : plan.status === "confirmed"
                ? "confirmed"
                : "draft";
          return (
            <button
              key={iso}
              type="button"
              className={`calendar-sunday ${statusClass}${selectedDate === iso ? " selected" : ""}`}
              onClick={() => onSelect(iso)}
              aria-label={`Domingo ${day}: ${plan === undefined ? "não montado" : plan.hinosIds.map((id) => hymnTitle(hinos, id)).join(" e ")}`}
            >
              <strong>{day}</strong>
              {plan === undefined ? (
                <span>Não montado</span>
              ) : (
                <>
                  <span>{plan.status === "confirmed" ? "Confirmada" : "Rascunho"}</span>
                  {plan.hinosIds.map((id) => (
                    <span key={id} className="calendar-hymn">
                      {hymnTitle(hinos, id)}
                    </span>
                  ))}
                </>
              )}
            </button>
          );
        })}
      </div>
    </section>
  );
}
