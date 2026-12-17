"use client";

import { useState } from "react";
import { ArrowLeft, ArrowRight, CalendarPlus } from "lucide-react";
import type { GeneratePayload } from "@/shared/types/types";
import { monthName } from "@/shared/lib/format";
import { useEscalasActions } from "../hooks/useEscalasActions";
import { MODES } from "./constantes";
import type { Mode } from "./tipos";
import { brDate, nextSundayIso } from "./utilidades";

export function MontagemGuiada() {
  const { busy, gerar } = useEscalasActions();
  const [step, setStep] = useState(1);
  const [modo, setModo] = useState<Mode>("quarter");
  const [date, setDate] = useState<string>(nextSundayIso());
  const [monthValue, setMonthValue] = useState<string>(() => {
    const now = new Date();
    return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, "0")}`;
  });
  const [palavraDoLider, setPalavraDoLider] = useState<string>("");

  const summary = (): string => {
    const words =
      palavraDoLider.trim() === ""
        ? "sem palavra do líder"
        : `com a palavra do líder "${palavraDoLider.trim()}"`;
    if (modo === "quarter") {
      return `Serão montados 13 domingos a partir de ${brDate(date)}, ${words}.`;
    }
    if (modo === "date") {
      return `Será montado o domingo da semana de ${brDate(date)}, ${words}.`;
    }
    const [ano = "", mes = ""] = monthValue.split("-");
    return `Serão montados os domingos restantes de ${monthName(Number(mes))} de ${ano}, ${words}.`;
  };

  const submit = async (): Promise<void> => {
    const payload: GeneratePayload = { modo, palavraDoLider: palavraDoLider.trim() };
    if (modo === "mes") {
      const [ano = "0", mes = "1"] = monthValue.split("-");
      payload.ano = Number(ano);
      payload.mes = Number(mes);
    } else {
      payload.date = date;
    }
    await gerar(payload);
    setStep(1);
  };

  return (
    <section className="card" aria-labelledby="montar-titulo">
      <h2 id="montar-titulo">Montar a escala</h2>

      <div className="progress" aria-live="polite">
        <span>Passo {step} de 3</span>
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
                aria-checked={modo === item.value}
                className={modo === item.value ? "mode active" : "mode"}
                onClick={() => setModo(item.value)}
              >
                <strong>{item.rotulo}</strong>
                <span>{item.hint}</span>
              </button>
            ))}
          </div>
          <div className="form-grid" style={{ marginTop: "1rem" }}>
            {modo === "mes" ? (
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
                {modo === "quarter" ? "Primeiro domingo" : "Data do domingo"}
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
              value={palavraDoLider}
              placeholder="Ex.: Poder"
              onChange={(event) => setPalavraDoLider(event.target.value)}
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
