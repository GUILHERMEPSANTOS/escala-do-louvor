import { act, renderHook, waitFor } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { TestQueryWrapper } from "@/shared/test/TestProviders";
import * as api from "@/shared/lib/api";
import type { AppState } from "@/shared/types/types";
import { useAppState } from "./useAppState";

const MOCK_STATE: AppState = {
  hinos: [],
  musicos: [],
  escalas: [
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
  ],
  indisponiveis: {},
  respostas: [],
};

afterEach(() => {
  vi.restoreAllMocks();
});

describe("useAppState", () => {
  it("carrega estado inicial e seleciona a primeira escala em ordem", async () => {
    vi.spyOn(api, "fetchState").mockResolvedValue(MOCK_STATE);

    const { result } = renderHook(() => useAppState(), {
      wrapper: TestQueryWrapper,
    });
    expect(result.current.loadState.status).toBe("loading");

    await waitFor(() => {
      expect(result.current.loadState.status).toBe("success");
    });
    expect(result.current.selectedDate).toBe("2026-12-20");
  });

  it("mantém a data escolhida enquanto ela existir e volta para a primeira se sumir", async () => {
    const spy = vi
      .spyOn(api, "fetchState")
      .mockResolvedValueOnce(MOCK_STATE)
      .mockResolvedValueOnce({
        ...MOCK_STATE,
        escalas: MOCK_STATE.escalas.slice(1),
      });

    const { result } = renderHook(() => useAppState(), {
      wrapper: TestQueryWrapper,
    });

    await waitFor(() => {
      expect(result.current.loadState.status).toBe("success");
    });

    act(() => {
      result.current.setSelectedDate("2026-12-27");
    });
    expect(result.current.selectedDate).toBe("2026-12-27");

    await act(async () => {
      await result.current.retry();
    });

    expect(spy).toHaveBeenCalledTimes(2);
    await waitFor(() => {
      expect(result.current.selectedDate).toBe("2026-12-20");
    });
  });

  it("trata erro inicial e recupera no retry", async () => {
    const spy = vi
      .spyOn(api, "fetchState")
      .mockRejectedValueOnce(new Error("Servidor indisponível"))
      .mockResolvedValueOnce(MOCK_STATE);

    const { result } = renderHook(() => useAppState(), {
      wrapper: TestQueryWrapper,
    });

    await waitFor(() => {
      expect(result.current.loadState).toEqual({
        status: "error",
        message: "Servidor indisponível",
      });
    });

    await act(async () => {
      await result.current.retry();
    });

    expect(spy).toHaveBeenCalledTimes(2);
    await waitFor(() => {
      expect(result.current.loadState.status).toBe("success");
    });
  });
});
