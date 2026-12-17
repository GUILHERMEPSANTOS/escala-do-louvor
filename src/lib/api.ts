import type {
  Hymn,
  Instrument,
  Musician,
  ResponseStatus,
  SundayPlan,
  VolunteerResponse,
} from "@/domain/types";
import type { Problem } from "@/domain/assistant";
import type { AppState } from "@/server/store";

export type { AppState };

export interface GeneratePayload {
  mode: "quarter" | "month" | "date";
  date?: string;
  year?: number;
  month?: number;
  leaderWords: string;
}

async function requestJson<T>(url: string, init?: RequestInit): Promise<T> {
  const response = await fetch(url, {
    headers: { "Content-Type": "application/json" },
    ...init,
  });
  const data: unknown = await response.json().catch(() => null);
  if (!response.ok) {
    const message =
      typeof data === "object" && data !== null && "error" in data
        ? String((data as { error: { message?: unknown } }).error.message ?? "")
        : "";
    throw new Error(message !== "" ? message : "Algo deu errado. Tente novamente.");
  }
  return data as T;
}

export function fetchState(): Promise<AppState> {
  return requestJson<AppState>("/api/state");
}

export function generatePlans(
  payload: GeneratePayload,
): Promise<{ plans: SundayPlan[] }> {
  return requestJson("/api/generate", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export function updatePlan(
  date: string,
  patch: Record<string, unknown>,
): Promise<SundayPlan> {
  return requestJson(`/api/plans/${date}`, {
    method: "PATCH",
    body: JSON.stringify(patch),
  });
}

export function saveHymn(hymn: Hymn): Promise<Hymn> {
  return requestJson(`/api/hymns/${hymn.id}`, {
    method: "PUT",
    body: JSON.stringify(hymn),
  });
}

export function createHymn(
  payload: Omit<Hymn, "id" | "timesUsed" | "lastUsedDate">,
): Promise<Hymn> {
  return requestJson("/api/hymns", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export function removeHymn(id: number): Promise<{ ok: boolean }> {
  return requestJson(`/api/hymns/${id}`, { method: "DELETE" });
}

export function saveMusician(musician: Musician): Promise<Musician> {
  return requestJson(`/api/musicians/${musician.id}`, {
    method: "PUT",
    body: JSON.stringify(musician),
  });
}

export function createMusician(
  payload: Pick<Musician, "name" | "instruments">,
): Promise<Musician> {
  return requestJson("/api/musicians", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export function removeMusician(id: number): Promise<{ ok: boolean }> {
  return requestJson(`/api/musicians/${id}`, { method: "DELETE" });
}

export function setUnavailable(
  musicianId: number,
  dates: string[],
): Promise<AppState> {
  return requestJson("/api/unavailable", {
    method: "PUT",
    body: JSON.stringify({ musicianId, dates }),
  });
}

export interface ResponseResult {
  response: VolunteerResponse;
  suggestion: Musician | null;
}

export function setResponse(payload: {
  date: string;
  musicianId: number;
  instrument: Instrument;
  status: ResponseStatus;
}): Promise<ResponseResult> {
  return requestJson("/api/responses", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export function applySubstitute(payload: {
  date: string;
  instrument: Instrument;
  musicianId: number;
}): Promise<SundayPlan> {
  return requestJson("/api/substitute", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export function assistantProblems(): Promise<{ problems: Problem[] }> {
  return requestJson("/api/assistant", {
    method: "POST",
    body: JSON.stringify({ kind: "problems" }),
  });
}

export function assistantExplain(date: string): Promise<{ lines: string[] }> {
  return requestJson("/api/assistant", {
    method: "POST",
    body: JSON.stringify({ kind: "explain", date }),
  });
}

export function assistantAsk(question: string): Promise<{ answer: string }> {
  return requestJson("/api/assistant", {
    method: "POST",
    body: JSON.stringify({ kind: "ask", question }),
  });
}

export function assistantWhatsApp(date: string): Promise<{ text: string }> {
  return requestJson("/api/assistant", {
    method: "POST",
    body: JSON.stringify({ kind: "whatsapp", date }),
  });
}

/** Baixa o .xlsx do período (ou de todas as escalas, sem datas). */
export async function downloadExcel(dates: string[]): Promise<void> {
  const response = await fetch("/api/export", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ dates }),
  });
  if (!response.ok) {
    throw new Error("Não foi possível gerar o arquivo Excel.");
  }
  const blob = await response.blob();
  const url = URL.createObjectURL(blob);
  const link = document.createElement("a");
  link.href = url;
  link.download = "escala-hinos-de-domingo.xlsx";
  link.click();
  URL.revokeObjectURL(url);
}
