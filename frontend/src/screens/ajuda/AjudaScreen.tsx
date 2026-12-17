"use client";

import { Type } from "lucide-react";

export interface AjudaScreenProps {
  largeText: boolean;
  onOpenTour: () => void;
  onToggleLargeText: () => void;
}

const FAQ_ITEMS = [
  {
    pergunta: "Como monto a escala do trimestre?",
    resposta:
      "Na aba Escalas, toque em “Montar ou ajustar a escala” e siga os 3 passos. Domingos confirmados nunca são apagados ao remontar.",
  },
  {
    pergunta: "O que é rascunho e confirmado?",
    resposta:
      "Rascunho é a escala montada, ainda sem avisar a equipe. Confirmado é quando está fechada e pronta para avisar no WhatsApp.",
  },
  {
    pergunta: "Não posso tocar neste domingo. E agora?",
    resposta:
      "Na aba “Minha escala”, toque no seu nome e em “Não posso neste domingo”. O aplicativo sugere um substituto na hora.",
  },
  {
    pergunta: "Como mudo o tom de um hino?",
    resposta: "Na aba Hinos, edite o tom da equipe ao lado do nome do hino e salve.",
  },
];

export function AjudaScreen({
  largeText,
  onOpenTour,
  onToggleLargeText,
}: AjudaScreenProps) {
  return (
    <section className="card" aria-labelledby="ajuda-titulo">
      <h2 id="ajuda-titulo">Ajuda</h2>
      <div className="actions">
        <button type="button" onClick={onOpenTour}>
          Rever o tour de primeiro uso
        </button>
        <button type="button" onClick={onToggleLargeText} aria-pressed={largeText}>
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
