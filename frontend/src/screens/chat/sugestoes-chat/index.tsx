"use client";

import { Info, ListChecks, MessageCircle, Wrench } from "lucide-react";
import { SUGGESTIONS } from "../constantes";

interface SugestoesChatProps {
  disabled: boolean;
  onSelect: (sugestao: string) => void;
}

export function SugestoesChat({ disabled, onSelect }: SugestoesChatProps) {
  return (
    <div className="chips" role="group" aria-label="Sugestões de perguntas">
      {SUGGESTIONS.map((sugestao) => (
        <button
          key={sugestao}
          type="button"
          className="chip"
          disabled={disabled}
          onClick={() => onSelect(sugestao)}
        >
          {sugestao === "Por que esta escala?" ? (
            <Info size={16} aria-hidden />
          ) : sugestao === "Conferir problemas" ? (
            <ListChecks size={16} aria-hidden />
          ) : sugestao === "Resumo para o WhatsApp" ? (
            <MessageCircle size={16} aria-hidden />
          ) : (
            <Wrench size={16} aria-hidden />
          )}{" "}
          {sugestao}
        </button>
      ))}
    </div>
  );
}
