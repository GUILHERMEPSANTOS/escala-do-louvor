import { leaderMatchScore } from "./schedule";
import {
  INSTRUMENTS,
  type Hymn,
  type Instrument,
  type Musician,
  type SundayPlan,
  type VolunteerResponse,
} from "./types";

/**
 * Regras do assistente: explicações em linguagem simples, detecção de
 * problemas com conserto em um toque e sugestão de substituto.
 * Tudo aqui é função pura sobre os dados do domínio — sem framework,
 * sem rede — para poder ser testado isoladamente.
 */

export interface AssistantContext {
  hymns: Hymn[];
  musicians: Musician[];
  plans: SundayPlan[];
  unavailable: ReadonlyMap<number, ReadonlySet<string>>;
  responses: VolunteerResponse[];
  /** Data de hoje (ISO), injetada para os testes serem determinísticos. */
  today: string;
}

export type ProblemKind =
  | "unavailable-scheduled"
  | "declined-scheduled"
  | "double-instrument"
  | "empty-instrument"
  | "hymn-missing-key"
  | "hymn-repeated"
  | "musician-overloaded"
  | "unconfirmed-soon";

export interface ProblemFix {
  kind: "substitute" | "confirm-plan";
  date: string;
  instrument?: Instrument;
  musicianId?: number;
  label: string;
}

export interface Problem {
  kind: ProblemKind;
  date: string | null;
  title: string;
  detail: string;
  fix: ProblemFix | null;
}

function hymnById(ctx: AssistantContext, id: number): Hymn | undefined {
  return ctx.hymns.find((hymn) => hymn.id === id);
}

function musicianById(ctx: AssistantContext, id: number): Musician | undefined {
  return ctx.musicians.find((musician) => musician.id === id);
}

function orderedPlans(ctx: AssistantContext): SundayPlan[] {
  return [...ctx.plans].sort((a, b) => a.date.localeCompare(b.date));
}

function scheduledCount(ctx: AssistantContext, musicianId: number): number {
  return ctx.plans.filter((plan) =>
    Object.values(plan.assignments).includes(musicianId),
  ).length;
}

function hymnCount(ctx: AssistantContext, hymnId: number): number {
  return ctx.plans.filter((plan) => plan.hymnIds.includes(hymnId)).length;
}

function cannotDates(ctx: AssistantContext, musicianId: number): Set<string> {
  return new Set(
    ctx.responses
      .filter(
        (response) =>
          response.musicianId === musicianId && response.status === "cannot",
      )
      .map((response) => response.date),
  );
}

/**
 * Sugere quem pode substituir uma função num domingo: toca a função,
 * não está escalado em outra função no dia, não está indisponível nem
 * recusou, e é quem foi escalado menos vezes (rodízio justo).
 */
export function suggestSubstitute(
  ctx: AssistantContext,
  date: string,
  instrument: Instrument,
): Musician | null {
  const plan = ctx.plans.find((item) => item.date === date);
  const assigned = new Set(
    plan === undefined
      ? []
      : Object.values(plan.assignments).filter(
          (id): id is number => id !== undefined,
        ),
  );
  const candidates = ctx.musicians
    .filter(
      (musician) =>
        musician.instruments.includes(instrument) &&
        !assigned.has(musician.id) &&
        !(ctx.unavailable.get(musician.id)?.has(date) ?? false) &&
        !cannotDates(ctx, musician.id).has(date),
    )
    .sort(
      (a, b) => scheduledCount(ctx, a.id) - scheduledCount(ctx, b.id),
    );
  return candidates[0] ?? null;
}

function substituteFix(
  ctx: AssistantContext,
  date: string,
  instrument: Instrument,
): ProblemFix | null {
  const substitute = suggestSubstitute(ctx, date, instrument);
  if (substitute === null) return null;
  return {
    kind: "substitute",
    date,
    instrument,
    musicianId: substitute.id,
    label: `Trocar por ${substitute.name}`,
  };
}

