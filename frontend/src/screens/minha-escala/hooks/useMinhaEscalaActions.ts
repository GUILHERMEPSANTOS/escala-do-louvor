"use client";

import { useMutation, useQueryClient } from "@tanstack/react-query";
import { APP_STATE_QUERY_KEY } from "@/shared/hooks/useAppState";
import { useUi } from "@/shared/context/UiContext";
import { aplicarSubstituto, registrarResposta } from "../api/modificacoes";
import type {
  AplicarSubstitutoPayload,
  RegistrarRespostaPayload,
} from "../api/tipos";

export function useMinhaEscalaActions() {
  const queryClient = useQueryClient();
  const { setActionError, showToast } = useUi();

  const onError = (cause: unknown): void => {
    setActionError(
      cause instanceof Error ? cause.message : "Algo deu errado. Tente novamente.",
    );
  };

  const responderMutation = useMutation({
    mutationFn: (payload: RegistrarRespostaPayload) => registrarResposta(payload),
    onMutate: () => setActionError(""),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: APP_STATE_QUERY_KEY });
    },
    onError,
  });

  const substituirMutation = useMutation({
    mutationFn: (payload: AplicarSubstitutoPayload) => aplicarSubstituto(payload),
    onMutate: () => setActionError(""),
    onSuccess: async () => {
      await queryClient.invalidateQueries({ queryKey: APP_STATE_QUERY_KEY });
      showToast({ message: "Troca feita. A escala foi atualizada." });
    },
    onError,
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
