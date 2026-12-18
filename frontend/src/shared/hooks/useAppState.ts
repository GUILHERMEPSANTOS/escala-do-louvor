"use client";

import { useCallback, useMemo, useState } from "react";
import { useQuery, useQueryClient } from "@tanstack/react-query";
import { fetchState } from "@/shared/lib/api";
import type { AppState } from "@/shared/types/types";

export const APP_STATE_QUERY_KEY = ["app-state"] as const;

export type LoadState =
  | { status: "loading" }
  | { status: "error"; message: string }
  | { status: "success"; data: AppState };

function pickDefaultDate(
  escalas: AppState["escalas"],
  current: string | null,
): string | null {
  if (current !== null && escalas.some((plan) => plan.date === current)) {
    return current;
  }
  const sorted = [...escalas].sort((a, b) => a.date.localeCompare(b.date));
  return sorted[0]?.date ?? null;
}

export function useAppState() {
  const queryClient = useQueryClient();
  const [selectedDateOverride, setSelectedDate] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [actionError, setActionError] = useState("");

  const query = useQuery({
    queryKey: APP_STATE_QUERY_KEY,
    queryFn: fetchState,
  });

  const loadState: LoadState = useMemo(() => {
    if (query.isPending) return { status: "loading" };
    if (query.isError) {
      return {
        status: "error",
        message:
          query.error instanceof Error
            ? query.error.message
            : "Não foi possível carregar os dados.",
      };
    }
    return { status: "success", data: query.data };
  }, [query.data, query.error, query.isError, query.isPending]);

  const selectedDate = useMemo(() => {
    if (loadState.status !== "success") return selectedDateOverride;
    return pickDefaultDate(loadState.data.escalas, selectedDateOverride);
  }, [loadState, selectedDateOverride]);

  const reload = useCallback(async (): Promise<void> => {
    await queryClient.invalidateQueries({ queryKey: APP_STATE_QUERY_KEY });
  }, [queryClient]);

  const retry = useCallback(async (): Promise<void> => {                      
    setActionError("");
    await query.refetch();
  }, [query]);

  const run = useCallback(async (action: () => Promise<void>): Promise<void> => {
    setBusy(true);
    setActionError("");
    try {
      await action();
    } catch (cause: unknown) {
      setActionError(
        cause instanceof Error ? cause.message : "Algo deu errado. Tente novamente.",
      );
    } finally {
      setBusy(false);
    }
  }, []);

  return {
    loadState,
    selectedDate,
    setSelectedDate,
    busy,
    actionError,
    reload,
    retry,
    run,
  };
}
