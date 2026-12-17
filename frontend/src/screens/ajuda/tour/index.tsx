"use client";

import { useState } from "react";
import { ArrowLeft, ArrowRight } from "lucide-react";
import { STEPS } from "./constantes";

export function Tour({ onClose }: { onClose: () => void }) {
  const [step, setStep] = useState(0);
  const current = STEPS[step];
  if (current === undefined) return null;
  const Icon = current.icon;

  return (
    <div className="overlay" role="dialog" aria-modal="true" aria-labelledby="tour-titulo">
      <div className="dialog">
        <Icon size={32} aria-hidden />
        <h2 id="tour-titulo" style={{ marginTop: "0.75rem" }}>
          {current.titulo}
        </h2>
        <p>{current.text}</p>
        <p className="muted">
          Tela {step + 1} de {STEPS.length}
        </p>
        <div className="step-actions" style={{ marginTop: "1rem" }}>
          {step > 0 ? (
            <button type="button" onClick={() => setStep(step - 1)}>
              <ArrowLeft size={18} aria-hidden /> Voltar
            </button>
          ) : (
            <button type="button" className="ghost" onClick={onClose}>
              Pular
            </button>
          )}
          {step < STEPS.length - 1 ? (
            <button type="button" className="primary" onClick={() => setStep(step + 1)}>
              Continuar <ArrowRight size={18} aria-hidden />
            </button>
          ) : (
            <button type="button" className="primary" onClick={onClose}>
              Entendi
            </button>
          )}
        </div>
      </div>
    </div>
  );
}
