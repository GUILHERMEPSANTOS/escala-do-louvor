import { describe, expect, test } from "vitest";
import {
  generateSchedule,
  leaderMatchScore,
  pickHymns,
  sundayOfWeek,
  sundaysOfMonth,
  sundaysOfQuarter,
} from "@/domain/schedule";
import { escalaRows } from "@/domain/excel";
import { seedHymns, seedMusicians } from "@/domain/seed";
import type { ScheduleInput, SundayPlan } from "@/domain/types";

function baseInput(overrides: Partial<ScheduleInput> = {}): ScheduleInput {
  return {
    hymns: seedHymns,
    musicians: seedMusicians,
    existingPlans: [],
    unavailable: new Map(),
    ...overrides,
  };
}

describe("datas", () => {
  test("ajusta uma data qualquer para o domingo da semana", () => {
    expect(sundayOfWeek("2026-12-23")).toBe("2026-12-20");
    expect(sundayOfWeek("2026-12-20")).toBe("2026-12-20");
  });

  test("trimestre tem 13 domingos", () => {
    const sundays = sundaysOfQuarter("2026-12-20");
    expect(sundays).toHaveLength(13);
    expect(sundays[0]).toBe("2026-12-20");
    expect(sundays[12]).toBe("2027-03-14");
  });

  test("mês atual monta só os domingos restantes", () => {
    const sundays = sundaysOfMonth(2026, 12, "2026-12-17");
    expect(sundays).toEqual(["2026-12-20", "2026-12-27"]);
  });
});

describe("palavra do líder", () => {
  test('"Poder" casa com Na unção de Deus', () => {
    const naUncao = seedHymns.find((hymn) => hymn.id === 3);
    const eleExaltado = seedHymns.find((hymn) => hymn.id === 1);
    expect(naUncao).toBeDefined();
    expect(eleExaltado).toBeDefined();
    if (naUncao === undefined || eleExaltado === undefined) return;
    expect(leaderMatchScore(naUncao, "Poder")).toBe(1);
    expect(leaderMatchScore(eleExaltado, "Poder")).toBe(0);
  });

  test("com a palavra Poder, o primeiro hino é Na unção de Deus", () => {
    const usage = new Map(
      seedHymns.map((hymn) => [
        hymn.id,
        { timesUsed: 0, lastUsedDate: null },
      ]),
    );
    expect(pickHymns(seedHymns, usage, "Poder")[0]).toBe(3);
  });
});

describe("geração de escalas", () => {
  test("domingo 20/12 com Poder traz Na unção de Deus e Vem cantar louvores", () => {
    const plans = generateSchedule(
      baseInput(),
      sundaysOfQuarter("2026-12-20"),
      "Poder",
    );
    expect(plans[0]?.date).toBe("2026-12-20");
    expect(plans[0]?.hymnIds).toEqual([3, 2]);
  });

  test("equilibra o uso dos 3 hinos no trimestre, com o hino do líder à frente", () => {
    const plans = generateSchedule(
      baseInput(),
      sundaysOfQuarter("2026-12-20"),
      "Poder",
    );
    const counts = new Map<number, number>();
    for (const plan of plans) {
      for (const hymnId of plan.hymnIds) {
        counts.set(hymnId, (counts.get(hymnId) ?? 0) + 1);
      }
    }
    const values = [...counts.values()];
    // 26 espaços: ninguém fica para trás nem domina o trimestre.
    expect(Math.max(...values) - Math.min(...values)).toBeLessThanOrEqual(2);
    // Na unção de Deus (id 3) casa com "Poder" e é o mais cantado.
    expect(counts.get(3)).toBe(Math.max(...values));
  });

  test("ninguém ocupa duas funções no mesmo domingo", () => {
    const plans = generateSchedule(
      baseInput(),
      sundaysOfQuarter("2026-12-20"),
      "Poder",
    );
    for (const plan of plans) {
      const assigned = Object.values(plan.assignments).filter(
        (id) => id !== undefined,
      );
      expect(new Set(assigned).size).toBe(assigned.length);
    }
  });

  test("rodízio alterna quem tem substituto", () => {
    const plans = generateSchedule(
      baseInput(),
      sundaysOfQuarter("2026-12-20"),
      "Poder",
    );
    const keyboards = plans.map((plan) => plan.assignments["Teclado"]);
    expect(keyboards).toContain(2); // Samuel
    expect(keyboards).toContain(3); // André
  });

  test("indisponível fica fora da escala", () => {
    const unavailable = new Map<number, ReadonlySet<string>>([
      [2, new Set(["2026-12-20"])], // Samuel fora em 20/12
    ]);
    const plans = generateSchedule(
      baseInput({ unavailable }),
      ["2026-12-20"],
      "Poder",
    );
    expect(plans[0]?.assignments["Teclado"]).toBe(3); // André entra
  });

  test("remontar preserva o domingo confirmado", () => {
    const confirmed: SundayPlan = {
      date: "2026-12-20",
      leaderWords: "Poder",
      hymnIds: [3, 2],
      assignments: { "Violão": 1, "Guitarra": 8 },
      status: "confirmed",
    };
    const plans = generateSchedule(
      baseInput({ existingPlans: [confirmed] }),
      sundaysOfQuarter("2026-12-20"),
      "Unção",
    );
    expect(plans[0]).toEqual(confirmed);
    expect(plans[1]?.leaderWords).toBe("Unção");
  });
});

describe("exportação", () => {
  test("linhas da aba Escala trazem hinos, tons e equipe", () => {
    const plans = generateSchedule(baseInput(), ["2026-12-20"], "Poder");
    const rows = escalaRows(plans, seedHymns, seedMusicians);
    expect(rows[0]).toContain("Hino 1");
    expect(rows[1]?.[3]).toBe("Na unção de Deus (tom F)");
    expect(rows[1]?.[4]).toBe("Vem cantar louvores (tom a definir)");
    expect(rows[1]).toContain("Cora");
    expect(rows[1]).toContain("Guilherme");
  });
});
