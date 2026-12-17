import { requestJson } from "@/shared/lib/http";
import type {
  AplicarSubstitutoPayload,
  RegistrarRespostaPayload,
  ResponseResult,
  SundayPlan,
} from "./tipos";

export function registrarResposta(
  payload: RegistrarRespostaPayload,
): Promise<ResponseResult> {
  return requestJson("/api/responses", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}

export function aplicarSubstituto(
  payload: AplicarSubstitutoPayload,
): Promise<SundayPlan> {
  return requestJson("/api/substitute", {
    method: "POST",
    body: JSON.stringify(payload),
  });
}
