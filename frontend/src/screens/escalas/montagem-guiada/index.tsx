"use client";

import { useState } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { ArrowLeft, ArrowRight, CalendarPlus } from "lucide-react";
import type { GeneratePayload } from "@/shared/types/types";
import { monthName } from "@/shared/lib/format";
import { useEscalasActions } from "../hooks/useEscalasActions";
import { MODES } from "./constantes";
import {
  montagemGuiadaEsquema,
  type MontagemGuiadaFormValues,
} from "./esquemas";
import { brDate, currentMonthIso, nextSundayIso } from "./utilidades";

export function MontagemGuiada() {
  const { busy, gerar } = useEscalasActions();
  const [step, setStep] = useState(1);
  const { register, handleSubmit, watch, setValue } =
    useForm<MontagemGuiadaFormValues>({
      resolver: zodResolver(montagemGuiadaEsquema),
      defaultValues: {
        modo: "quarter",
        date: nextSundayIso(),
        monthValue: currentMonthIso(),
        palavraDoLider: "",
      },
    });

  const modo = watch("modo");
  const date = watch("date");
  const monthValue = watch("monthValue");
  const palavraDoLider = watch("palavraDoLider");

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

  const submit = async (values: MontagemGuiadaFormValues): Promise<void> => {
    const payload: GeneratePayload = {
      modo: values.modo,
      palavraDoLider: values.palavraDoLider.trim(),
    };
    if (values.modo === "mes") {
      const [ano = "0", mes = "1"] = values.monthValue.split("-");
      payload.ano = Number(ano);
      payload.mes = Number(mes);
    } else {
      payload.date = values.date;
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

      <form
        onSubmit={(event) => {
          void handleSubmit(submit)(event);
        }}
      >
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
                  onClick={() => setValue("modo", item.value)}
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
                  <input type="month" {...register("monthValue")} />
                </label>
              ) : (
                <label>
                  {modo === "quarter" ? "Primeiro domingo" : "Data do domingo"}
                  <input type="date" {...register("date")} />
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
                placeholder="Ex.: Poder"
                {...register("palavraDoLider")}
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
            <button type="submit" className="primary" disabled={busy}>
              <CalendarPlus size={18} aria-hidden /> {busy ? "Montando…" : "Montar a escala"}
            </button>
          )}
        </div>
      </form>
    </section>
  );
}
