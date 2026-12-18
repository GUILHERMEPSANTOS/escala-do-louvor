import { requestJson } from "@/shared/lib/http";
import type { PerguntaResponse } from "./tipos";

export function perguntarAssistente(
  pergunta: string,
): Promise<PerguntaResponse> {
  return requestJson("/api/assistant", {
    method: "POST",
    body: JSON.stringify({ kind: "ask", pergunta }),
  });
}
