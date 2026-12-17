import type { AppState } from "@/shared/types/types";

function asRecord(value: unknown): Record<string, unknown> | null {
  return typeof value === "object" && value !== null
    ? (value as Record<string, unknown>)
    : null;
}

function asText(value: unknown): string {
  return typeof value === "string" ? value.trim() : "";
}

/**
 * Extrai a mensagem amigável de um erro da API (ProblemDetails RFC 7807,
 * formato legado `{ error: { message } }` ou dicionário `errors`).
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

export async function requestJson<T>(url: string, init?: RequestInit): Promise<T> {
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
