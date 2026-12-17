import { act, renderHook, waitFor } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { TestQueryWrapper } from "@/shared/test/TestProviders";
import { useAppState } from "./useAppState";
import * as api from "@/shared/lib/api";
import type { AppState } from "@/shared/types/types";

const MOCK_STATE: AppState = {
  hinos: [],
  musicos: [],
  escalas: [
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
  it("loads initial state and selects first plan date", async () => {
    vi.spyOn(api, "fetchState").mockResolvedValue(MOCK_STATE);

    const { result } = renderHook(() => useAppState(), { wrapper: TestQueryWrapper });
    expect(result.current.loadState.status).toBe("loading");

    await waitFor(() => {
      expect(result.current.loadState.status).toBe("success");
    });
    expect(result.current.selectedDate).toBe("2026-12-20");
  });

  it("handles initial error and recovers on retry", async () => {
    const spy = vi
      .spyOn(api, "fetchState")
      .mockRejectedValueOnce(new Error("Servidor indisponível"))
      .mockResolvedValueOnce(MOCK_STATE);

    const { result } = renderHook(() => useAppState(), { wrapper: TestQueryWrapper });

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
    expect(result.current.loadState.status).toBe("success");
  });

  it("captures errors thrown inside run()", async () => {
    vi.spyOn(api, "fetchState").mockResolvedValue(MOCK_STATE);
    const { result } = renderHook(() => useAppState(), { wrapper: TestQueryWrapper });

    await waitFor(() => {
      expect(result.current.loadState.status).toBe("success");
    });

    await act(async () => {
      await result.current.run(async () => {
        throw new Error("Falha ao salvar");
      });
    });

    expect(result.current.actionError).toBe("Falha ao salvar");
    expect(result.current.busy).toBe(false);
  });
});
