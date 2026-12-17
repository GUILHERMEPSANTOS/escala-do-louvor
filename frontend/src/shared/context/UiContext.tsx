"use client";

import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useState,
  type ReactNode,
} from "react";
import { useToast, type ToastState } from "@/shared/hooks/useToast";

export interface UiContextValue {
  selectedDate: string | null;
  setSelectedDate: (date: string | null) => void;
  showGuided: boolean;
  setShowGuided: (show: boolean) => void;
  actionError: string;
  setActionError: (message: string) => void;
  largeText: boolean;
  toggleLargeText: () => void;
  showTour: boolean;
  openTour: () => void;
  closeTour: () => void;
  whatsAppText: string | null;
  setWhatsAppText: (text: string | null) => void;
  toast: ToastState | null;
  showToast: (next: ToastState) => void;
  dismissToast: () => void;
}

const UiContext = createContext<UiContextValue | null>(null);

export function UiProvider({ children }: { children: ReactNode }) {
  const { toast, showToast, dismissToast } = useToast();
  const [selectedDate, setSelectedDate] = useState<string | null>(null);
  const [showGuided, setShowGuided] = useState(false);
  const [actionError, setActionError] = useState("");
  const [showTour, setShowTour] = useState(false);
  const [largeText, setLargeText] = useState(false);
  const [whatsAppText, setWhatsAppText] = useState<string | null>(null);

  useEffect(() => {
    if (window.localStorage.getItem("hinos-tour-done") !== "1") {
      setShowTour(true);
    }
    setLargeText(window.localStorage.getItem("hinos-large-text") === "1");
  }, []);

  const toggleLargeText = useCallback((): void => {
    setLargeText((current) => {
      const next = !current;
      window.localStorage.setItem("hinos-large-text", next ? "1" : "0");
      return next;
    });
  }, []);

  const openTour = useCallback((): void => setShowTour(true), []);

  const closeTour = useCallback((): void => {
    window.localStorage.setItem("hinos-tour-done", "1");
    setShowTour(false);
  }, []);

  return (
    <UiContext.Provider
      value={{
        selectedDate,
        setSelectedDate,
        showGuided,
        setShowGuided,
        actionError,
        setActionError,
        largeText,
        toggleLargeText,
        showTour,
        openTour,
        closeTour,
        whatsAppText,
        setWhatsAppText,
        toast,
        showToast,
        dismissToast,
      }}
    >
      {children}
    </UiContext.Provider>
  );
}

export function useUi(): UiContextValue {
  const ctx = useContext(UiContext);
  if (ctx === null) {
    throw new Error("useUi deve ser usado dentro de UiProvider.");
  }
  return ctx;
}
