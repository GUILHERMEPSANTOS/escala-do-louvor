"use client";

import { useState } from "react";
import { Info, ListChecks, MessageCircle, Mic, Send, Wrench } from "lucide-react";
import { assistantAsk } from "@/shared/lib/api";

const SUGGESTIONS = [
  "Por que esta escala?",
  "Quem está sobrecarregado?",
  "Conferir problemas",
  "Resumo para o WhatsApp",
  "Sugerir hinos para a palavra vitória",
];

interface SpeechRecognitionLike {
  lang: string;
  start: () => void;
  onresult: ((event: { results: { 0: { 0: { transcript: string } } } }) => void) | null;
  onerror: (() => void) | null;
}

interface SpeechWindow {
  SpeechRecognition?: new () => SpeechRecognitionLike;
  webkitSpeechRecognition?: new () => SpeechRecognitionLike;
}

/** "Pedir ajuda": pergunta em linguagem natural, com sugestões prontas e microfone. */
export function AssistantPanel({ busy }: { busy: boolean }) {
  const [pergunta, setQuestion] = useState("");
  const [resposta, setAnswer] = useState("");
  const [asking, setAsking] = useState(false);
  const [voiceError, setVoiceError] = useState("");

  const ask = async (text: string): Promise<void> => {
    const trimmed = text.trim();
    if (trimmed === "") return;
    setAsking(true);
    setVoiceError("");
    try {
      const data = await assistantAsk(trimmed);
      setAnswer(data.resposta);
    } catch {
      setAnswer("Não consegui responder agora. Tente de novo em instantes.");
    } finally {
      setAsking(false);
    }
  };

  const startVoice = (): void => {
    const speechWindow = window as unknown as SpeechWindow;
    const ctor = speechWindow.SpeechRecognition ?? speechWindow.webkitSpeechRecognition;
    if (ctor === undefined) {
      setVoiceError(
        "Este aparelho não tem microfone de voz no navegador. Use os botões de sugestão ou digite.",
      );
      return;
    }
    const recognition = new ctor();
    recognition.lang = "pt-BR";
    recognition.onresult = (event) => {
      const transcript = event.results[0][0].transcript;
      setQuestion(transcript);
      void ask(transcript);
    };
    recognition.onerror = () => {
      setVoiceError("Não consegui ouvir. Tente de novo ou digite a pergunta.");
    };
    recognition.start();
  };

  return (
    <section className="card" aria-labelledby="pedir-ajuda">
      <h2 id="pedir-ajuda">Pedir ajuda</h2>
      <p className="muted">
        Pergunte em palavras simples. O assistente explica a escala, confere
        problemas e monta o resumo da semana.
      </p>

      <div className="chips">
        {SUGGESTIONS.map((sugestao) => (
          <button
            key={sugestao}
            type="button"
            className="chip"
            disabled={busy || asking}
            onClick={() => {
              setQuestion(sugestao);
              void ask(sugestao);
            }}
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

      <form
        className="ask-row"
        onSubmit={(event) => {
          event.preventDefault();
          void ask(pergunta);
        }}
      >
        <input
          type="text"
          value={pergunta}
          placeholder="Ex.: por que este domingo tem esses hinos?"
          aria-label="Sua pergunta para o assistente"
          onChange={(event) => setQuestion(event.target.value)}
        />
        <button type="button" onClick={startVoice} aria-label="Perguntar falando">
          <Mic size={18} aria-hidden /> Falar
        </button>
        <button type="submit" className="primary" disabled={busy || asking}>
          <Send size={18} aria-hidden /> {asking ? "Pensando…" : "Perguntar"}
        </button>
      </form>

      {voiceError !== "" && (
        <p className="muted" role="status">
          {voiceError}
        </p>
      )}
      {resposta !== "" && (
        <p className="answer" role="status">
          {resposta}
        </p>
      )}
    </section>
  );
}
