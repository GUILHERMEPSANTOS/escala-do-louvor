import {
  INSTRUMENTS,
  type Hymn,
  type Instrument,
  type Musician,
  type ScheduleInput,
  type SundayPlan,
} from "./types";

// ---------------------------------------------------------------------------
// Datas
// ---------------------------------------------------------------------------

function toIso(date: Date): string {
  const year = date.getUTCFullYear();
  const month = String(date.getUTCMonth() + 1).padStart(2, "0");
  const day = String(date.getUTCDate()).padStart(2, "0");
  return `${year}-${month}-${day}`;
}

function parseIso(iso: string): Date {
  const [year = 1970, month = 1, day = 1] = iso.split("-").map(Number);
  return new Date(Date.UTC(year, month - 1, day));
}

/** Domingo da semana da data informada (a própria data, se já for domingo). */
export function sundayOfWeek(iso: string): string {
  const date = parseIso(iso);
  date.setUTCDate(date.getUTCDate() - date.getUTCDay());
  return toIso(date);
}

function sundaysBetween(firstIso: string, lastIso: string): string[] {
  const sundays: string[] = [];
  const cursor = parseIso(sundayOfWeek(firstIso));
  if (toIso(cursor) < firstIso) cursor.setUTCDate(cursor.getUTCDate() + 7);
  while (toIso(cursor) <= lastIso) {
    sundays.push(toIso(cursor));
    cursor.setUTCDate(cursor.getUTCDate() + 7);
  }
  return sundays;
}

/** Domingos de um trimestre (13 domingos a partir do primeiro domingo). */
export function sundaysOfQuarter(firstSundayIso: string): string[] {
  const start = parseIso(sundayOfWeek(firstSundayIso));
  const sundays: string[] = [];
  for (let i = 0; i < 13; i++) {
    sundays.push(toIso(start));
    start.setUTCDate(start.getUTCDate() + 7);
  }
  return sundays;
}

/**
 * Domingos de um mês. Para o mês atual, monta só os domingos restantes:
 * nunca cria escala para domingo passado.
 */
export function sundaysOfMonth(
  year: number,
  month: number,
  todayIso: string,
): string[] {
  const first = toIso(new Date(Date.UTC(year, month - 1, 1)));
  const last = toIso(new Date(Date.UTC(year, month, 0)));
  return sundaysBetween(first, last).filter((sunday) => sunday >= todayIso);
}

// ---------------------------------------------------------------------------
// Palavra do líder
// ---------------------------------------------------------------------------

function normalize(text: string): string {
  return text
    .toLowerCase()
    .normalize("NFD")
    .replace(/[̀-ͯ]/g, "");
}

/** Quantas palavras do líder casam com as palavras-chave/letra do hino. */
export function leaderMatchScore(hymn: Hymn, leaderWords: string): number {
  const words = normalize(leaderWords).split(/\s+/).filter(Boolean);
  if (words.length === 0) return 0;
  const haystack = normalize(`${hymn.keywords.join(" ")} ${hymn.lyrics}`);
  return words.filter((word) => haystack.includes(word)).length;
}

// ---------------------------------------------------------------------------
// Escolha dos 2 hinos
// ---------------------------------------------------------------------------

interface HymnUsage {
  timesUsed: number;
  lastUsedDate: string | null;
}

/**
 * Escolhe 2 hinos para um domingo. A pontuação combina:
 * - casamento com a palavra do líder (sobe na frente);
 * - equilíbrio de uso no período (quem já foi muito cantado desce),
 *   para a palavra do líder não fazer o mesmo hino repetir toda semana;
 * - no segundo hino, complementaridade temática com o primeiro
 *   (palavras-chave em comum), para os dois combinarem entre si.
 */
export function pickHymns(
  hymns: Hymn[],
  usage: ReadonlyMap<number, HymnUsage>,
  leaderWords: string,
): [number, number] {
  if (hymns.length < 2) {
    throw new Error("São necessários pelo menos 2 hinos no repertório.");
  }

  const usageOf = (hymn: Hymn): HymnUsage =>
    usage.get(hymn.id) ?? { timesUsed: 0, lastUsedDate: null };
  const points = (hymn: Hymn): number =>
    leaderMatchScore(hymn, leaderWords) - usageOf(hymn).timesUsed;

  const byPoints = (a: Hymn, b: Hymn): number => {
    if (points(a) !== points(b)) return points(b) - points(a);
    const scoreDiff =
      leaderMatchScore(b, leaderWords) - leaderMatchScore(a, leaderWords);
    if (scoreDiff !== 0) return scoreDiff;
    return (usageOf(a).lastUsedDate ?? "").localeCompare(
      usageOf(b).lastUsedDate ?? "",
    );
  };

  const ranked = [...hymns].sort(byPoints);
  const first = ranked[0];
  if (first === undefined) {
    throw new Error("São necessários pelo menos 2 hinos no repertório.");
  }

  const sharedKeywords = (hymn: Hymn): number => {
    const firstKeywords = new Set(first.keywords.map(normalize));
    return hymn.keywords.filter((keyword) =>
      firstKeywords.has(normalize(keyword)),
    ).length;
  };

  const second = ranked
    .slice(1)
    .sort((a, b) => {
      if (points(a) !== points(b)) return points(b) - points(a);
      if (sharedKeywords(a) !== sharedKeywords(b)) {
        return sharedKeywords(b) - sharedKeywords(a);
      }
      return byPoints(a, b);
    })[0];
  if (second === undefined) {
    throw new Error("São necessários pelo menos 2 hinos no repertório.");
  }
  return [first.id, second.id];
}

