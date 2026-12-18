"use client";

import { useUi } from "@/shared/context/UiContext";
import { useModificacoes } from "@/shared/hooks/useModificacoes";
import { APP_STATE_QUERY_KEY } from "@/shared/lib/queryKeys";
import { aplicarSubstituto, registrarResposta } from "../api/modificacoes";
import type {
  AplicarSubstitutoPayload,
  RegistrarRespostaPayload,
} from "../api/tipos";

const INVALIDATE_APP_STATE = [APP_STATE_QUERY_KEY] as const;

export function useMinhaEscalaActions() {
  const { setActionError, showToast } = useUi();
  const limparErro = (): void => setActionError("");

  const responderMutation = useModificacoes({
    mutationFn: (payload: RegistrarRespostaPayload) =>
      registrarResposta(payload),
    invalidateQueryKeys: INVALIDATE_APP_STATE,
    onStart: limparErro,
    onErrorMessage: setActionError,
  });

  const substituirMutation = useModificacoes({
    mutationFn: (payload: AplicarSubstitutoPayload) =>
      aplicarSubstituto(payload),
    invalidateQueryKeys: INVALIDATE_APP_STATE,
    onStart: limparErro,
    onErrorMessage: setActionError,
    onSuccess: () => {
      showToast({ message: "Troca feita. A escala foi atualizada." });
    },
  });

  return {
    busy: responderMutation.isPending || substituirMutation.isPending,
    responder: async (payload: RegistrarRespostaPayload) => {
      const result = await responderMutation.mutateAsync(payload);
      return result.sugestao;
    },
    substituir: (payload: AplicarSubstitutoPayload) =>
      substituirMutation.mutateAsync(payload),
  };
}
