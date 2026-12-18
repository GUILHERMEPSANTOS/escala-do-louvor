"use client";

import { useRouter } from "next/navigation";
import { useUi } from "@/shared/context/UiContext";
import { useModificacoes } from "@/shared/hooks/useModificacoes";
import { APP_STATE_QUERY_KEY } from "@/shared/lib/queryKeys";
import { buscarResumoWhatsApp } from "@/screens/dashboard/api/buscas";
import {
  atualizarEscala,
  exportarExcel,
  gerarEscalas,
} from "../api/modificacoes";
import type { GeneratePayload } from "../api/tipos";

const INVALIDATE_APP_STATE = [APP_STATE_QUERY_KEY] as const;

export function useEscalasActions() {
  const router = useRouter();
  const {
    setActionError,
    showToast,
    setSelectedDate,
    setShowGuided,
    setWhatsAppText,
  } = useUi();

  const limparErro = (): void => setActionError("");

  const gerarMutation = useModificacoes({
    mutationFn: (payload: GeneratePayload) => gerarEscalas(payload),
    invalidateQueryKeys: INVALIDATE_APP_STATE,
    onStart: limparErro,
    onErrorMessage: setActionError,
    onSuccess: ({ escalas }) => {
      if (escalas[0] !== undefined) setSelectedDate(escalas[0].date);
      setShowGuided(false);
      router.push("/escalas");
      showToast({
        message:
          "Escala montada. Confira os domingos e confirme quando estiver certo.",
      });
    },
  });

  const atualizarMutation = useModificacoes({
    mutationFn: ({
      date,
      patch,
    }: {
      date: string;
      patch: Record<string, unknown>;
    }) => atualizarEscala(date, patch),
    invalidateQueryKeys: INVALIDATE_APP_STATE,
    onStart: limparErro,
    onErrorMessage: setActionError,
  });

  const exportarMutation = useModificacoes({
    mutationFn: exportarExcel,
    onStart: limparErro,
    onErrorMessage: setActionError,
  });

  const whatsAppMutation = useModificacoes({
    mutationFn: buscarResumoWhatsApp,
    onStart: limparErro,
    onErrorMessage: setActionError,
    onSuccess: ({ text }) => setWhatsAppText(text),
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
