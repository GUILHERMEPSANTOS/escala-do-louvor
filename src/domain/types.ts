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

export interface ScheduleInput {
  hymns: Hymn[];
  musicians: Musician[];
  /** Domingos já existentes. Confirmados são preservados ao remontar. */
  existingPlans: SundayPlan[];
  /** Datas ISO em que a pessoa não pode tocar/cantar. */
  unavailable: ReadonlyMap<number, ReadonlySet<string>>;
}
