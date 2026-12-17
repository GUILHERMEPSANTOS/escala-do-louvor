import {
  INSTRUMENTS,
  type Hymn,
  type Musician,
  type SundayPlan,
} from "./types";

export type Row = string[];

function hymnLabel(hymn: Hymn | undefined): string {
  if (hymn === undefined) return "";
  const key = hymn.musicalKey !== "" ? hymn.musicalKey : "a definir";
  return `${hymn.title} (tom ${key})`;
}

/** Aba Escala: um domingo por linha. */
export function escalaRows(
  plans: SundayPlan[],
  hymns: Hymn[],
  musicians: Musician[],
): Row[] {
  const hymnById = new Map(hymns.map((hymn) => [hymn.id, hymn]));
  const musicianById = new Map(
    musicians.map((musician) => [musician.id, musician]),
  );
  const header: Row = [
    "Domingo",
    "Status",
    "Palavra do líder",
    "Hino 1",
    "Hino 2",
    ...INSTRUMENTS,
  ];
  const rows = plans.map((plan) => [
    plan.date,
    plan.status === "confirmed" ? "Confirmada" : "Rascunho",
    plan.leaderWords,
    hymnLabel(hymnById.get(plan.hymnIds[0])),
    hymnLabel(hymnById.get(plan.hymnIds[1])),
    ...INSTRUMENTS.map((instrument) => {
      const musicianId = plan.assignments[instrument];
      return musicianId === undefined
        ? ""
        : (musicianById.get(musicianId)?.name ?? "");
    }),
  ]);
  return [header, ...rows];
}

/** Aba Repertório: hinos, tons e palavras-chave. */
export function repertorioRows(hymns: Hymn[]): Row[] {
  const header: Row = [
    "Hino",
    "Tom da equipe",
    "Tom de referência",
    "Palavras-chave",
    "Vezes cantado",
  ];
  const rows = hymns.map((hymn) => [
    hymn.title,
    hymn.musicalKey !== "" ? hymn.musicalKey : "a definir",
    hymn.referenceKey,
    hymn.keywords.join(", "),
    String(hymn.timesUsed),
  ]);
  return [header, ...rows];
}

/** Aba Equipe: músicos e cantores por função. */
export function equipeRows(musicians: Musician[]): Row[] {
  const header: Row = ["Nome", "Funções", "Vezes escalado"];
  const rows = musicians.map((musician) => [
    musician.name,
    musician.instruments.join(", "),
    String(musician.timesScheduled),
  ]);
  return [header, ...rows];
}

/** CSV simples (separador ";"), pronto para abrir no Excel. */
export function toCsv(rows: Row[]): string {
  return rows
    .map((row) =>
      row.map((cell) => `"${cell.replaceAll('"', '""')}"`).join(";"),
    )
    .join("\n");
}
