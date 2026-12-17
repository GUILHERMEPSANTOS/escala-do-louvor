import * as XLSX from "xlsx";
import {
  generateSchedule,
  sundayOfWeek,
  sundaysOfMonth,
  sundaysOfQuarter,
} from "@/domain/schedule";
import { equipeRows, escalaRows, repertorioRows } from "@/domain/excel";
import {
  askAssistant,
  detectProblems,
  explainPlan,
  suggestSubstitute,
  whatsAppSummary,
  type AssistantContext,
  type Problem,
} from "@/domain/assistant";
import {
  INSTRUMENTS,
  type Hymn,
  type Instrument,
  type Musician,
  type PlanStatus,
  type ResponseStatus,
  type SundayPlan,
  type VolunteerResponse,
} from "@/domain/types";
import { loadState, saveState, type AppState } from "./store";
import {
  badRequest,
  instrumentArray,
  notFound,
  optionalString,
  requireIsoDate,
  requireString,
  stringArray,
  todayIso,
} from "./validation";

/**
 * Camada de aplicação: concentra os casos de uso e delega as regras de
 * escala ao núcleo de domínio (`src/domain`). Os Route Handlers apenas
 * traduzem HTTP para estas funções.
 */

export type GenerateMode = "quarter" | "month" | "date";

export interface GenerateRequest {
  mode: GenerateMode;
  /** Data de referência: primeiro domingo do trimestre ou domingo da data. */
  date?: string;
  year?: number;
  month?: number;
  leaderWords: string;
}

export async function getState(): Promise<AppState> {
  return loadState();
}

// ---------------------------------------------------------------------------
// Contadores derivados dos planos (histórico alimenta o rodízio)
// ---------------------------------------------------------------------------

function recomputeCounters(state: AppState): void {
  for (const hymn of state.hymns) {
    hymn.timesUsed = 0;
    hymn.lastUsedDate = null;
  }
  for (const musician of state.musicians) {
    musician.timesScheduled = 0;
    musician.lastScheduledDate = null;
  }
  const ordered = [...state.plans].sort((a, b) => a.date.localeCompare(b.date));
  for (const plan of ordered) {
    for (const hymnId of plan.hymnIds) {
      const hymn = state.hymns.find((item) => item.id === hymnId);
      if (hymn !== undefined) {
        hymn.timesUsed += 1;
        hymn.lastUsedDate = plan.date;
      }
    }
    for (const musicianId of Object.values(plan.assignments)) {
      if (musicianId === undefined) continue;
      const musician = state.musicians.find((item) => item.id === musicianId);
      if (musician !== undefined) {
        musician.timesScheduled += 1;
        musician.lastScheduledDate = plan.date;
      }
    }
  }
}

function nextId(items: readonly { id: number }[]): number {
  return items.reduce((max, item) => Math.max(max, item.id), 0) + 1;
}

// ---------------------------------------------------------------------------
// Hinos
// ---------------------------------------------------------------------------

export async function createHymn(
  body: Record<string, unknown>,
): Promise<Hymn> {
  const state = await loadState();
  const hymn: Hymn = {
    id: nextId(state.hymns),
    title: requireString(body, "title", 160),
    musicalKey: optionalString(body, "musicalKey", 20),
    referenceKey: optionalString(body, "referenceKey", 20),
    lyrics: optionalString(body, "lyrics"),
    keywords: stringArray(body, "keywords"),
    timesUsed: 0,
    lastUsedDate: null,
  };
  state.hymns.push(hymn);
  await saveState(state);
  return hymn;
}

export async function updateHymn(
  id: number,
  body: Record<string, unknown>,
): Promise<Hymn> {
  const state = await loadState();
  const hymn = state.hymns.find((item) => item.id === id);
  if (hymn === undefined) throw notFound("Hino não encontrado.");
  hymn.title = requireString(body, "title", 160);
  hymn.musicalKey = optionalString(body, "musicalKey", 20);
  hymn.referenceKey = optionalString(body, "referenceKey", 20);
  hymn.lyrics = optionalString(body, "lyrics");
  hymn.keywords = stringArray(body, "keywords");
  await saveState(state);
  return hymn;
}

export async function deleteHymn(id: number): Promise<void> {
  const state = await loadState();
  const index = state.hymns.findIndex((item) => item.id === id);
  if (index < 0) throw notFound("Hino não encontrado.");
  if (state.hymns.length <= 2) {
    throw badRequest("O repertório precisa de pelo menos 2 hinos.");
  }
  if (state.plans.some((plan) => plan.hymnIds.includes(id))) {
    throw badRequest(
      "Este hino já está em alguma escala. Ajuste as escalas antes de removê-lo.",
    );
  }
  state.hymns.splice(index, 1);
  await saveState(state);
}

