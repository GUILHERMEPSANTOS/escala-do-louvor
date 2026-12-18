"use client";

import { useState } from "react";
import { Mic, Send } from "lucide-react";
import { obterReconhecimentoVoz } from "../utilidades";

interface EntradaChatProps {
  carregando: boolean;
  onEnviar: (pergunta: string) => void;
}

export function EntradaChat({ carregando, onEnviar }: EntradaChatProps) {
  const [pergunta, setPergunta] = useState("");
  const [voiceError, setVoiceError] = useState("");

  const handleSubmit = (event: React.FormEvent<HTMLFormElement>): void => {
    event.preventDefault();
    const trimmed = pergunta.trim();
    if (trimmed === "" || carregando) return;
    setVoiceError("");
    setPergunta("");
    onEnviar(trimmed);
  };

  const startVoice = (): void => {
    if (carregando) return;
    const ctor = obterReconhecimentoVoz();
    if (ctor === null) {
      setVoiceError(
        "Este aparelho não tem microfone de voz no navegador. Use os botões de sugestão ou digite.",
      );
      return;
    }
    setVoiceError("");
    const recognition = new ctor();
    recognition.lang = "pt-BR";
    recognition.onresult = (event) => {
      const transcript = event.results[0][0].transcript.trim();
      if (transcript === "") return;
      setPergunta("");
      onEnviar(transcript);
    };
    recognition.onerror = () => {
      setVoiceError("Não consegui ouvir. Tente de novo ou digite a pergunta.");
    };
    recognition.start();
  };

  return (
    <div>
      <form className="ask-row" onSubmit={handleSubmit}>
        <label htmlFor="chat-pergunta" className="sr-only">
          Sua pergunta para o assistente
        </label>
        <input
          id="chat-pergunta"
          type="text"
          value={pergunta}
          placeholder="Ex.: por que este domingo tem esses hinos?"
          aria-label="Sua pergunta para o assistente"
          disabled={carregando}
          onChange={(event) => setPergunta(event.target.value)}
        />
        <button
          type="button"
          onClick={startVoice}
          disabled={carregando}
          aria-label="Perguntar falando"
        >
          <Mic size={18} aria-hidden /> Falar
        </button>
        <button type="submit" className="primary" disabled={carregando}>
          <Send size={18} aria-hidden />{" "}
          {carregando ? "Pensando…" : "Perguntar"}
        </button>
      </form>

      {voiceError !== "" && (
        <p className="muted" role="status" style={{ marginTop: "0.5rem" }}>
          {voiceError}
        </p>
      )}
    </div>
  );
}
