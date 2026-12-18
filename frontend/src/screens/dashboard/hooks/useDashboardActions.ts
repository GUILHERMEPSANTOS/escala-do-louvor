"use client";

import { useQueryClient } from "@tanstack/react-query";
import { useUi } from "@/shared/context/UiContext";
import { useModificacoes } from "@/shared/hooks/useModificacoes";
import { formatDate } from "@/shared/lib/format";
import { APP_STATE_QUERY_KEY } from "@/shared/lib/queryKeys";
import { atualizarEscala } from "@/screens/escalas/api/modificacoes";
import { aplicarSubstituto } from "@/screens/minha-escala/api/modificacoes";
import { buscarResumoWhatsApp } from "../api/buscas";
import type { Problem } from "../api/tipos";

const INVALIDATE_APP_STATE = [APP_STATE_QUERY_KEY] as const;

export function useDashboardActions() {
  const queryClient = useQueryClient();
  const { setActionError, showToast, setWhatsAppText } = useUi();

  const limparErro = (): void => setActionError("");

  const confirmarMutation = useModificacoes({
    mutationFn: (date: string) => atualizarEscala(date, { status: "confirmed" }),
    invalidateQueryKeys: INVALIDATE_APP_STATE,
    onStart: limparErro,
    onErrorMessage: setActionError,
    onSuccess: (_data, date) => {
      showToast({
        message: `Domingo ${formatDate(date)} confirmado.`,
        undo: async () => {
          await atualizarEscala(date, { status: "draft" });
          await queryClient.invalidateQueries({ queryKey: APP_STATE_QUERY_KEY });
        },
      });
    },
  });

  const whatsAppMutation = useModificacoes({
    mutationFn: buscarResumoWhatsApp,
    onStart: limparErro,
    onErrorMessage: setActionError,
    onSuccess: ({ text }) => setWhatsAppText(text),
  });

  const substituirMutation = useModificacoes({
    mutationFn: aplicarSubstituto,
    invalidateQueryKeys: INVALIDATE_APP_STATE,
    onStart: limparErro,
    onErrorMessage: setActionError,
    onSuccess: () => {
      showToast({ message: "Troca feita. A escala foi atualizada." });
    },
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