// ---------------------------------------------------------------------------
// Rodízio da equipe
// ---------------------------------------------------------------------------

interface MusicianUsage {
  timesScheduled: number;
  lastScheduledDate: string | null;
}

/**
 * Monta a equipe de um domingo em rodízio: quando há mais de uma pessoa
 * para a função, escolhe quem foi escalado menos vezes (e há mais tempo).
 * Ninguém ocupa duas funções no mesmo domingo e indisponíveis ficam fora.
 */
export function buildTeam(
  musicians: Musician[],
  usage: ReadonlyMap<number, MusicianUsage>,
  date: string,
  unavailable: ReadonlyMap<number, ReadonlySet<string>>,
): Partial<Record<Instrument, number>> {
  const assignments: Partial<Record<Instrument, number>> = {};
  const alreadyAssigned = new Set<number>();

  for (const instrument of INSTRUMENTS) {
    const candidates = musicians
      .filter(
        (musician) =>
          musician.instruments.includes(instrument) &&
          !alreadyAssigned.has(musician.id) &&
          !(unavailable.get(musician.id)?.has(date) ?? false),
      )
      .sort((a, b) => {
        const usageA = usage.get(a.id) ?? {
          timesScheduled: 0,
          lastScheduledDate: null,
        };
        const usageB = usage.get(b.id) ?? {
          timesScheduled: 0,
          lastScheduledDate: null,
        };
        if (usageA.timesScheduled !== usageB.timesScheduled) {
          return usageA.timesScheduled - usageB.timesScheduled;
        }
        return (usageA.lastScheduledDate ?? "").localeCompare(
          usageB.lastScheduledDate ?? "",
        );
      });

    const chosen = candidates[0];
    if (chosen !== undefined) {
      assignments[instrument] = chosen.id;
      alreadyAssigned.add(chosen.id);
    }
  }
  return assignments;
}

// ---------------------------------------------------------------------------
// Geração de escalas
// ---------------------------------------------------------------------------

/**
 * Gera as escalas dos domingos pedidos. Domingos confirmados são
 * preservados exatamente como estão; só os rascunhos são remontados.
 * O rodízio considera o histórico (contadores) e os domingos gerados
 * antes no mesmo período.
 */
export function generateSchedule(
  input: ScheduleInput,
  sundays: string[],
  leaderWords: string,
): SundayPlan[] {
  const existingByDate = new Map(
    input.existingPlans.map((plan) => [plan.date, plan]),
  );

  const hymnUsage = new Map<number, HymnUsage>(
    input.hymns.map((hymn) => [
      hymn.id,
      { timesUsed: hymn.timesUsed, lastUsedDate: hymn.lastUsedDate },
    ]),
  );
  const musicianUsage = new Map<number, MusicianUsage>(
    input.musicians.map((musician) => [
      musician.id,
      {
        timesScheduled: musician.timesScheduled,
        lastScheduledDate: musician.lastScheduledDate,
      },
    ]),
  );

  const plans: SundayPlan[] = [];
  for (const date of [...sundays].sort()) {
    const existing = existingByDate.get(date);
    if (existing !== undefined && existing.status === "confirmed") {
      plans.push(existing);
      registerUsage(existing, hymnUsage, musicianUsage);
      continue;
    }

    const plan: SundayPlan = {
      date,
      leaderWords,
      hymnIds: pickHymns(input.hymns, hymnUsage, leaderWords),
      assignments: buildTeam(
        input.musicians,
        musicianUsage,
        date,
        input.unavailable,
      ),
      status: "draft",
    };
    plans.push(plan);
    registerUsage(plan, hymnUsage, musicianUsage);
  }
  return plans;
}

function registerUsage(
  plan: SundayPlan,
  hymnUsage: Map<number, HymnUsage>,
  musicianUsage: Map<number, MusicianUsage>,
): void {
  for (const hymnId of plan.hymnIds) {
    const usage = hymnUsage.get(hymnId) ?? {
      timesUsed: 0,
      lastUsedDate: null,
    };
    hymnUsage.set(hymnId, {
      timesUsed: usage.timesUsed + 1,
      lastUsedDate: plan.date,
    });
  }
  for (const musicianId of Object.values(plan.assignments)) {
    if (musicianId === undefined) continue;
    const usage = musicianUsage.get(musicianId) ?? {
      timesScheduled: 0,
      lastScheduledDate: null,
    };
    musicianUsage.set(musicianId, {
      timesScheduled: usage.timesScheduled + 1,
      lastScheduledDate: plan.date,
    });
  }
}
