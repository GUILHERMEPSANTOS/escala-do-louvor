import { extractProblemMessage, requestJson } from "@/shared/lib/http";
import type { GeneratePayload, GerarEscalasResponse, SundayPlan } from "./tipos";

export function gerarEscalas(payload: GeneratePayload): Promise<GerarEscalasResponse> {
  return requestJson("/api/generate", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export function atualizarEscala(
  date: string,
  patch: Record<string, unknown>,
): Promise<SundayPlan> {
  return requestJson(`/api/plans/${date}`, {
    method: "PATCH",
    body: JSON.stringify(patch),
  });
}

export async function exportarExcel(datas: string[]): Promise<void> {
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
