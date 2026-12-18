import type { Problem } from "@/shared/types/types";

export type { Problem };

export interface ProblemasResponse {
  problemas: Problem[];
}

export interface WhatsAppResponse {
  text: string;
}
