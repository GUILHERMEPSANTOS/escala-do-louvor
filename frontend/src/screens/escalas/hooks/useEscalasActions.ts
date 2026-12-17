"use client";

import { useRouter } from "next/navigation";
import { useMutation, useQueryClient } from "@tanstack/react-query";
import { APP_STATE_QUERY_KEY } from "@/shared/hooks/useAppState";
import { useUi } from "@/shared/context/UiContext";
import {
  atualizarEscala,
  exportarExcel,
  gerarEscalas,
} from "../api/modificacoes";
import { buscarResumoWhatsApp } from "@/screens/dashboard/api/buscas";
import type { GeneratePayload } from "../api/tipos";

export function useEscalasActions() {
  const router = useRouter();
  const queryClient = useQueryClient();
  const { setActionError, showToast, setSelectedDate, setShowGuided, setWhatsAppText } =
    useUi();

  const onError = (cause: unknown): void => {
    setActionError(
      cause instanceof Error ? cause.message : "Algo deu errado. Tente novamente.",
    );
  };

  const gerarMutation = useMutation({
    mutationFn: (payload: GeneratePayload) => gerarEscalas(payload),
    onMutate: () => setActionError(""),
    onSuccess: async ({ escalas }) => {
      await queryClient.invalidateQueries({ queryKey: APP_STATE_QUERY_KEY });
      if (escalas[0] !== undefined) setSelectedDate(escalas[0].date);
      setShowGuided(false);
      router.push("/escalas");
      showToast({
        message: "Escala montada. Confira os domingos e confirme quando estiver certo.",
      });
    },
    onError,
  });

  const atualizarMutation = useMutation({
    mutationFn: ({ date, patch }: { date: string; patch: Record<string, unknown> }) =>
      atualizarEscala(date, patch),
    onMutate: () => setActionError(""),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: APP_STATE_QUERY_KEY });
    },
    onError,
  });

  const exportarMutation = useMutation({
    mutationFn: exportarExcel,
    onMutate: () => setActionError(""),
    onError,
  });

  const whatsAppMutation = useMutation({
    mutationFn: buscarResumoWhatsApp,
    onMutate: () => setActionError(""),
    onSuccess: ({ text }) => setWhatsAppText(text),
    onError,
  });

  return {
    busy:
      gerarMutation.isPending ||
      atualizarMutation.isPending ||
      exportarMutation.isPending ||
      whatsAppMutation.isPending,
    gerar: (payload: GeneratePayload) => gerarMutation.mutateAsync(payload),
    atualizar: (date: string, patch: Record<string, unknown>) =>
      atualizarMutation.mutateAsync({ date, patch }),
    exportar: (datas: string[]) => exportarMutation.mutateAsync(datas),
    abrirWhatsApp: (date: string) => whatsAppMutation.mutateAsync(date),
  };
}
