export type ChatAutor = "usuario" | "assistente";

export interface ChatMensagem {
  id: string;
  autor: ChatAutor;
  texto: string;
  criadaEm: string;
}

export type ChatStatus =
  | { status: "idle" }
  | { status: "loading" }
  | { status: "error"; message: string; lastQuestion: string }
  | { status: "success" };

export interface SpeechRecognitionEventLike {
  results: {
    0: {
      0: {
        transcript: string;
      };
    };
  };
}

export interface SpeechRecognitionLike {
  lang: string;
  start: () => void;
  onresult: ((event: SpeechRecognitionEventLike) => void) | null;
  onerror: (() => void) | null;
}

export type SpeechRecognitionConstructor = new () => SpeechRecognitionLike;
