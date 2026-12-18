"use client";

import { useUi } from "@/shared/context/UiContext";
import { useModificacoes } from "@/shared/hooks/useModificacoes";
import { APP_STATE_QUERY_KEY } from "@/shared/lib/queryKeys";
import {
  criarMusico,
  definirIndisponiveis,
  removerMusico,
} from "../api/modificacoes";
import type { CriarMusicoPayload } from "../api/tipos";

const INVALIDATE_APP_STATE = [APP_STATE_QUERY_KEY] as const;

export function useEquipeActions() {
  const { setActionError } = useUi();
  const limparErro = (): void => setActionError("");

  const criarMutation = useModificacoes({
    mutationFn: (payload: CriarMusicoPayload) => criarMusico(payload),
    invalidateQueryKeys: INVALIDATE_APP_STATE,
    onStart: limparErro,
    onErrorMessage: setActionError,
  });

  const removerMutation = useModificacoes({
    mutationFn: (id: number) => removerMusico(id),
    invalidateQueryKeys: INVALIDATE_APP_STATE,
    onStart: limparErro,
    onErrorMessage: setActionError,
  });

  const indisponiveisMutation = useModificacoes({
    mutationFn: ({ musicoId, datas }: { musicoId: number; datas: string[] }) =>
      definirIndisponiveis(musicoId, datas),
    invalidateQueryKeys: INVALIDATE_APP_STATE,
    onStart: limparErro,
    onErrorMessage: setActionError,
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
