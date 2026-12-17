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
  titulo: string;
  /** Tom que a equipe canta. Vazio significa "a definir". */
  tomMusical: string;
  /** Tom da gravação de referência, apenas informativo. */
  tomReferencia: string;
  letra: string;
  palavrasChave: string[];
  vezesUsado: number;
  ultimaDataUso: string | null;
}

export interface Musician {
  id: number;
  name: string;
  instrumentos: Instrument[];
  vezesEscalado: number;
  ultimaDataEscalado: string | null;
}

export type PlanStatus = "draft" | "confirmed";

export interface SundayPlan {
  /** Data ISO (yyyy-mm-dd), sempre um domingo. */
  date: string;
  palavraDoLider: string;
  hinosIds: [number, number];
  alocacoes: Partial<Record<Instrument, number>>;
  status: PlanStatus;
}

export type ResponseStatus = "can" | "cannot";

/** Resposta do voluntário para um domingo: "Posso" ou "Não posso". */
export interface VolunteerResponse {
  date: string;
  musicoId: number;
  instrumento: Instrument;
  status: ResponseStatus;
}

/** Estado completo devolvido por GET /api/state. */
export interface AppState {
  hinos: Hymn[];
  musicos: Musician[];
  escalas: SundayPlan[];
  /** musicoId -> datas ISO indisponíveis. */
  indisponiveis: Record<string, string[]>;
  /** Respostas "Posso"/"Não posso" dos voluntários. */
  respostas: VolunteerResponse[];
}

export type ProblemKind =
  | "indisponiveis-scheduled"
  | "declined-scheduled"
  | "double-instrumento"
  | "empty-instrumento"
  | "hymn-missing-key"
  | "hymn-repeated"
  | "musician-overloaded"
  | "unconfirmed-soon";

export interface ProblemFix {
  kind: "substitute" | "confirm-plan";
  date: string;
  instrumento?: Instrument;
  musicoId?: number;
  rotulo: string;
}

/** Problema detectado pelo assistente, com conserto em um toque quando há. */
export interface Problem {
  kind: ProblemKind;
  date: string | null;
  titulo: string;
  detail: string;
  correcao: ProblemFix | null;
}

export type AppTab = "inicio" | "escalas" | "minha" | "hinos" | "equipe" | "ajuda";

export interface GeneratePayload {
  modo: "quarter" | "mes" | "date";
  date?: string;
  ano?: number;
  mes?: number;
  palavraDoLider: string;
}

export interface ResponseResult {
  response: VolunteerResponse;
  sugestao: Musician | null;
}
