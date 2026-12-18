"use client";

import { useCallback, useMemo, useState } from "react";
import { fetchState } from "@/shared/lib/api";
import { APP_STATE_QUERY_KEY } from "@/shared/lib/queryKeys";
import type { AppState } from "@/shared/types/types";
import { useBuscas, type LoadState as GenericLoadState } from "./useBuscas";

export type LoadState = GenericLoadState<AppState>;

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
  const [selectedDateOverride, setSelectedDate] = useState<string | null>(null);

  const query = useBuscas({
    queryKey: APP_STATE_QUERY_KEY,
    queryFn: fetchState,
    fallbackErrorMessage: "Não foi possível carregar os dados.",
  });

  const selectedDate = useMemo(() => {
    if (query.loadState.status !== "success") return selectedDateOverride;
    return pickDefaultDate(query.loadState.data.escalas, selectedDateOverride);
  }, [query.loadState, selectedDateOverride]);

  const retry = useCallback(async (): Promise<void> => {
    await query.refetch();
  }, [query]);

  return {
    loadState: query.loadState,
    selectedDate,
    setSelectedDate,
    retry,
  };
}
