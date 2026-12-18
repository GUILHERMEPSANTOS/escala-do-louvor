import { act, renderHook } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { UiProvider } from "@/shared/context/UiContext";
import type { AppState } from "@/shared/types/types";
import { useDataSelecionada } from "./useDataSelecionada";

const ESCALAS: AppState["escalas"] = [
  {
    date: "2026-12-27",
    palavraDoLider: "Graça",
    hinosIds: [1, 2],
    alocacoes: {},
    status: "draft",
  },
  {
    date: "2026-12-20",
    palavraDoLider: "Poder",
    hinosIds: [1, 2],
    alocacoes: {},
    status: "draft",
  },
];

describe("useDataSelecionada", () => {
  it("seleciona a primeira escala em ordem quando não há escolha prévia", () => {
    const { result } = renderHook(() => useDataSelecionada(ESCALAS), {
      wrapper: UiProvider,
    });

    expect(result.current.selectedDate).toBe("2026-12-20");
  });

  it("retorna null quando não há escalas", () => {
    const { result } = renderHook(() => useDataSelecionada([]), {
      wrapper: UiProvider,
    });

    expect(result.current.selectedDate).toBeNull();
  });

  it("mantém a data escolhida enquanto existir e volta para a primeira se sumir", () => {
    const { result, rerender } = renderHook(
      ({ escalas }: { escalas: AppState["escalas"] }) =>
        useDataSelecionada(escalas),
      {
        wrapper: UiProvider,
        initialProps: { escalas: ESCALAS },
      },
    );

    act(() => {
      result.current.setSelectedDate("2026-12-27");
    });
    expect(result.current.selectedDate).toBe("2026-12-27");

    rerender({ escalas: ESCALAS.slice(1) });
    expect(result.current.selectedDate).toBe("2026-12-20");
  });
});
