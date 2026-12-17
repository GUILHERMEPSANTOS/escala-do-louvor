/**
 * Tipos do contrato HTTP com a API (.NET).
 *
 * Estes tipos espelham o JSON camelCase devolvido pelo backend e são
 * tudo o que a interface precisa conhecer: as regras de negócio
 * (montagem de escala, assistente, exportação) vivem no backend.
 */

export type Instrument =
  | "Violão"
  | "Teclado"
  | "Baixo"
  | "Bateria"
  | "Guitarra"
  | "Voz";

export const INSTRUMENTS: readonly Instrument[] = [
  "Violão",
  "Teclado",
  "Baixo",
  "Bateria",
  "Guitarra",
  "Voz",
];

export interface Hymn {
  id: number;
  title: string;
  /** Tom que a equipe canta. Vazio significa "a definir". */
  musicalKey: string;
  /** Tom da gravação de referência, apenas informativo. */
  referenceKey: string;
  lyrics: string;
  keywords: string[];
  timesUsed: number;
  lastUsedDate: string | null;
}

export interface Musician {
  id: number;
  name: string;
  instruments: Instrument[];
  timesScheduled: number;
  lastScheduledDate: string | null;
}

export type PlanStatus = "draft" | "confirmed";

export interface SundayPlan {
  /** Data ISO (yyyy-mm-dd), sempre um domingo. */
  date: string;
  leaderWords: string;
  hymnIds: [number, number];
  assignments: Partial<Record<Instrument, number>>;
  status: PlanStatus;
}

export type ResponseStatus = "can" | "cannot";

/** Resposta do voluntário para um domingo: "Posso" ou "Não posso". */
export interface VolunteerResponse {
  date: string;
  musicianId: number;
  instrument: Instrument;
  status: ResponseStatus;
}

/** Estado completo devolvido por GET /api/state. */
export interface AppState {
  hymns: Hymn[];
  musicians: Musician[];
  plans: SundayPlan[];
  /** musicianId -> datas ISO indisponíveis. */
  unavailable: Record<string, string[]>;
  /** Respostas "Posso"/"Não posso" dos voluntários. */
  responses: VolunteerResponse[];
}

export type ProblemKind =
  | "unavailable-scheduled"
  | "declined-scheduled"
  | "double-instrument"
  | "empty-instrument"
  | "hymn-missing-key"
  | "hymn-repeated"
  | "musician-overloaded"
  | "unconfirmed-soon";

export interface ProblemFix {
  kind: "substitute" | "confirm-plan";
  date: string;
  instrument?: Instrument;
  musicianId?: number;
  label: string;
}

/** Problema detectado pelo assistente, com conserto em um toque quando há. */
export interface Problem {
  kind: ProblemKind;
  date: string | null;
  title: string;
  detail: string;
  fix: ProblemFix | null;
}
