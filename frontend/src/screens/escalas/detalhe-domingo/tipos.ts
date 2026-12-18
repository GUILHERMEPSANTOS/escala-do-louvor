import type { Hymn, Musician, SundayPlan } from "@/shared/types/types";
import type { AjusteDomingoFormValues } from "./esquemas";

export interface DetalheDomingoProps {
  plano: SundayPlan;
}

export interface FormularioAjusteDomingoProps {
  plano: SundayPlan;
  hinos: readonly Hymn[];
  musicos: readonly Musician[];
  busy: boolean;
  onSalvar: (values: AjusteDomingoFormValues) => Promise<void>;
}
