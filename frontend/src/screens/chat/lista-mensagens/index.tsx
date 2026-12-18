"use client";

import { useEffect, useRef } from "react";
import type { ChatMensagem } from "../tipos";

interface ListaMensagensProps {
  mensagens: readonly ChatMensagem[];
  carregando: boolean;
}

export function ListaMensagens({
  mensagens,
  carregando,
}: ListaMensagensProps) {
  const fimRef = useRef<HTMLDivElement | null>(null);

  useEffect(() => {
    fimRef.current?.scrollIntoView({ behavior: "smooth", block: "end" });
  }, [mensagens.length, carregando]);

  return (
    <div
      className="chat-messages"
      role="log"
      aria-live="polite"
      aria-label="Histórico da conversa"
    >
      {mensagens.length === 0 && !carregando ? (
        <div className="chat-empty">
          <p>
            <strong>Nenhuma pergunta ainda.</strong>
          </p>
          <p>
            Escolha uma sugestão acima, digite sua dúvida ou toque em Falar para
            começar.
          </p>
        </div>
      ) : (
        mensagens.map((mensagem) => (
          <article
            key={mensagem.id}
            className={`chat-bubble ${mensagem.autor}`}
            aria-label={
              mensagem.autor === "usuario"
                ? "Mensagem enviada por você"
                : "Resposta do assistente"
            }
          >
            <span className="chat-author">
              {mensagem.autor === "usuario" ? "Você" : "Assistente"}
            </span>
            <p>{mensagem.texto}</p>
          </article>
        ))
      )}

      {carregando && (
        <p className="chat-thinking" role="status">
          Pensando…
        </p>
      )}
      <div ref={fimRef} />
    </div>
  );
}
