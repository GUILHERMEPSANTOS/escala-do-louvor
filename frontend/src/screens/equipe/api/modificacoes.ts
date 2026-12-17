import { requestJson } from "@/shared/lib/http";
import type { AppState, CriarMusicoPayload, Musician } from "./tipos";

export function criarMusico(payload: CriarMusicoPayload): Promise<Musician> {
  return requestJson("/api/musicians", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export function removerMusico(id: number): Promise<{ ok: boolean }> {
  return requestJson(`/api/musicians/${id}`, { method: "DELETE" });
}

export function definirIndisponiveis(
  musicoId: number,
  datas: string[],
): Promise<AppState> {
  return requestJson("/api/unavailable", {
    method: "PUT",
    body: JSON.stringify({ musicoId, datas }),
  });
}
