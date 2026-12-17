import type { Hymn, Musician, SundayPlan } from "@/domain/types";
import { INSTRUMENTS } from "@/domain/types";

const MONTH_NAMES = [
  "janeiro", "fevereiro", "março", "abril", "maio", "junho",
  "julho", "agosto", "setembro", "outubro", "novembro", "dezembro",
];

export function monthName(month: number): string {
  return MONTH_NAMES[month - 1] ?? "";
}

export function formatDate(iso: string): string {
  const [year = "", month = "", day = ""] = iso.split("-");
  return `${day}/${month}/${year}`;
}

export function hymnTitle(hymns: Hymn[], id: number): string {
  return hymns.find((hymn) => hymn.id === id)?.title ?? "Hino removido";
}

export function hymnKeyLabel(hymn: Hymn | undefined): string {
  if (hymn === undefined) return "";
  return hymn.musicalKey !== "" ? `tom ${hymn.musicalKey}` : "tom a definir";
}

export function musicianName(musicians: Musician[], id: number | undefined): string {
  if (id === undefined) return "—";
  return musicians.find((musician) => musician.id === id)?.name ?? "—";
}

/** Resumo em texto pronto para copiar e enviar à equipe. */
export function planSummary(
  plan: SundayPlan,
  hymns: Hymn[],
  musicians: Musician[],
): string {
  const lines: string[] = [
    `Escala de domingo — ${formatDate(plan.date)}`,
    "",
    "Hinos:",
    ...plan.hymnIds.map((id, index) => {
      const hymn = hymns.find((item) => item.id === id);
      return `${index + 1}. ${hymn?.title ?? ""} (${hymnKeyLabel(hymn)})`;
    }),
    "",
    "Equipe:",
    ...INSTRUMENTS.map(
      (instrument) =>
        `- ${instrument}: ${musicianName(musicians, plan.assignments[instrument])}`,
    ),
  ];
  if (plan.leaderWords !== "") {
    lines.push("", `Palavra do líder: ${plan.leaderWords}`);
  }
  return lines.join("\n");
}
