"use client";

import { useState } from "react";
import { RotateCcw } from "lucide-react";
import { perguntarAssistente } from "./api/buscas";
import { EntradaChat } from "./entrada-chat";
import { ListaMensagens } from "./lista-mensagens";
import { SugestoesChat } from "./sugestoes-chat";
import type { ChatMensagem, ChatStatus } from "./tipos";
import { criarIdMensagem } from "./utilidades";

export function ChatScreen() {
  const [mensagens, setMensagens] = useState<ChatMensagem[]>([]);
  const [status, setStatus] = useState<ChatStatus>({ status: "idle" });

  const carregando = status.status === "loading";

  const enviarPergunta = async (
    texto: string,
    opcoes?: { adicionarUsuario?: boolean },
  ): Promise<void> => {
    const trimmed = texto.trim();
    if (trimmed === "" || status.status === "loading") return;

    const adicionarUsuario = opcoes?.adicionarUsuario ?? true;
    if (adicionarUsuario) {
      const novaMensagemUsuario: ChatMensagem = {
        id: criarIdMensagem("usuario"),
        autor: "usuario",
        texto: trimmed,
        criadaEm: new Date().toISOString(),
      };
      setMensagens((anteriores) => [...anteriores, novaMensagemUsuario]);
    }

    setStatus({ status: "loading" });

    try {
      const data = await perguntarAssistente(trimmed);
      const novaMensagemAssistente: ChatMensagem = {
        id: criarIdMensagem("assistente"),
        autor: "assistente",
        texto: data.resposta,
        criadaEm: new Date().toISOString(),
      };
      setMensagens((anteriores) => [...anteriores, novaMensagemAssistente]);
      setStatus({ status: "success" });
    } catch {
      setStatus({
        status: "error",
        message: "Não consegui responder agora. Tente de novo em instantes.",
        lastQuestion: trimmed,
      });
    }
  };

  return (
    <section className="card chat-card" aria-labelledby="chat-titulo">
      <div>
        <h2 id="chat-titulo">Chat — Pedir ajuda</h2>
        <p className="muted">
          Pergunte em palavras simples. O assistente explica a escala, confere
          problemas e monta o resumo da semana.
        </p>
      </div>

      <SugestoesChat
        disabled={carregando}
        onSelect={(sugestao) => {
          void enviarPergunta(sugestao);
        }}
      />

      <ListaMensagens mensagens={mensagens} carregando={carregando} />

      {status.status === "error" && (
        <div className="error" role="alert">
          <p>{status.message}</p>
          <div className="actions">
            <button
              type="button"
              onClick={() => {
                void enviarPergunta(status.lastQuestion, {
                  adicionarUsuario: false,
                });
              }}
            >
              <RotateCcw size={16} aria-hidden /> Tentar novamente
            </button>
          </div>
        </div>
      )}

      <EntradaChat
        carregando={carregando}
        onEnviar={(texto) => {
          void enviarPergunta(texto);
        }}
      />
    </section>
  );
}
