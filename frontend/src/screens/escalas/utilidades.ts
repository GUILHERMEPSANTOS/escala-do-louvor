import type { AppState } from "@/shared/types/types";

export function pickDefaultDate(
  escalas: AppState["escalas"],
  current: string | null,
): string | null {
  if (current !== null && escalas.some((plan) => plan.date === current)) {
    return current;
  }
  const sorted = [...escalas].sort((a, b) => a.date.localeCompare(b.date));
  return sorted[0]?.date ?? null;
}