/** Detecta problemas da escala e, quando dá, oferece o conserto. */
export function detectProblems(ctx: AssistantContext): Problem[] {
  const problems: Problem[] = [];
  const plans = orderedPlans(ctx);

  for (const plan of plans) {
    const seen = new Map<number, Instrument>();
    for (const instrument of INSTRUMENTS) {
      const musicianId = plan.assignments[instrument];
      if (musicianId === undefined) {
        const hasCandidate = ctx.musicians.some((musician) =>
          musician.instruments.includes(instrument),
        );
        if (hasCandidate) {
          problems.push({
            kind: "empty-instrument",
            date: plan.date,
            title: `${instrument} sem ninguém em ${plan.date}`,
            detail: `O domingo ${plan.date} está sem ${instrument.toLowerCase()}.`,
            fix: substituteFix(ctx, plan.date, instrument),
          });
        }
        continue;
      }
      const musician = musicianById(ctx, musicianId);
      const name = musician?.name ?? "Alguém";

      const previousInstrument = seen.get(musicianId);
      if (previousInstrument !== undefined) {
        problems.push({
          kind: "double-instrument",
          date: plan.date,
          title: `${name} em duas funções em ${plan.date}`,
          detail: `${name} está em ${previousInstrument} e ${instrument} no mesmo domingo.`,
          fix: substituteFix(ctx, plan.date, instrument),
        });
      }
      seen.set(musicianId, instrument);

      if (ctx.unavailable.get(musicianId)?.has(plan.date) ?? false) {
        problems.push({
          kind: "unavailable-scheduled",
          date: plan.date,
          title: `${name} está indisponível em ${plan.date}`,
          detail: `${name} marcou que não pode em ${plan.date}, mas está escalado em ${instrument}.`,
          fix: substituteFix(ctx, plan.date, instrument),
        });
      }
      if (cannotDates(ctx, musicianId).has(plan.date)) {
        problems.push({
          kind: "declined-scheduled",
          date: plan.date,
          title: `${name} avisou que não pode em ${plan.date}`,
          detail: `${name} respondeu "Não posso" para ${instrument} em ${plan.date}.`,
          fix: substituteFix(ctx, plan.date, instrument),
        });
      }
    }

    if (plan.status === "draft" && plan.date >= ctx.today) {
      const days =
        (Date.parse(plan.date) - Date.parse(ctx.today)) / 86_400_000;
      if (days <= 7) {
        problems.push({
          kind: "unconfirmed-soon",
          date: plan.date,
          title: `Domingo ${plan.date} ainda é rascunho`,
          detail:
            "Falta menos de uma semana e a escala ainda não foi confirmada. A equipe ainda não foi avisada.",
          fix: {
            kind: "confirm-plan",
            date: plan.date,
            label: "Confirmar este domingo",
          },
        });
      }
    }
  }

  // Hino sem tom definido, mas já escalado.
  for (const hymn of ctx.hymns) {
    if (hymn.musicalKey === "" && hymnCount(ctx, hymn.id) > 0) {
      problems.push({
        kind: "hymn-missing-key",
        date: null,
        title: `"${hymn.title}" está sem tom definido`,
        detail: `O hino "${hymn.title}" já está em escalas, mas o tom da equipe ainda não foi definido.`,
        fix: null,
      });
    }
  }

  // Hino repetido em domingos seguidos.
  for (let i = 1; i < plans.length; i++) {
    const previous = plans[i - 1];
    const current = plans[i];
    if (previous === undefined || current === undefined) continue;
    for (const hymnId of current.hymnIds) {
      if (previous.hymnIds.includes(hymnId)) {
        const hymn = hymnById(ctx, hymnId);
        problems.push({
          kind: "hymn-repeated",
          date: current.date,
          title: `"${hymn?.title ?? "Hino"}" repetido em domingos seguidos`,
          detail: `"${hymn?.title ?? "O hino"}" tocou em ${previous.date} e de novo em ${current.date}.`,
          fix: null,
        });
      }
    }
  }

  // Sobrecarga: 4+ domingos seguidos ou muito acima da média da função.
  for (const musician of ctx.musicians) {
    let streak = 0;
    let maxStreak = 0;
    for (const plan of plans) {
      if (Object.values(plan.assignments).includes(musician.id)) {
        streak += 1;
        maxStreak = Math.max(maxStreak, streak);
      } else {
        streak = 0;
      }
    }
    if (maxStreak >= 4) {
      problems.push({
        kind: "musician-overloaded",
        date: null,
        title: `${musician.name} está sobrecarregado`,
        detail: `${musician.name} está escalado em ${maxStreak} domingos seguidos (${scheduledCount(ctx, musician.id)} no período). Vale dar um descanso.`,
        fix: null,
      });
    }
  }

  return problems;
}