// ---------------------------------------------------------------------------
// Músicos e cantores
// ---------------------------------------------------------------------------

export async function createMusician(
  body: Record<string, unknown>,
): Promise<Musician> {
  const state = await loadState();
  const musician: Musician = {
    id: nextId(state.musicians),
    name: requireString(body, "name", 120),
    instruments: instrumentArray(body, "instruments"),
    timesScheduled: 0,
    lastScheduledDate: null,
  };
  state.musicians.push(musician);
  await saveState(state);
  return musician;
}

export async function updateMusician(
  id: number,
  body: Record<string, unknown>,
): Promise<Musician> {
  const state = await loadState();
  const musician = state.musicians.find((item) => item.id === id);
  if (musician === undefined) throw notFound("Músico não encontrado.");
  musician.name = requireString(body, "name", 120);
  musician.instruments = instrumentArray(body, "instruments");
  await saveState(state);
  return musician;
}

export async function deleteMusician(id: number): Promise<void> {
  const state = await loadState();
  const index = state.musicians.findIndex((item) => item.id === id);
  if (index < 0) throw notFound("Músico não encontrado.");
  state.musicians.splice(index, 1);
  for (const plan of state.plans) {
    for (const instrument of INSTRUMENTS) {
      if (plan.assignments[instrument] === id) {
        delete plan.assignments[instrument];
      }
    }
  }
  delete state.unavailable[String(id)];
  recomputeCounters(state);
  await saveState(state);
}

export async function setUnavailable(
  body: Record<string, unknown>,
): Promise<AppState> {
  const state = await loadState();
  const musicianId = body["musicianId"];
  if (typeof musicianId !== "number" || !Number.isInteger(musicianId)) {
    throw badRequest('O campo "musicianId" deve ser um número inteiro.');
  }
  if (!state.musicians.some((item) => item.id === musicianId)) {
    throw notFound("Músico não encontrado.");
  }
  const dates = stringArray(body, "dates").map((date) =>
    requireIsoDate(date, "dates"),
  );
  state.unavailable[String(musicianId)] = [...new Set(dates)].sort();
  await saveState(state);
  return state;
}

// ---------------------------------------------------------------------------
// Geração de escalas
// ---------------------------------------------------------------------------

function sundaysFor(request: GenerateRequest): string[] {
  if (request.mode === "quarter") {
    return sundaysOfQuarter(requireIsoDate(request.date, "date"));
  }
  if (request.mode === "date") {
    return [sundayOfWeek(requireIsoDate(request.date, "date"))];
  }
  const { year, month } = request;
  if (
    typeof year !== "number" ||
    typeof month !== "number" ||
    month < 1 ||
    month > 12
  ) {
    throw badRequest('Informe "year" e "month" (1 a 12) para gerar por mês.');
  }
  return sundaysOfMonth(year, month, todayIso());
}

export function parseGenerateRequest(
  body: Record<string, unknown>,
): GenerateRequest {
  const mode = body["mode"];
  if (mode !== "quarter" && mode !== "month" && mode !== "date") {
    throw badRequest('O campo "mode" deve ser "quarter", "month" ou "date".');
  }
  const request: GenerateRequest = {
    mode,
    leaderWords: optionalString(body, "leaderWords", 200),
  };
  if (body["date"] !== undefined) request.date = requireIsoDate(body["date"], "date");
  if (typeof body["year"] === "number") request.year = body["year"];
  if (typeof body["month"] === "number") request.month = body["month"];
  return request;
}

export async function generatePlans(
  request: GenerateRequest,
): Promise<SundayPlan[]> {
  const state = await loadState();
  const sundays = sundaysFor(request);
  if (sundays.length === 0) {
    throw badRequest("Não há domingos restantes neste período.");
  }
  const targetDates = new Set(sundays);

  // Contadores de partida: histórico fora do período gerado. Os domingos
  // confirmados dentro do período são registrados pelo próprio núcleo.
  const hymns = state.hymns.map((hymn) => ({ ...hymn, timesUsed: 0, lastUsedDate: null as string | null }));
  const musicians = state.musicians.map((musician) => ({
    ...musician,
    timesScheduled: 0,
    lastScheduledDate: null as string | null,
  }));
  const history: AppState = {
    hymns,
    musicians,
    plans: state.plans.filter((plan) => !targetDates.has(plan.date)),
    unavailable: state.unavailable,
    responses: state.responses,
  };
  recomputeCounters(history);

  const unavailable = new Map<number, ReadonlySet<string>>(
    Object.entries(state.unavailable).map(([id, dates]) => [
      Number(id),
      new Set(dates),
    ]),
  );

  const generated = generateSchedule(
    {
      hymns: history.hymns,
      musicians: history.musicians,
      existingPlans: state.plans,
      unavailable,
    },
    sundays,
    request.leaderWords,
  );

  state.plans = [
    ...state.plans.filter((plan) => !targetDates.has(plan.date)),
    ...generated,
  ].sort((a, b) => a.date.localeCompare(b.date));
  recomputeCounters(state);
  await saveState(state);
  return generated;
}

