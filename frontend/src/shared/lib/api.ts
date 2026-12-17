import type {
  AppState,
  GeneratePayload,
  Hymn,
  Instrument,
  Musician,
  Problem,
  ResponseResult,
  ResponseStatus,
  SundayPlan,
} from "@/shared/types/types";

export type { AppState, GeneratePayload, ResponseResult };

function asRecord(value: unknown): Record<string, unknown> | null {
  return typeof value === "object" && value !== null
    ? (value as Record<string, unknown>)
    : null;
}

function asText(value: unknown): string {
  return typeof value === "string" ? value.trim() : "";
}

/**
 * Extrai a mensagem amigável de um erro da API.
 *
 * O backend responde erros como ProblemDetails (RFC 7807) com as
 * extensões `code` e `message`; `detalhe` é o campo padrão equivalente.
 * O formato antigo `{ error: { message } }` e o dicionário `errors`
 * de validação também são aceitos, para a interface nunca mostrar
 * um título genérico do framework no lugar da mensagem em português.
 */
export function extractProblemMessage(data: unknown): string {
  const problem = asRecord(data);
  if (problem === null) return "";

  const direct = asText(problem.message) || asText(problem.detail);
  if (direct !== "") return direct;

  const legacy = asRecord(problem.error);
  const legacyMessage = legacy === null ? "" : asText(legacy.message);
  if (legacyMessage !== "") return legacyMessage;

  const errors = asRecord(problem.errors);
  if (errors !== null) {
    for (const messages of Object.values(errors)) {
      if (Array.isArray(messages)) {
        const first = asText(messages[0]);
        if (first !== "") return first;
      }
    }
  }
  return "";
}

async function requestJson<T>(url: string, init?: RequestInit): Promise<T> {
  const response = await fetch(url, {
    headers: { "Content-Type": "application/json" },
    ...init,
  });
  const data: unknown = await response.json().catch(() => null);
  if (!response.ok) {
    const message = extractProblemMessage(data);
    throw new Error(message !== "" ? message : "Algo deu errado. Tente novamente.");
  }
  return data as T;
}

export function fetchState(): Promise<AppState> {
  return requestJson<AppState>("/api/state");
}

export function generatePlans(
  payload: GeneratePayload,
): Promise<{ escalas: SundayPlan[] }> {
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
  payload: Omit<Hymn, "id" | "vezesUsado" | "ultimaDataUso">,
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
  payload: Pick<Musician, "name" | "instrumentos">,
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
  musicoId: number,
  datas: string[],
): Promise<AppState> {
  return requestJson("/api/unavailable", {
    method: "PUT",
    body: JSON.stringify({ musicoId, datas }),
  });
}

export function setResponse(payload: {
  date: string;
  musicoId: number;
  instrumento: Instrument;
  status: ResponseStatus;
}): Promise<ResponseResult> {
  return requestJson("/api/responses", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export function applySubstitute(payload: {
  date: string;
  instrumento: Instrument;
  musicoId: number;
}): Promise<SundayPlan> {
  return requestJson("/api/substitute", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export function assistantProblems(): Promise<{ problemas: Problem[] }> {
  return requestJson("/api/assistant", {
    method: "POST",
    body: JSON.stringify({ kind: "problems" }),
  });
}

export function assistantExplain(date: string): Promise<{ linhas: string[] }> {
  return requestJson("/api/assistant", {
    method: "POST",
    body: JSON.stringify({ kind: "explain", date }),
  });
}

export function assistantAsk(pergunta: string): Promise<{ resposta: string }> {
  return requestJson("/api/assistant", {
    method: "POST",
    body: JSON.stringify({ kind: "ask", pergunta }),
  });
}

export function assistantWhatsApp(date: string): Promise<{ text: string }> {
  return requestJson("/api/assistant", {
    method: "POST",
    body: JSON.stringify({ kind: "whatsapp", date }),
  });
}

/** Baixa o .xlsx do período (ou de todas as escalas, sem datas). */
export async function downloadExcel(datas: string[]): Promise<void> {
  const response = await fetch("/api/export", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ datas }),
  });
  if (!response.ok) {
    const data: unknown = await response.json().catch(() => null);
    const message = extractProblemMessage(data);
    throw new Error(
      message !== "" ? message : "Não foi possível gerar o arquivo Excel.",
    );
  }
  const blob = await response.blob();
  const url = URL.createObjectURL(blob);
  const link = document.createElement("a");
  link.href = url;
  link.download = "escala-hinos-de-domingo.xlsx";
  link.click();
  URL.revokeObjectURL(url);
}
