"use client";

import { Type } from "lucide-react";
import { useUi } from "@/shared/context/UiContext";
import { FAQ_ITEMS } from "./constantes";

export { Tour } from "./tour";

export function AjudaScreen() {
  const { largeText, openTour, toggleLargeText } = useUi();

  return (
    <section className="card" aria-labelledby="ajuda-titulo">
      <h2 id="ajuda-titulo">Ajuda</h2>
      <div className="actions">
        <button type="button" onClick={openTour}>
          Rever o tour de primeiro uso
        </button>
        <button type="button" onClick={toggleLargeText} aria-pressed={largeText}>
          <Type size={18} aria-hidden />{" "}
          {largeText ? "Voltar às letras normais" : "Deixar as letras maiores"}
        </button>
      </div>
      <div style={{ marginTop: "1rem" }}>
        {FAQ_ITEMS.map((item) => (
          <div className="faq-item" key={item.pergunta}>
            <strong>{item.pergunta}</strong>
            <p>{item.resposta}</p>
          </div>
        ))}
      </div>
    </section>
  );
}
