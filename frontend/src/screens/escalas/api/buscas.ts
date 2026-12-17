import { requestJson } from "@/shared/lib/http";
import type { ExplicarEscalaResponse } from "./tipos";

export function explicarEscala(date: string): Promise<ExplicarEscalaResponse> {
  return requestJson("/api/assistant", {
    method: "POST",
    body: JSON.stringify({ kind: "explain", date }),
  });
}
