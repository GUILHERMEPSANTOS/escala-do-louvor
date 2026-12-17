import type { GeneratePayload, SundayPlan } from "@/shared/types/types";

export type { GeneratePayload, SundayPlan };

export interface GerarEscalasResponse {
  escalas: SundayPlan[];
}

export interface ExplicarEscalaResponse {
  linhas: string[];
}
