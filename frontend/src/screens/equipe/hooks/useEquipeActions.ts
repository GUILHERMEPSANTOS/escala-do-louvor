"use client";

import { useMutation, useQueryClient } from "@tanstack/react-query";
import { APP_STATE_QUERY_KEY } from "@/shared/hooks/useAppState";
import { useUi } from "@/shared/context/UiContext";
import {
  criarMusico,
  definirIndisponiveis,
  removerMusico,
} from "../api/modificacoes";
import type { CriarMusicoPayload } from "../api/tipos";

export function useEquipeActions() {
  const queryClient = useQueryClient();
  const { setActionError } = useUi();

  const onError = (cause: unknown): void => {
    setActionError(
      cause instanceof Error ? cause.message : "Algo deu errado. Tente novamente.",
    );
  };

  const criarMutation = useMutation({
    mutationFn: (payload: CriarMusicoPayload) => criarMusico(payload),
    onMutate: () => setActionError(""),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: APP_STATE_QUERY_KEY }),
    onError,
  });

  const removerMutation = useMutation({
    mutationFn: (id: number) => removerMusico(id),
    onMutate: () => setActionError(""),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: APP_STATE_QUERY_KEY }),
    onError,
  });

  const indisponiveisMutation = useMutation({
    mutationFn: ({ musicoId, datas }: { musicoId: number; datas: string[] }) =>
      definirIndisponiveis(musicoId, datas),
    onMutate: () => setActionError(""),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: APP_STATE_QUERY_KEY }),
    onError,
  });

  return {
    busy:
      criarMutation.isPending ||
      removerMutation.isPending ||
      indisponiveisMutation.isPending,
    criar: (payload: CriarMusicoPayload) => criarMutation.mutateAsync(payload),
    remover: (id: number) => removerMutation.mutateAsync(id),
    definirIndisponiveis: (musicoId: number, datas: string[]) =>
      indisponiveisMutation.mutateAsync({ musicoId, datas }),
  };
}
