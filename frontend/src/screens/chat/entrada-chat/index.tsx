"use client";

import { useState } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { Mic, Send } from "lucide-react";
import { obterReconhecimentoVoz } from "../utilidades";
import { entradaChatEsquema, type EntradaChatFormValues } from "./esquemas";

interface EntradaChatProps {
  carregando: boolean;
  onEnviar: (pergunta: string) => void;
}

export function EntradaChat({ carregando, onEnviar }: EntradaChatProps) {
  const { register, handleSubmit, reset } = useForm<EntradaChatFormValues>({
    resolver: zodResolver(entradaChatEsquema),
    defaultValues: { pergunta: "" },
  });
  const [voiceError, setVoiceError] = useState("");

  const onSubmit = (values: EntradaChatFormValues): void => {
    if (carregando) return;
    setVoiceError("");
    reset();
    onEnviar(values.pergunta);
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
      reset();
      onEnviar(transcript);
    };
    recognition.onerror = () => {
      setVoiceError("Não consegui ouvir. Tente de novo ou digite a pergunta.");
    };
    recognition.start();
  };

  return (
    <div>
      <form
        className="ask-row"
        onSubmit={(event) => {
          void handleSubmit(onSubmit)(event);
        }}
      >
        <label htmlFor="chat-pergunta" className="sr-only">
          Sua pergunta para o assistente
        </label>
        <input
          id="chat-pergunta"
          type="text"
          placeholder="Ex.: por que este domingo tem esses hinos?"
          aria-label="Sua pergunta para o assistente"
          disabled={carregando}
          {...register("pergunta")}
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
