import { describe, expect, it } from "vitest";
import type { Hymn, SundayPlan } from "@/shared/types/types";
import {
  agruparUsoPorDomingo,
  estadoDerivadoDoDomingo,
  formatarUsoHino,
  rascunhoAlterado,
  rotuloEstadoDomingo,
} from "./utilidades";

const HINOS: Hymn[] = [
  {
    id: 1,
    titulo: "Ele é exaltado",
    tomMusical: "G",
    tomReferencia: "G",
    letra: "",
    palavrasChave: ["poder"],
    vezesUsado: 4,
    ultimaDataUso: "2026-12-14",
  },
  {
    id: 2,
    titulo: "Vem cantar louvores",
    tomMusical: "",
    tomReferencia: "C",
    letra: "",
    palavrasChave: [],
    vezesUsado: 1,
    ultimaDataUso: null,
  },
];

const ESCALAS: SundayPlan[] = [
  {
    date: "2026-12-28",
    palavraDoLider: "Fé",
    hinosIds: [1, 999],
    alocacoes: {},
    status: "draft",
  },
  {
    date: "2026-12-21",
    palavraDoLider: "Graça",
    hinosIds: [1, 2],
    alocacoes: {},
    status: "confirmed",
  },
  {
    date: "2026-12-07",
    palavraDoLider: "Louvor",
    hinosIds: [2, 1],
    alocacoes: {},
    status: "confirmed",
  },
  {
    date: "2026-12-14",
    palavraDoLider: "Unção",
    hinosIds: [1, 2],
    alocacoes: {},
    status: "confirmed",
  },
];

describe("utilidades de repertório", () => {
  it("deriva o estado do domingo pela data", () => {
    expect(estadoDerivadoDoDomingo("2026-12-18", "2026-12-18")).toBe("hoje");
    expect(estadoDerivadoDoDomingo("2026-12-21", "2026-12-18", true)).toBe(
      "proximo",
    );
    expect(estadoDerivadoDoDomingo("2026-12-28", "2026-12-18", false)).toBe(
      "programado",
    );
    expect(estadoDerivadoDoDomingo("2026-12-14", "2026-12-18")).toBe(
      "utilizado",
    );

    expect(rotuloEstadoDomingo("hoje")).toBe("hoje");
    expect(rotuloEstadoDomingo("proximo")).toBe("próximo domingo");
    expect(rotuloEstadoDomingo("programado")).toBe("programado");
    expect(rotuloEstadoDomingo("utilizado")).toBe("utilizado");
  });

  it("agrupa próximos domingos (ascendente) e anteriores (descendente) e trata hino removido", () => {
    const agrupado = agruparUsoPorDomingo(ESCALAS, HINOS, "2026-12-18");

    expect(agrupado.proximos.map((g) => g.date)).toEqual([
      "2026-12-21",
      "2026-12-28",
    ]);
    expect(agrupado.proximos.map((g) => g.estado)).toEqual([
      "proximo",
      "programado",
    ]);

    expect(agrupado.anteriores.map((g) => g.date)).toEqual([
      "2026-12-14",
      "2026-12-07",
    ]);
    expect(agrupado.anteriores.map((g) => g.estado)).toEqual([
      "utilizado",
      "utilizado",
    ]);

    expect(agrupado.proximos[0]?.hinos).toEqual([
      {
        ordem: 1,
        hinoId: 1,
        titulo: "Ele é exaltado",
        tomEquipe: "G",
        removido: false,
      },
      {
        ordem: 2,
        hinoId: 2,
        titulo: "Vem cantar louvores",
        tomEquipe: null,
        removido: false,
      },
    ]);

    expect(agrupado.proximos[1]?.hinos[1]).toEqual({
      ordem: 2,
      hinoId: 999,
      titulo: "Hino removido",
      tomEquipe: null,
      removido: true,
    });
  });

  it("marca domingo de hoje corretamente quando coincide com a data atual", () => {
    const agrupado = agruparUsoPorDomingo(ESCALAS, HINOS, "2026-12-21");
    expect(agrupado.proximos[0]?.estado).toBe("hoje");
    expect(agrupado.proximos[1]?.estado).toBe("proximo");
  });

  it("retorna listas vazias quando não há escalas", () => {
    expect(agruparUsoPorDomingo([], HINOS, "2026-12-18")).toEqual({
      proximos: [],
      anteriores: [],
    });
  });

  it("formata uso do hino em português natural (0, 1 e N vezes)", () => {
    expect(formatarUsoHino(0, null)).toBe("ainda não cantado");
    expect(formatarUsoHino(1, null)).toBe("cantado 1 vez");
    expect(formatarUsoHino(1, "2026-12-14")).toBe(
      "cantado 1 vez · último uso em 14/12/2026",
    );
    expect(formatarUsoHino(4, "2026-12-14")).toBe(
      "cantado 4 vezes · último uso em 14/12/2026",
    );
  });

  it("detecta corretamente se o rascunho de edição foi alterado", () => {
    const hino = HINOS[0]!;
    expect(
      rascunhoAlterado(hino, { tomMusical: "G", palavrasChave: "poder" }),
    ).toBe(false);
    expect(
      rascunhoAlterado(hino, { tomMusical: "A", palavrasChave: "poder" }),
    ).toBe(true);
    expect(
      rascunhoAlterado(hino, {
        tomMusical: "G",
        palavrasChave: "poder, glória",
      }),
    ).toBe(true);
  });
});
