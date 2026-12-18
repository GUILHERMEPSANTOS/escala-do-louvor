import { describe, expect, it } from "vitest";
import type { Hymn, SundayPlan } from "@/shared/types/types";
import {
  agruparUsoPorDomingo,
  estadoDerivadoDoDomingo,
  filtrarHinos,
  formatarResumoContagem,
  formatarUsoHino,
  normalizarTexto,
  ordenarHinos,
  paginarHinos,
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
  it("normaliza texto removendo acentos, caixa e espaços extras", () => {
    expect(normalizarTexto("  Unção & Vitória! ")).toBe("uncao & vitoria!");
    expect(normalizarTexto("Éxodo")).toBe("exodo");
  });

  it("ordena hinos alfabeticamente A-Z em pt-BR", () => {
    const lista: Hymn[] = [
      { ...HINOS[0]!, id: 10, titulo: "Zelo" },
      { ...HINOS[0]!, id: 11, titulo: "Água Viva" },
      { ...HINOS[0]!, id: 12, titulo: "Amor" },
      { ...HINOS[0]!, id: 13, titulo: "És Fiel" },
    ];
    expect(ordenarHinos(lista).map((h) => h.titulo)).toEqual([
      "Água Viva",
      "Amor",
      "És Fiel",
      "Zelo",
    ]);
  });

  it("filtra hinos por nome, palavra-chave, tom da equipe e tom de referência sem acentos nem caixa", () => {
    const lista: Hymn[] = [
      {
        ...HINOS[0]!,
        id: 1,
        titulo: "Na unção de Deus",
        tomMusical: "F",
        tomReferencia: "Eb",
        palavrasChave: ["vitória", "graça"],
      },
      {
        ...HINOS[1]!,
        id: 2,
        titulo: "Ele é exaltado",
        tomMusical: "Bb",
        tomReferencia: "G",
        palavrasChave: ["poder"],
      },
    ];

    expect(filtrarHinos(lista, "uncao").map((h) => h.id)).toEqual([1]);
    expect(filtrarHinos(lista, "VITORIA").map((h) => h.id)).toEqual([1]);
    expect(filtrarHinos(lista, "eb").map((h) => h.id)).toEqual([1]);
    expect(filtrarHinos(lista, "bb").map((h) => h.id)).toEqual([2]);
    expect(filtrarHinos(lista, "   ").map((h) => h.id)).toEqual([1, 2]);
  });

  it("pagina hinos com 20 por página e faz clamp quando a página excede o total", () => {
    const lista = Array.from({ length: 103 }, (_, i) => ({
      ...HINOS[0]!,
      id: i + 1,
      titulo: `Hino ${String(i + 1).padStart(3, "0")}`,
    }));

    const p1 = paginarHinos(lista, 1);
    expect(p1.paginaAtual).toBe(1);
    expect(p1.totalPaginas).toBe(6);
    expect(p1.inicio).toBe(1);
    expect(p1.fim).toBe(20);
    expect(p1.itens).toHaveLength(20);

    const p6 = paginarHinos(lista, 99);
    expect(p6.paginaAtual).toBe(6);
    expect(p6.inicio).toBe(101);
    expect(p6.fim).toBe(103);
    expect(p6.itens).toHaveLength(3);
  });

  it("formata resumo de contagem com e sem filtro", () => {
    const paginaCheia = {
      itens: [],
      paginaAtual: 1,
      totalPaginas: 6,
      inicio: 1,
      fim: 20,
      totalItens: 103,
    };
    expect(formatarResumoContagem(paginaCheia, 103, false)).toBe(
      "Mostrando 1–20 de 103 hinos",
    );

    const paginaFiltrada = {
      itens: [],
      paginaAtual: 1,
      totalPaginas: 1,
      inicio: 1,
      fim: 12,
      totalItens: 12,
    };
    expect(formatarResumoContagem(paginaFiltrada, 103, true)).toBe(
      "12 de 103 hinos encontrados",
    );

    const paginaUm = {
      itens: [],
      paginaAtual: 1,
      totalPaginas: 1,
      inicio: 1,
      fim: 1,
      totalItens: 1,
    };
    expect(formatarResumoContagem(paginaUm, 103, true)).toBe(
      "1 hino encontrado",
    );
  });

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
