import { INSTRUMENTS, type Instrument } from "@/domain/types";

/** Erro de validação/negócio com status HTTP, sem expor detalhes internos. */
export class ApiError extends Error {
  readonly status: number;

  constructor(status: number, message: string) {
    super(message);
    this.status = status;
  }
}

export function badRequest(message: string): ApiError {
  return new ApiError(400, message);
}

export function notFound(message: string): ApiError {
  return new ApiError(404, message);
}

export function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}

export function requireString(
  body: Record<string, unknown>,
  field: string,
  maxLength = 200,
): string {
  const value = body[field];
  if (typeof value !== "string" || value.trim() === "") {
    throw badRequest(`O campo "${field}" é obrigatório.`);
  }
  if (value.length > maxLength) {
    throw badRequest(`O campo "${field}" excede ${maxLength} caracteres.`);
  }
  return value.trim();
}

export function optionalString(
  body: Record<string, unknown>,
  field: string,
  maxLength = 20000,
): string {
  const value = body[field];
  if (value === undefined) return "";
  if (typeof value !== "string") {
    throw badRequest(`O campo "${field}" deve ser texto.`);
  }
  if (value.length > maxLength) {
    throw badRequest(`O campo "${field}" excede ${maxLength} caracteres.`);
  }
  return value;
}

export function stringArray(
  body: Record<string, unknown>,
  field: string,
  maxItems = 50,
): string[] {
  const value = body[field];
  if (value === undefined) return [];
  if (!Array.isArray(value) || value.length > maxItems) {
    throw badRequest(`O campo "${field}" deve ser uma lista de textos.`);
  }
  const items: string[] = [];
  for (const item of value) {
    if (typeof item !== "string" || item.trim() === "") {
      throw badRequest(`O campo "${field}" deve conter apenas textos válidos.`);
    }
    items.push(item.trim());
  }
  return items;
}

export function instrumentArray(
  body: Record<string, unknown>,
  field: string,
): Instrument[] {
  const values = stringArray(body, field, INSTRUMENTS.length);
  const instruments: Instrument[] = [];
  for (const value of values) {
    const instrument = INSTRUMENTS.find((item) => item === value);
    if (instrument === undefined) {
      throw badRequest(`Função inválida: "${value}".`);
    }
    if (!instruments.includes(instrument)) instruments.push(instrument);
  }
  if (instruments.length === 0) {
    throw badRequest("Informe pelo menos uma função (instrumento ou voz).");
  }
  return instruments;
}

const ISO_DATE = /^\d{4}-\d{2}-\d{2}$/;

export function requireIsoDate(value: unknown, field: string): string {
  if (typeof value !== "string" || !ISO_DATE.test(value)) {
    throw badRequest(`O campo "${field}" deve ser uma data no formato AAAA-MM-DD.`);
  }
  const parsed = new Date(`${value}T00:00:00Z`);
  if (Number.isNaN(parsed.getTime())) {
    throw badRequest(`O campo "${field}" não é uma data válida.`);
  }
  return value;
}

export function todayIso(): string {
  const now = new Date();
  const month = String(now.getMonth() + 1).padStart(2, "0");
  const day = String(now.getDate()).padStart(2, "0");
  return `${now.getFullYear()}-${month}-${day}`;
}