// ---------------------------------------------------------------------------
// Explicações ("Por que esta escala?")
// ---------------------------------------------------------------------------

function weeksBetween(fromIso: string, toIso: string): number {
  return Math.max(
    0,
    Math.round((Date.parse(toIso) - Date.parse(fromIso)) / (7 * 86_400_000)),
  );
}

export function explainHymnChoice(
  ctx: AssistantContext,
  plan: SundayPlan,
  hymnId: number,
): string {
  const hymn = hymnById(ctx, hymnId);
  if (hymn === undefined) return "Hino não encontrado no repertório.";
  const reasons: string[] = [];
  const score = leaderMatchScore(hymn, plan.leaderWords);
  if (score > 0 && plan.leaderWords.trim() !== "") {
    reasons.push(
      `combina com a palavra do líder "${plan.leaderWords.trim()}"`,
    );
  }
  const earlier = orderedPlans(ctx).filter(
    (item) => item.date < plan.date && item.hymnIds.includes(hymnId),
  );
  const last = earlier[earlier.length - 1];
  if (last === undefined) {
    reasons.push("ainda não tinha sido cantado no período");
  } else {
    const weeks = weeksBetween(last.date, plan.date);
    reasons.push(
      weeks <= 1
        ? "foi cantado no domingo anterior"
        : `não era cantado há ${weeks} semanas`,
    );
  }
  reasons.push(`foi usado ${hymnCount(ctx, hymnId)} vez(es) no período`);
  return `"${hymn.title}": ${reasons.join("; ")}.`;
}

export function explainMusicianChoice(
  ctx: AssistantContext,
  plan: SundayPlan,
  instrument: Instrument,
): string {
  const musicianId = plan.assignments[instrument];
  if (musicianId === undefined) return `${instrument}: ninguém escalado.`;
  const musician = musicianById(ctx, musicianId);
  const name = musician?.name ?? "Alguém";
  const earlier = orderedPlans(ctx).filter(
    (item) =>
      item.date < plan.date &&
      Object.values(item.assignments).includes(musicianId),
  );
  const last = earlier[earlier.length - 1];
  const rest =
    last === undefined
      ? "ainda não tinha tocado no período"
      : `descansou desde ${last.date}`;
  return `${instrument}: ${name} — rodízio justo (${scheduledCount(ctx, musicianId)} domingo(s) no período; ${rest}).`;
}

export function explainPlan(ctx: AssistantContext, date: string): string[] {
  const plan = ctx.plans.find((item) => item.date === date);
  if (plan === undefined) return ["Este domingo ainda não foi montado."];
  return [
    ...plan.hymnIds.map((hymnId) => explainHymnChoice(ctx, plan, hymnId)),
    ...INSTRUMENTS.map((instrument) =>
      explainMusicianChoice(ctx, plan, instrument),
    ),
  ];
}

// ---------------------------------------------------------------------------
// Resumo para WhatsApp e perguntas em linguagem natural
// ---------------------------------------------------------------------------