// ---------------------------------------------------------------------------
// Ajuste manual de um domingo
// ---------------------------------------------------------------------------

function validateHymnIds(state: AppState, value: unknown): [number, number] {
  if (!Array.isArray(value) || value.length !== 2) {
    throw badRequest('O campo "hymnIds" deve ter exatamente 2 hinos.');
  }
  const [first, second] = value;
  if (typeof first !== "number" || typeof second !== "number" || first === second) {
    throw badRequest("Escolha 2 hinos diferentes para o domingo.");
  }
  for (const id of [first, second]) {
    if (!state.hymns.some((hymn) => hymn.id === id)) {
      throw badRequest(`Hino ${id} não existe no repertório.`);
    }
  }
  return [first, second];
}

function validateAssignments(
  state: AppState,
  value: unknown,
): Partial<Record<Instrument, number>> {
  if (typeof value !== "object" || value === null || Array.isArray(value)) {
    throw badRequest('O campo "assignments" deve ser um objeto de funções.');
  }
  const assignments: Partial<Record<Instrument, number>> = {};
  const used = new Set<number>();
  for (const instrument of INSTRUMENTS) {
    const musicianId = (value as Record<string, unknown>)[instrument];
    if (musicianId === undefined || musicianId === null) continue;
    if (typeof musicianId !== "number") {
      throw badRequest(`A função "${instrument}" deve ter um músico válido.`);
    }
    const musician = state.musicians.find((item) => item.id === musicianId);
    if (musician === undefined) {
      throw badRequest(`Músico ${musicianId} não encontrado.`);
    }
    if (!musician.instruments.includes(instrument)) {
      throw badRequest(`${musician.name} não toca/canta "${instrument}".`);
    }
    if (used.has(musicianId)) {
      throw badRequest("A mesma pessoa não pode ocupar duas funções no mesmo domingo.");
    }
    used.add(musicianId);
    assignments[instrument] = musicianId;
  }
  return assignments;
}

export async function updatePlan(
  date: string,
  body: Record<string, unknown>,
): Promise<SundayPlan> {
  const state = await loadState();
  const sunday = sundayOfWeek(requireIsoDate(date, "date"));
  const plan = state.plans.find((item) => item.date === sunday);
  if (plan === undefined) throw notFound("Domingo não encontrado na escala.");

  if (body["hymnIds"] !== undefined) {
    plan.hymnIds = validateHymnIds(state, body["hymnIds"]);
  }
  if (body["assignments"] !== undefined) {
    plan.assignments = validateAssignments(state, body["assignments"]);
  }
  if (body["leaderWords"] !== undefined) {
    plan.leaderWords = optionalString(body, "leaderWords", 200);
  }
  if (body["status"] !== undefined) {
    if (body["status"] !== "draft" && body["status"] !== "confirmed") {
      throw badRequest('O campo "status" deve ser "draft" ou "confirmed".');
    }
    plan.status = body["status"] as PlanStatus;
  }
  recomputeCounters(state);
  await saveState(state);
  return plan;
}

// ---------------------------------------------------------------------------
// Respostas dos voluntários e assistente
// ---------------------------------------------------------------------------

function assistantContext(state: AppState): AssistantContext {
  return {
    hymns: state.hymns,
    musicians: state.musicians,
    plans: state.plans,
    unavailable: new Map(
      Object.entries(state.unavailable).map(([id, dates]) => [
        Number(id),
        new Set(dates),
      ]),
    ),
    responses: state.responses,
    today: todayIso(),
  };
}

export interface ResponseResult {
  response: VolunteerResponse;
  /** Substituto sugerido quando a resposta é "Não posso". */
  suggestion: Musician | null;
}

