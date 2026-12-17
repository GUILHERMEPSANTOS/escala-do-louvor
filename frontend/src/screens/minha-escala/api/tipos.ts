import type {
  Instrument,
  ResponseResult,
  ResponseStatus,
  SundayPlan,
} from "@/shared/types/types";

export type { Instrument, ResponseResult, ResponseStatus, SundayPlan };

export interface RegistrarRespostaPayload {
  date: string;
  musicoId: number;
  instrumento: Instrument;
  status: ResponseStatus;
}

export interface AplicarSubstitutoPayload {
  date: string;
  instrumento: Instrument;
  musicoId: number;
}