export function whatsAppSummary(ctx: AssistantContext, date: string): string {
  const plan = ctx.plans.find((item) => item.date === date);
  if (plan === undefined) return "Este domingo ainda não foi montado.";
  const hymnLines = plan.hymnIds.map((id, index) => {
    const hymn = hymnById(ctx, id);
    const key =
      hymn !== undefined && hymn.musicalKey !== ""
        ? `tom ${hymn.musicalKey}`
        : "tom a definir";
    return `${index + 1}. ${hymn?.title ?? "Hino"} — ${key}`;
  });
  const teamLines = INSTRUMENTS.map((instrument) => {
    const id = plan.assignments[instrument];
    const name =
      id === undefined ? "—" : (musicianById(ctx, id)?.name ?? "—");
    return `- ${instrument}: ${name}`;
  });
  return [
    `Pessoal, a escala deste domingo (${plan.date}) está ${plan.status === "confirmed" ? "confirmada" : "em rascunho"}:`,
    "",
    "Hinos e tons",
    ...hymnLines,
    "",
    "Equipe",
    ...teamLines,
    "",
    "Se alguém não puder tocar/cantar neste domingo, me avisa para eu ajustar a escala. Obrigado!",
  ].join("\n");
}

function normalize(text: string): string {
  return text
    .toLowerCase()
    .normalize("NFD")
    .replace(/[̀-ͯ]/g, "");
}

/**
 * Responde perguntas simples em linguagem natural usando as regras do
 * domínio (sem modelo externo): sobrecarga, problemas, explicação do
 * próximo domingo, sugestões de hinos por palavra e resumo da semana.
 */
export function askAssistant(ctx: AssistantContext, question: string): string {
  const text = normalize(question);
  const plans = orderedPlans(ctx);
  const next =
    plans.find((plan) => plan.date >= ctx.today) ?? plans[plans.length - 1];

  if (text.includes("sobrecarreg")) {
    const ranked = [...ctx.musicians]
      .map((musician) => ({
        name: musician.name,
        count: scheduledCount(ctx, musician.id),
      }))
      .sort((a, b) => b.count - a.count);
    const top = ranked[0];
    if (top === undefined || top.count === 0) {
      return "Ninguém está sobrecarregado: ainda não há escalas montadas.";
    }
    return `Quem mais toca no período é ${top.name} (${top.count} domingo(s)). Na sequência: ${ranked
      .slice(1, 4)
      .map((item) => `${item.name} (${item.count})`)
      .join(", ")}.`;
  }

  if (text.includes("problema") || text.includes("errado") || text.includes("conferir")) {
    const problems = detectProblems(ctx);
    if (problems.length === 0) {
      return "Conferi tudo e não encontrei problemas: ninguém indisponível escalado, sem repetições seguidas e sem sobrecarga.";
    }
    return `Encontrei ${problems.length} ponto(s) para olhar:\n${problems
      .map((problem) => `- ${problem.title}`)
      .join("\n")}`;
  }

  if (text.includes("por que") || text.includes("porque") || text.includes("explica")) {
    if (next === undefined) return "Ainda não há escala montada para explicar.";
    return `Sobre o domingo ${next.date}:\n${explainPlan(ctx, next.date).join("\n")}`;
  }

  if (text.includes("whatsapp") || text.includes("resumo") || text.includes("mensagem")) {
    if (next === undefined) return "Ainda não há escala montada para resumir.";
    return whatsAppSummary(ctx, next.date);
  }

  if (text.includes("hino") || text.includes("suger")) {
    const words = question.replace(/.*?(?:palavra|sobre|de)\s+/i, "");
    const ranked = [...ctx.hymns]
      .map((hymn) => ({
        hymn,
        score: leaderMatchScore(hymn, words),
        count: hymnCount(ctx, hymn.id),
      }))
      .sort((a, b) => b.score - a.score || a.count - b.count);
    const first = ranked[0];
    if (first === undefined) return "O repertório está vazio.";
    return `Para "${words.trim()}", minha sugestão é "${first.hymn.title}"${first.score > 0 ? " (combina com a palavra)" : ""}, usado ${first.count} vez(es) no período.`;
  }

  if (next !== undefined) {
    return `O próximo domingo é ${next.date}, com ${next.hymnIds
      .map((id) => `"${hymnById(ctx, id)?.title ?? "hino"}"`)
      .join(" e ")} (${next.status === "confirmed" ? "confirmado" : "ainda rascunho"}). Posso explicar a escala, conferir problemas ou montar o resumo para o WhatsApp — é só pedir.`;
  }
  return "Ainda não há escalas montadas. Monte o primeiro trimestre na aba Escalas e eu ajudo a conferir tudo.";
}
