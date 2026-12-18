import { requestJson } from "@/shared/lib/http";
import type { ProblemasResponse, WhatsAppResponse } from "./tipos";

export function buscarProblemas(): Promise<ProblemasResponse> {
  return requestJson("/api/assistant", {
    method: "POST",
    body: JSON.stringify({ kind: "problems" }),
  });
}

export function buscarResumoWhatsApp(date: string): Promise<WhatsAppResponse> {
  return requestJson("/api/assistant", {
    method: "POST",
    body: JSON.stringify({ kind: "whatsapp", date }),
  });
}
