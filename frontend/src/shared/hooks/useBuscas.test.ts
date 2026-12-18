import { act, renderHook, waitFor } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { TestQueryWrapper } from "@/shared/test/TestProviders";
import { useBuscas } from "./useBuscas";

afterEach(() => {
  vi.restoreAllMocks();
});

describe("useBuscas", () => {
  it("transita de loading para success com dados tipados", async () => {
    const queryFn = vi.fn().mockResolvedValue({ total: 3 });

    const { result } = renderHook(
      () =>
        useBuscas({
          queryKey: ["teste-sucesso"],
          queryFn,
        }),
      { wrapper: TestQueryWrapper },
    );

    expect(result.current.isPending).toBe(true);
    expect(result.current.loadState).toEqual({ status: "loading" });

    await waitFor(() => {
      expect(result.current.isSuccess).toBe(true);
    });

    expect(result.current.data).toEqual({ total: 3 });
    expect(result.current.loadState).toEqual({
      status: "success",
      data: { total: 3 },
    });
  });

  it("expõe erro amigável e recupera após refetch", async () => {
    const queryFn = vi
      .fn<() => Promise<{ ok: boolean }>>()
      .mockRejectedValueOnce(new Error("Servidor indisponível"))
      .mockResolvedValueOnce({ ok: true });

    const { result } = renderHook(
      () =>
        useBuscas({
          queryKey: ["teste-retry"],
          queryFn,
        }),
      { wrapper: TestQueryWrapper },
    );

    await waitFor(() => {
      expect(result.current.loadState).toEqual({
        status: "error",
        message: "Servidor indisponível",
      });
    });

    await act(async () => {
      await result.current.refetch();
    });

    expect(queryFn).toHaveBeenCalledTimes(2);
    await waitFor(() => {
      expect(result.current.loadState).toEqual({
        status: "success",
        data: { ok: true },
      });
    });
  });

  it("usa fallbackErrorMessage quando o erro não é instância de Error", async () => {
    const queryFn = vi.fn().mockRejectedValue("falha-desconhecida");

    const { result } = renderHook(
      () =>
        useBuscas({
          queryKey: ["teste-fallback"],
          queryFn,
          fallbackErrorMessage: "Falha ao carregar.",
        }),
      { wrapper: TestQueryWrapper },
    );

    await waitFor(() => {
      expect(result.current.loadState).toEqual({
        status: "error",
        message: "Falha ao carregar.",
      });
    });
  });
});
