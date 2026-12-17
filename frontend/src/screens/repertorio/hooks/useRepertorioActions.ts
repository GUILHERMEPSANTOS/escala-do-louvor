"use client";

import { useMutation, useQueryClient } from "@tanstack/react-query";
import { APP_STATE_QUERY_KEY } from "@/shared/hooks/useAppState";
import { useUi } from "@/shared/context/UiContext";
import { criarHino, removerHino, salvarHino } from "../api/modificacoes";
import type { CriarHinoPayload, Hymn } from "../api/tipos";

export function useRepertorioActions() {
  const queryClient = useQueryClient();
  const { setActionError } = useUi();

  const onError = (cause: unknown): void => {
    setActionError(
      cause instanceof Error ? cause.message : "Algo deu errado. Tente novamente.",
    );
  };

  const salvarMutation = useMutation({
    mutationFn: (hino: Hymn) => salvarHino(hino),
    onMutate: () => setActionError(""),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: APP_STATE_QUERY_KEY }),
    onError,
  });

  const criarMutation = useMutation({
    mutationFn: (payload: CriarHinoPayload) => criarHino(payload),
    onMutate: () => setActionError(""),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: APP_STATE_QUERY_KEY }),
    onError,
  });

  const removerMutation = useMutation({
    mutationFn: (id: number) => removerHino(id),
    onMutate: () => setActionError(""),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: APP_STATE_QUERY_KEY }),
    onError,
  });

  return {
    busy:
      salvarMutation.isPending ||
      criarMutation.isPending ||
      removerMutation.isPending,
    salvar: (hino: Hymn) => salvarMutation.mutateAsync(hino),
    criar: (payload: CriarHinoPayload) => criarMutation.mutateAsync(payload),
    remover: (id: number) => removerMutation.mutateAsync(id),
  };
}