export async function setResponse(
  body: Record<string, unknown>,
): Promise<ResponseResult> {
  const state = await loadState();
  const date = sundayOfWeek(requireIsoDate(body["date"], "date"));
  const musicianId = body["musicianId"];
  if (typeof musicianId !== "number" || !Number.isInteger(musicianId)) {
    throw badRequest('O campo "musicianId" deve ser um número inteiro.');
  }
  const musician = state.musicians.find((item) => item.id === musicianId);
  if (musician === undefined) throw notFound("Músico não encontrado.");
  const instrument = body["instrument"];
  if (
    typeof instrument !== "string" ||
    !INSTRUMENTS.includes(instrument as Instrument)
  ) {
    throw badRequest('O campo "instrument" deve ser uma função válida.');
  }
  const status = body["status"];
  if (status !== "can" && status !== "cannot") {
    throw badRequest('O campo "status" deve ser "can" ou "cannot".');
  }
  const plan = state.plans.find((item) => item.date === date);
  if (plan === undefined) throw notFound("Domingo não encontrado na escala.");
  if (plan.assignments[instrument as Instrument] !== musicianId) {
    throw badRequest(`${musician.name} não está escalado em ${instrument} neste domingo.`);
  }

  const response: VolunteerResponse = {
    date,
    musicianId,
    instrument: instrument as Instrument,
    status: status as ResponseStatus,
  };
  state.responses = state.responses.filter(
    (item) =>
      !(
        item.date === date &&
        item.musicianId === musicianId &&
        item.instrument === instrument
      ),
  );
  state.responses.push(response);
  await saveState(state);

  const suggestion =
    status === "cannot"
      ? suggestSubstitute(
          assistantContext(state),
          date,
          instrument as Instrument,
        )
      : null;
  return { response, suggestion };
}

/** Aplica a troca de substituto sugerida pelo assistente. */
export async function applySubstitute(
  body: Record<string, unknown>,
): Promise<SundayPlan> {
  const state = await loadState();
  const date = sundayOfWeek(requireIsoDate(body["date"], "date"));
  const instrument = body["instrument"];
  if (
    typeof instrument !== "string" ||
    !INSTRUMENTS.includes(instrument as Instrument)
  ) {
    throw badRequest('O campo "instrument" deve ser uma função válida.');
  }
  const musicianId = body["musicianId"];
  if (typeof musicianId !== "number" || !Number.isInteger(musicianId)) {
    throw badRequest('O campo "musicianId" deve ser um número inteiro.');
  }
  const plan = state.plans.find((item) => item.date === date);
  if (plan === undefined) throw notFound("Domingo não encontrado na escala.");
  const assignments = validateAssignments(state, {
    ...plan.assignments,
    [instrument]: musicianId,
  });
  plan.assignments = assignments;
  recomputeCounters(state);
  await saveState(state);
  return plan;
}

export async function assistantProblems(): Promise<Problem[]> {
  const state = await loadState();
  return detectProblems(assistantContext(state));
}

export async function assistantExplain(date: string): Promise<string[]> {
  const state = await loadState();
  return explainPlan(
    assistantContext(state),
    sundayOfWeek(requireIsoDate(date, "date")),
  );
}

export async function assistantAsk(question: string): Promise<string> {
  const state = await loadState();
  return askAssistant(assistantContext(state), question);
}

export async function assistantWhatsApp(date: string): Promise<string> {
  const state = await loadState();
  return whatsAppSummary(
    assistantContext(state),
    sundayOfWeek(requireIsoDate(date, "date")),
  );
}

// ---------------------------------------------------------------------------
// Exportação em Excel (.xlsx)
// ---------------------------------------------------------------------------

export async function exportWorkbook(dates?: string[]): Promise<Buffer> {
  const state = await loadState();
  const plans =
    dates === undefined || dates.length === 0
      ? [...state.plans].sort((a, b) => a.date.localeCompare(b.date))
      : state.plans
          .filter((plan) => dates.includes(plan.date))
          .sort((a, b) => a.date.localeCompare(b.date));

  const workbook = XLSX.utils.book_new();
  XLSX.utils.book_append_sheet(
    workbook,
    XLSX.utils.aoa_to_sheet(escalaRows(plans, state.hymns, state.musicians)),
    "Escala",
  );
  XLSX.utils.book_append_sheet(
    workbook,
    XLSX.utils.aoa_to_sheet(repertorioRows(state.hymns)),
    "Repertório",
  );
  XLSX.utils.book_append_sheet(
    workbook,
    XLSX.utils.aoa_to_sheet(equipeRows(state.musicians)),
    "Equipe",
  );
  const buffer: unknown = XLSX.write(workbook, {
    type: "buffer",
    bookType: "xlsx",
  });
  if (!Buffer.isBuffer(buffer)) {
    throw new Error("Falha ao gerar o arquivo Excel.");
  }
  return buffer;
}
