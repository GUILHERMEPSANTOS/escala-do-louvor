import type { Mode } from "./tipos";

export const MODES: { value: Mode; rotulo: string; hint: string }[] = [
  { value: "quarter", rotulo: "Trimestre", hint: "13 domingos seguidos" },
  { value: "mes", rotulo: "Mês", hint: "domingos restantes do mês" },
  { value: "date", rotulo: "Um domingo", hint: "uma data específica" },
];
