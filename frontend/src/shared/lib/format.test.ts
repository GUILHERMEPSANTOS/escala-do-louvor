import { describe, expect, it } from "vitest";
import {
  formatDate,
  hymnKeyLabel,
  hymnTitle,
  monthName,
  musicianName,
  planSummary,
} from "./format";
import type { Hymn, Musician, SundayPlan } from "@/shared/types/types";

const HYMNS: Hymn[] = [
  {
    id: 1,
    titulo: "Ele é exaltado",
    tomMusical: "G",
    tomReferencia: "G",
    letra: "",
    palavrasChave: ["exaltado"],
    vezesUsado: 2,
    ultimaDataUso: "2026-12-06",
  },
  {
    id: 2,
    titulo: "Vem cantar louvores",
    tomMusical: "",
    tomReferencia: "",
    letra: "",
    palavrasChave: [],
    vezesUsado: 0,
    ultimaDataUso: null,
  },
];

const MUSICIANS: Musician[] = [
  {
    id: 10,
    name: "Ana",
    instrumentos: ["Voz", "Teclado"],
    vezesEscalado: 3,
    ultimaDataEscalado: "2026-12-06",
  },
];

describe("format utilities", () => {
  it("formats mes names and handles out-of-range months", () => {
    expect(monthName(1)).toBe("janeiro");
    expect(monthName(12)).toBe("dezembro");
    expect(monthName(0)).toBe("");
    expect(monthName(13)).toBe("");
  });

  it("formats ISO datas to dd/mm/yyyy", () => {
    expect(formatDate("2026-12-20")).toBe("20/12/2026");
  });

  it("resolves hymn titles and fallback when missing", () => {
    expect(hymnTitle(HYMNS, 1)).toBe("Ele é exaltado");
    expect(hymnTitle(HYMNS, 999)).toBe("Hino removido");
  });

  it("formats hymn key rotulo for defined, empty, and undefined hinos", () => {
    expect(hymnKeyLabel(HYMNS[0])).toBe("tom G");
    expect(hymnKeyLabel(HYMNS[1])).toBe("tom a definir");
    expect(hymnKeyLabel(undefined)).toBe("");
  });

  it("resolves musician name or dash fallback", () => {
    expect(musicianName(MUSICIANS, 10)).toBe("Ana");
    expect(musicianName(MUSICIANS, 99)).toBe("—");
    expect(musicianName(MUSICIANS, undefined)).toBe("—");
  });

  it("builds a complete plan summary with leader words", () => {
    const plan: SundayPlan = {
      date: "2026-12-20",
      palavraDoLider: "Poder",
      hinosIds: [1, 2],
      alocacoes: { Voz: 10 },
      status: "confirmed",
    };

    const summary = planSummary(plan, HYMNS, MUSICIANS);
    expect(summary).toContain("Escala de domingo — 20/12/2026");
    expect(summary).toContain("1. Ele é exaltado (tom G)");
    expect(summary).toContain("2. Vem cantar louvores (tom a definir)");
    expect(summary).toContain("- Voz: Ana");
    expect(summary).toContain("- Violão: —");
    expect(summary).toContain("Palavra do líder: Poder");
  });
});
