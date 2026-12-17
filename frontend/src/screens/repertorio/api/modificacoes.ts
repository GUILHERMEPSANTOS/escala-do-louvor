import { requestJson } from "@/shared/lib/http";
import type { CriarHinoPayload, Hymn } from "./tipos";

export function salvarHino(hymn: Hymn): Promise<Hymn> {
  return requestJson(`/api/hymns/${hymn.id}`, {
    method: "PUT",
    body: JSON.stringify(hymn),
  });
}

export function criarHino(payload: CriarHinoPayload): Promise<Hymn> {
  return requestJson("/api/hymns", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export function removerHino(id: number): Promise<{ ok: boolean }> {
  return requestJson(`/api/hymns/${id}`, { method: "DELETE" });
}
