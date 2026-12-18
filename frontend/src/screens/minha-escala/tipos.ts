import type {
  Hymn,
  Instrument,
  Musician,
  ResponseStatus,
  SundayPlan,
} from "@/shared/types/types";

export interface SuggestionState {
  date: string;
  instrumento: Instrument;
  substitute: Musician;
}

export interface CartaoMeuDomingoProps {
  plan: SundayPlan;
  instrumento: Instrument;
  hinos: Hymn[];
  response: ResponseStatus | null;
  sugestao: SuggestionState | null;
  busy: boolean;
  onResponder: (
    date: string,
    instrumento: Instrument,
    status: ResponseStatus,
  ) => Promise<void>;
  onSubstituir: (payload: {
    date: string;
    instrumento: Instrument;
    musicoId: number;
  }) => Promise<unknown>;
}
