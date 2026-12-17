import type { Instrument, Musician } from "@/shared/types/types";

export interface SuggestionState {
  date: string;
  instrumento: Instrument;
  substitute: Musician;
}
