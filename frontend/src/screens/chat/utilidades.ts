import type { SpeechRecognitionConstructor } from "./tipos";

let sequenciaMensagem = 0;

export function criarIdMensagem(autor: string): string {
  sequenciaMensagem += 1;
  return `${autor}-${Date.now()}-${sequenciaMensagem}`;
}

function isSpeechRecognitionConstructor(
  value: unknown,
): value is SpeechRecognitionConstructor {
  return typeof value === "function";
}

export function obterReconhecimentoVoz(): SpeechRecognitionConstructor | null {
  if (typeof window === "undefined") return null;

  if ("SpeechRecognition" in window) {
    const candidate: unknown = Reflect.get(window, "SpeechRecognition");
    if (isSpeechRecognitionConstructor(candidate)) {
      return candidate;
    }
  }

  if ("webkitSpeechRecognition" in window) {
    const candidate: unknown = Reflect.get(window, "webkitSpeechRecognition");
    if (isSpeechRecognitionConstructor(candidate)) {
      return candidate;
    }
  }

  return null;
}
