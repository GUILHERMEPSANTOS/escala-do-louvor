"use client";

import { useState } from "react";
import { Info, ListChecks, MessageCircle, Mic, Send, Wrench } from "lucide-react";
import { assistantAsk } from "@/lib/api";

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

/** "Pedir ajuda": pergunta em linguagem natural, com sugestões prontas e microfone. */
export function AssistantPanel({ busy }: { busy: boolean }) {
  const [question, setQuestion] = useState("");
  const [answer, setAnswer] = useState("");
  const [asking, setAsking] = useState(false);
  const [voiceError, setVoiceError] = useState("");

  const ask = async (text: string): Promise<void> => {
    const trimmed = text.trim();
    if (trimmed === "") return;
    setAsking(true);
    setVoiceError("");
    try {
      const data = await assistantAsk(trimmed);
      setAnswer(data.answer);
    } catch {
      setAnswer("Não consegui responder agora. Tente de novo em instantes.");
    } finally {
      setAsking(false);
    }
  };

  const startVoice = (): void => {
    const ctor = (
      window as unknown as {
        SpeechRecognition?: new () => SpeechRecognitionLike;
        webkitSpeechRecognition?: new () => SpeechRecognitionLike;
      }
    ).SpeechRecognition ??
      (
        window as unknown as {
          webkitSpeechRecognition?: new () => SpeechRecognitionLike;
        }
      ).webkitSpeechRecognition;
    if (ctor === undefined) {
      setVoiceError("Este aparelho não tem microfone de voz no navegador. Use os botões de sugestão ou digite.");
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
        {SUGGESTIONS.map((suggestion) => (
          <button
            key={suggestion}
            type="button"
            className="chip"
            disabled={busy || asking}
            onClick={() => {
              setQuestion(suggestion);
              void ask(suggestion);
            }}
          >
            {suggestion === "Por que esta escala?" ? (
              <Info size={16} aria-hidden />
            ) : suggestion === "Conferir problemas" ? (
              <ListChecks size={16} aria-hidden />
            ) : suggestion === "Resumo para o WhatsApp" ? (
              <MessageCircle size={16} aria-hidden />
            ) : (
              <Wrench size={16} aria-hidden />
            )}{" "}
            {suggestion}
          </button>
        ))}
      </div>

      <form
        className="ask-row"
        onSubmit={(event) => {
          event.preventDefault();
          void ask(question);
        }}
      >
        <input
          type="text"
          value={question}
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
      {answer !== "" && (
        <p className="answer" role="status">
          {answer}
        </p>
      )}
    </section>
  );
}
