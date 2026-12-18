"use client";

import { useMemo } from "react";
import { useUi } from "@/shared/context/UiContext";
import type { AppState } from "@/shared/types/types";
import { pickDefaultDate } from "../utilidades";

export function useDataSelecionada(escalas: AppState["escalas"]) {
  const { selectedDate: uiDate, setSelectedDate } = useUi();

  const selectedDate = useMemo(
    () => pickDefaultDate(escalas, uiDate),
    [escalas, uiDate],
  );

  return {
    selectedDate,
    setSelectedDate,
  };
}
