import type { Hymn, Musician, SundayPlan } from "@/shared/types/types";
import { INSTRUMENTS } from "@/shared/types/types";

const MONTH_NAMES = [
  "janeiro", "fevereiro", "março", "abril", "maio", "junho",
  "julho", "agosto", "setembro", "outubro", "novembro", "dezembro",
];

export function monthName(mes: number): string {
  return MONTH_NAMES[mes - 1] ?? "";
}

export function formatDate(iso: string): string {
  const [ano = "", mes = "", day = ""] = iso.split("-");
  return `${day}/${mes}/${ano}`;
}

export function hymnTitle(hinos: Hymn[], id: number): string {
  return hinos.find((hymn) => hymn.id === id)?.titulo ?? "Hino removido";
}

export function hymnKeyLabel(hymn: Hymn | undefined): string {
  if (hymn === undefined) return "";
  return hymn.tomMusical !== "" ? `tom ${hymn.tomMusical}` : "tom a definir";
}

export function musicianName(musicos: Musician[], id: number | undefined): string {
  if (id === undefined) return "—";
  return musicos.find((musician) => musician.id === id)?.name ?? "—";
}

/** Resumo em texto pronto para copiar e enviar à equipe. */
export function planSummary(
  plan: SundayPlan,
  hinos: Hymn[],
  musicos: Musician[],
): string {
  const linhas: string[] = [
    `Escala de domingo — ${formatDate(plan.date)}`,
    "",
    "Hinos:",
    ...plan.hinosIds.map((id, index) => {
      const hymn = hinos.find((item) => item.id === id);
      return `${index + 1}. ${hymn?.titulo ?? ""} (${hymnKeyLabel(hymn)})`;
    }),
    "",
    "Equipe:",
    ...INSTRUMENTS.map(
      (instrumento) =>
        `- ${instrumento}: ${musicianName(musicos, plan.alocacoes[instrumento])}`,
    ),
  ];
  if (plan.palavraDoLider !== "") {
    linhas.push("", `Palavra do líder: ${plan.palavraDoLider}`);
  }
  return linhas.join("\n");
}
