"use client";

import { useMutation, useQueryClient } from "@tanstack/react-query";
import { APP_STATE_QUERY_KEY } from "@/shared/hooks/useAppState";
import { useUi } from "@/shared/context/UiContext";
import { formatDate } from "@/shared/lib/format";
import { buscarResumoWhatsApp } from "../api/buscas";
import { atualizarEscala } from "@/screens/escalas/api/modificacoes";
import { aplicarSubstituto } from "@/screens/minha-escala/api/modificacoes";
import type { Problem } from "../api/tipos";

export function useDashboardActions() {
  const queryClient = useQueryClient();
  const { setActionError, showToast, setWhatsAppText } = useUi();

  const onError = (cause: unknown): void => {
    setActionError(
      cause instanceof Error ? cause.message : "Algo deu errado. Tente novamente.",
    );
  };

  const confirmarMutation = useMutation({
    mutationFn: (date: string) => atualizarEscala(date, { status: "confirmed" }),
    onMutate: () => setActionError(""),
    onSuccess: async (_data, date) => {
      await queryClient.invalidateQueries({ queryKey: APP_STATE_QUERY_KEY });
      showToast({
        message: `Domingo ${formatDate(date)} confirmado.`,
        undo: async () => {
          await atualizarEscala(date, { status: "draft" });
          await queryClient.invalidateQueries({ queryKey: APP_STATE_QUERY_KEY });
        },
      });
    },
    onError,
  });

  const whatsAppMutation = useMutation({
    mutationFn: buscarResumoWhatsApp,
    onMutate: () => setActionError(""),
    onSuccess: ({ text }) => setWhatsAppText(text),
    onError,
  });

  const substituirMutation = useMutation({
    mutationFn: aplicarSubstituto,
    onMutate: () => setActionError(""),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: APP_STATE_QUERY_KEY });
      showToast({ message: "Troca feita. A escala foi atualizada." });
    },
    onError,
  });

  const corrigirProblema = async (problema: Problem): Promise<void> => {
    const correcao = problema.correcao;
    if (correcao === null) return;
    if (correcao.kind === "confirm-plan") {
      await confirmarMutation.mutateAsync(correcao.date);
      return;
    }
    if (correcao.instrumento !== undefined && correcao.musicoId !== undefined) {
      await substituirMutation.mutateAsync({
        date: correcao.date,
        instrumento: correcao.instrumento,
        musicoId: correcao.musicoId,
      });
    }
  };

  return {
    busy:
      confirmarMutation.isPending ||
      whatsAppMutation.isPending ||
      substituirMutation.isPending,
    confirmarDomingo: (date: string) => confirmarMutation.mutateAsync(date),
    abrirWhatsApp: (date: string) => whatsAppMutation.mutateAsync(date),
    corrigirProblema,
  };
}
