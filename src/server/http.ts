import { NextResponse } from "next/server";
import { ApiError, badRequest, isRecord } from "./validation";

/** Lê o corpo JSON da requisição com validação mínima de formato. */
export async function readJsonBody(
  request: Request,
): Promise<Record<string, unknown>> {
  let parsed: unknown;
  try {
    parsed = await request.json();
  } catch {
    throw badRequest("O corpo da requisição deve ser JSON válido.");
  }
  if (!isRecord(parsed)) {
    throw badRequest("O corpo da requisição deve ser um objeto JSON.");
  }
  return parsed;
}

/** Resposta de erro estruturada; nunca expõe stack trace nem dados sensíveis. */
export function errorResponse(error: unknown): NextResponse {
  if (error instanceof ApiError) {
    return NextResponse.json(
      { error: { message: error.message, status: error.status } },
      { status: error.status },
    );
  }
  console.error(
    JSON.stringify({
      level: "error",
      message: "Erro interno na API",
      detail: error instanceof Error ? error.message : "desconhecido",
    }),
  );
  return NextResponse.json(
    { error: { message: "Erro interno. Tente novamente.", status: 500 } },
    { status: 500 },
  );
}
