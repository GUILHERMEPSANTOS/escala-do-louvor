import { INSTRUMENTS, type SundayPlan } from "@/shared/types/types";
import type { AjusteDomingoFormValues } from "./esquemas";

export function buildAjusteFormValues(
  target: SundayPlan,
): AjusteDomingoFormValues {
  return {
    firstHymn: target.hinosIds[0],
    secondHymn: target.hinosIds[1],
    alocacoes: Object.fromEntries(
      INSTRUMENTS.map((instrumento) => [
        instrumento,
        String(target.alocacoes[instrumento] ?? ""),
      ]),
    ),
  };
}
