import { describe, expect, test } from "vitest";
import {
  askAssistant,
  detectProblems,
  explainPlan,
  suggestSubstitute,
  whatsAppSummary,
  type AssistantContext,
} from "@/domain/assistant";
import { seedHymns, seedMusicians } from "@/domain/seed";
import type { SundayPlan } from "@/domain/types";

function plan(
  date: string,
  hymnIds: [number, number],
  assignments: SundayPlan["assignments"],
  status: SundayPlan["status"] = "draft",
): SundayPlan {
  return { date, leaderWords: "Unção", hymnIds, assignments, status };
}

function context(plans: SundayPlan[]): AssistantContext {
  return {
    hymns: structuredClone(seedHymns),
    musicians: structuredClone(seedMusicians),
    plans,
    unavailable: new Map(),
    responses: [],
    today: "2026-12-17",
  };
}

const team = {
  "Violão": 1,
  "Teclado": 3,
  "Baixo": 5,
  "Bateria": 6,
  "Guitarra": 8,
  "Voz": 9,
} as const;

describe("assistente — substituto", () => {
  test("sugere o outro tecladista quando o escalado recusa", () => {
    const ctx = context([plan("2026-12-20", [3, 1], { ...team })]);
    ctx.responses.push({
      date: "2026-12-20",
      musicianId: 3,
      instrument: "Teclado",
      status: "cannot",
    });
    const suggestion = suggestSubstitute(ctx, "2026-12-20", "Teclado");
    expect(suggestion?.name).toBe("Samuel");
  });

  test("não sugere quem já está em outra função no domingo", () => {
    const ctx = context([plan("2026-12-20", [3, 1], { ...team })]);
    // Guilherme (8) está na guitarra; para bateria restam Heitor.
    const suggestion = suggestSubstitute(ctx, "2026-12-20", "Bateria");
    expect(suggestion?.name).toBe("Heitor");
  });
});

describe("assistente — problemas", () => {
  test("detecta indisponível escalado e oferece conserto", () => {
    const ctx = context([plan("2026-12-20", [3, 1], { ...team })]);
    ctx.unavailable = new Map([[3, new Set(["2026-12-20"])]]);
    const problems = detectProblems(ctx);
    const found = problems.find((p) => p.kind === "unavailable-scheduled");
    expect(found).toBeDefined();
    expect(found?.fix?.label).toContain("Samuel");
  });

  test("detecta hino sem tom e domingo próximo sem confirmar", () => {
    const ctx = context([plan("2026-12-20", [3, 2], { ...team })]);
    const problems = detectProblems(ctx);
    expect(problems.some((p) => p.kind === "hymn-missing-key")).toBe(true);
    expect(problems.some((p) => p.kind === "unconfirmed-soon")).toBe(true);
  });

  test("detecta repetição em domingos seguidos e sobrecarga", () => {
    const plans = [
      plan("2026-12-20", [3, 1], { ...team }),
      plan("2026-12-27", [3, 2], { ...team }),
      plan("2027-01-03", [1, 2], { ...team }),
      plan("2027-01-10", [1, 3], { ...team }),
    ];
    const problems = detectProblems(context(plans));
    expect(problems.some((p) => p.kind === "hymn-repeated")).toBe(true);
    expect(problems.some((p) => p.kind === "musician-overloaded")).toBe(true);
  });
});

describe("assistente — explicações e perguntas", () => {
  test("explica a escolha do hino citando a palavra do líder", () => {
    const ctx = context([plan("2026-12-20", [3, 1], { ...team })]);
    const lines = explainPlan(ctx, "2026-12-20");
    expect(lines[0]).toContain("Na unção de Deus");
    expect(lines[0]).toContain("Unção");
  });

  test("responde quem está sobrecarregado", () => {
    const ctx = context([
      plan("2026-12-20", [3, 1], { ...team }),
      plan("2026-12-27", [1, 2], { ...team }),
    ]);
    const answer = askAssistant(ctx, "Quem está sobrecarregado?");
    expect(answer).toContain("domingo");
  });

  test("resumo de WhatsApp traz hinos com tons e equipe", () => {
    const ctx = context([plan("2026-12-20", [3, 1], { ...team }, "confirmed")]);
    const text = whatsAppSummary(ctx, "2026-12-20");
    expect(text).toContain("Na unção de Deus — tom F");
    expect(text).toContain("Ele é exaltado — tom G");
    expect(text).toContain("Teclado: André");
  });
});
