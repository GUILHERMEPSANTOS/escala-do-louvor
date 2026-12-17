"use client";

import { useCallback, useEffect, useState } from "react";
import { fetchState } from "@/shared/lib/api";
import type { AppState } from "@/shared/types/types";

export type LoadState =
  | { status: "loading" }
  | { status: "error"; message: string }
  | { status: "success"; data: AppState };

function pickDefaultDate(escalas: AppState["escalas"], current: string | null): string | null {
  if (current !== null && escalas.some((plan) => plan.date === current)) {
    return current;
  }
  const sorted = [...escalas].sort((a, b) => a.date.localeCompare(b.date));
  return sorted[0]?.date ?? null;
}

export function useAppState() {
  const [loadState, setLoadState] = useState<LoadState>({ status: "loading" });
  const [selectedDate, setSelectedDate] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [actionError, setActionError] = useState("");

  const loadInitial = useCallback(async (): Promise<void> => {
    setLoadState({ status: "loading" });
    setActionError("");
    try {
      const next = await fetchState();
      setLoadState({ status: "success", data: next });
      setSelectedDate((current) => pickDefaultDate(next.escalas, current));
    } catch (cause: unknown) {
      setLoadState({
        status: "error",
        message:
          cause instanceof Error
            ? cause.message
            : "Não foi possível carregar os dados.",
      });
    }
  }, []);

  const reload = useCallback(async (): Promise<void> => {
    const next = await fetchState();
    setLoadState({ status: "success", data: next });
    setSelectedDate((current) => pickDefaultDate(next.escalas, current));
  }, []);

  useEffect(() => {
    let cancelled = false;
    fetchState()
      .then((next) => {
        if (cancelled) return;
        setLoadState({ status: "success", data: next });
        setSelectedDate((current) => pickDefaultDate(next.escalas, current));
      })
      .catch((cause: unknown) => {
        if (cancelled) return;
        setLoadState({
          status: "error",
          message:
            cause instanceof Error
              ? cause.message
              : "Não foi possível carregar os dados.",
        });
      });
    return () => {
      cancelled = true;
    };
  }, []);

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
    retry: loadInitial,
    run,
  };
}
