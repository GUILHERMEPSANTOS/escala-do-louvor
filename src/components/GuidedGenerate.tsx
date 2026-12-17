"use client";

import { useState } from "react";
import { ArrowLeft, ArrowRight, CalendarPlus } from "lucide-react";
import type { GeneratePayload } from "@/lib/api";
import { monthName } from "@/lib/format";

type Mode = GeneratePayload["mode"];

interface GuidedGenerateProps {
  busy: boolean;
  onGenerate: (payload: GeneratePayload) => Promise<void>;
}

const MODES: { value: Mode; label: string; hint: string }[] = [
  { value: "quarter", label: "Trimestre", hint: "13 domingos seguidos" },
  { value: "month", label: "Mês", hint: "domingos restantes do mês" },
  { value: "date", label: "Um domingo", hint: "uma data específica" },
];

function nextSundayIso(): string {
  const now = new Date();
  const add = now.getDay() === 0 ? 0 : 7 - now.getDay();
  const date = new Date(now.getFullYear(), now.getMonth(), now.getDate() + add);
  const month = String(date.getMonth() + 1).padStart(2, "0");
  const day = String(date.getDate()).padStart(2, "0");
  return `${date.getFullYear()}-${month}-${day}`;
}

function brDate(iso: string): string {
  return iso.split("-").reverse().join("/");
}

/**
 * Montagem guiada em 3 passos: período → palavra do líder → conferir e
 * montar. Voltar não perde as escolhas (o estado fica no componente).
 */
export function GuidedGenerate({ busy, onGenerate }: GuidedGenerateProps) {
  const [step, setStep] = useState(1);
  const [mode, setMode] = useState<Mode>("quarter");
  const [date, setDate] = useState<string>(nextSundayIso());
  const [monthValue, setMonthValue] = useState<string>(() => {
    const now = new Date();
    return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, "0")}`;
  });
  const [leaderWords, setLeaderWords] = useState<string>("");

  const summary = (): string => {
    const words =
      leaderWords.trim() === ""
        ? "sem palavra do líder"
        : `com a palavra do líder "${leaderWords.trim()}"`;
    if (mode === "quarter") {
      return `Serão montados 13 domingos a partir de ${brDate(date)}, ${words}.`;
    }
    if (mode === "date") {
      return `Será montado o domingo da semana de ${brDate(date)}, ${words}.`;
    }
    const [year = "", month = ""] = monthValue.split("-");
    return `Serão montados os domingos restantes de ${monthName(Number(month))} de ${year}, ${words}.`;
  };

  const submit = async (): Promise<void> => {
    const payload: GeneratePayload = { mode, leaderWords: leaderWords.trim() };
    if (mode === "month") {
      const [year = "0", month = "1"] = monthValue.split("-");
      payload.year = Number(year);
      payload.month = Number(month);
    } else {
      payload.date = date;
    }
    await onGenerate(payload);
    setStep(1);
  };

  return (
    <section className="card" aria-labelledby="montar-titulo">
      <h2 id="montar-titulo">Montar a escala</h2>

      <div className="progress" aria-live="polite">
        <span>
          Passo {step} de 3
        </span>
        <div className="progress-track" aria-hidden>
          <div className="progress-fill" style={{ width: `${(step / 3) * 100}%` }} />
        </div>
      </div>

      {step === 1 && (
        <fieldset>
          <legend>Qual período você quer montar?</legend>
          <div className="mode-row" role="radiogroup" aria-label="Período da montagem">
            {MODES.map((item) => (
              <button
                key={item.value}
                type="button"
                role="radio"
                aria-checked={mode === item.value}
                className={mode === item.value ? "mode active" : "mode"}
                onClick={() => setMode(item.value)}
              >
                <strong>{item.label}</strong>
                <span>{item.hint}</span>
              </button>
            ))}
          </div>
          <div className="form-grid" style={{ marginTop: "1rem" }}>
            {mode === "month" ? (
              <label>
                Mês
                <input
                  type="month"
                  value={monthValue}
                  onChange={(event) => setMonthValue(event.target.value)}
                />
              </label>
            ) : (
              <label>
                {mode === "quarter" ? "Primeiro domingo" : "Data do domingo"}
                <input
                  type="date"
                  value={date}
                  onChange={(event) => setDate(event.target.value)}
                />
              </label>
            )}
          </div>
        </fieldset>
      )}

      {step === 2 && (
        <fieldset>
          <legend>O líder sugeriu alguma palavra?</legend>
          <p className="muted">
            Se o líder sugeriu uma palavra ou tema (por exemplo, “Poder” ou
            “Unção”), escreva aqui. O aplicativo procura hinos que combinam.
            Se não sugeriu, pode deixar vazio.
          </p>
          <label>
            Palavra do líder (opcional)
            <input
              type="text"
              value={leaderWords}
              placeholder="Ex.: Poder"
              onChange={(event) => setLeaderWords(event.target.value)}
            />
          </label>
        </fieldset>
      )}

      {step === 3 && (
        <div>
          <p className="summary" aria-live="polite">
            {summary()} Domingos já confirmados são preservados — remontar
            nunca apaga uma escala confirmada.
          </p>
        </div>
      )}

      <div className="step-actions">
        {step > 1 ? (
          <button type="button" onClick={() => setStep(step - 1)}>
            <ArrowLeft size={18} aria-hidden /> Voltar
          </button>
        ) : (
          <span />
        )}
        {step < 3 ? (
          <button type="button" className="primary" onClick={() => setStep(step + 1)}>
            Continuar <ArrowRight size={18} aria-hidden />
          </button>
        ) : (
          <button
            type="button"
            className="primary"
            disabled={busy}
            onClick={() => void submit()}
          >
            <CalendarPlus size={18} aria-hidden /> {busy ? "Montando…" : "Montar a escala"}
          </button>
        )}
      </div>
    </section>
  );
}
