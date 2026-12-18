import { act, renderHook, waitFor } from "@testing-library/react";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { createElement, type ReactNode } from "react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { TestQueryWrapper } from "@/shared/test/TestProviders";
import { useModificacoes } from "./useModificacoes";

afterEach(() => {
  vi.restoreAllMocks();
});

function createWrapperWithClient() {
  const client = new QueryClient({
    defaultOptions: {
      queries: { retry: false },
      mutations: { retry: false },
    },
  });
  function Wrapper({ children }: { children: ReactNode }) {
    return createElement(QueryClientProvider, { client }, children);
  }
  return { client, Wrapper };
}

describe("useModificacoes", () => {
  it("expõe data no sucesso e invalida queryKeys configuradas", async () => {
    const { client, Wrapper } = createWrapperWithClient();
    const invalidateSpy = vi.spyOn(client, "invalidateQueries");
    const onSuccess = vi.fn();

    const { result } = renderHook(
      () =>
        useModificacoes({
          mutationFn: async (nome: string) => ({ criado: nome }),
          invalidateQueryKeys: [["app-state"]],
          onSuccess,
        }),
      { wrapper: Wrapper },
    );

    await act(async () => {
      const response = await result.current.mutateAsync("Maria");
      expect(response).toEqual({ criado: "Maria" });
    });

    await waitFor(() => {
      expect(result.current.isSuccess).toBe(true);
    });

    expect(result.current.data).toEqual({ criado: "Maria" });
    expect(result.current.errorMessage).toBeNull();
    expect(invalidateSpy).toHaveBeenCalledWith({ queryKey: ["app-state"] });
    expect(onSuccess).toHaveBeenCalledTimes(1);
  });

  it("converte erro em mensagem amigável (Error e não-Error) e não invalida queries", async () => {
    const { client, Wrapper } = createWrapperWithClient();
    const invalidateSpy = vi.spyOn(client, "invalidateQueries");
    const onErrorMessage = vi.fn();
    const onError = vi.fn();

    const { result } = renderHook(
      () =>
        useModificacoes({
          mutationFn: async (tipo: "error" | "string") => {
            if (tipo === "error") {
              throw new Error("Falha ao salvar");
            }
            throw "erro-bruto";
          },
          invalidateQueryKeys: [["app-state"]],
          fallbackErrorMessage: "Erro padrão amigável.",
          onErrorMessage,
          onError,
        }),
      { wrapper: Wrapper },
    );

    await act(async () => {
      await expect(result.current.mutateAsync("error")).rejects.toThrow(
        "Falha ao salvar",
      );
    });

    await waitFor(() => {
      expect(result.current.errorMessage).toBe("Falha ao salvar");
    });

    expect(onErrorMessage).toHaveBeenLastCalledWith(
      "Falha ao salvar",
      expect.any(Error),
      "error",
    );
    expect(onError).toHaveBeenCalledTimes(1);
    expect(invalidateSpy).not.toHaveBeenCalled();

    await act(async () => {
      await expect(result.current.mutateAsync("string")).rejects.toBe(
        "erro-bruto",
      );
    });

    await waitFor(() => {
      expect(result.current.errorMessage).toBe("Erro padrão amigável.");
    });
    expect(invalidateSpy).not.toHaveBeenCalled();
  });

  it("chama onStart para limpar erro anterior e compõe com onMutate e onSettled", async () => {
    const eventos: string[] = [];

    const { result } = renderHook(
      () =>
        useModificacoes({
          mutationFn: async () => {
            eventos.push("mutationFn");
          },
          onStart: () => {
            eventos.push("onStart");
          },
          onMutate: () => {
            eventos.push("onMutate");
          },
          onSettled: () => {
            eventos.push("onSettled");
          },
        }),
      { wrapper: TestQueryWrapper },
    );

    await act(async () => {
      await result.current.mutateAsync();
    });

    expect(eventos).toEqual([
      "onStart",
      "onMutate",
      "mutationFn",
      "onSettled",
    ]);
  });

  it("suporta operação void sem exigir retorno", async () => {
    const exportar = vi.fn().mockResolvedValue(undefined);

    const { result } = renderHook(
      () =>
        useModificacoes({
          mutationFn: async (datas: string[]): Promise<void> => {
            await exportar(datas);
          },
        }),
      { wrapper: TestQueryWrapper },
    );

    await act(async () => {
      await result.current.mutateAsync(["2026-12-20"]);
    });

    expect(exportar).toHaveBeenCalledWith(["2026-12-20"]);
    await waitFor(() => {
      expect(result.current.isSuccess).toBe(true);
    });
  });
});
