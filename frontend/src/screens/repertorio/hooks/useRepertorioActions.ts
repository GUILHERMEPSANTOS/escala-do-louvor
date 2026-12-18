"use client";

import { useUi } from "@/shared/context/UiContext";
import { useModificacoes } from "@/shared/hooks/useModificacoes";
import { APP_STATE_QUERY_KEY } from "@/shared/lib/queryKeys";
import { criarHino, removerHino, salvarHino } from "../api/modificacoes";
import type { CriarHinoPayload, Hymn } from "../api/tipos";

const INVALIDATE_APP_STATE = [APP_STATE_QUERY_KEY] as const;

export function useRepertorioActions() {
  const { setActionError } = useUi();
  const limparErro = (): void => setActionError("");

  const salvarMutation = useModificacoes({
    mutationFn: (hino: Hymn) => salvarHino(hino),
    invalidateQueryKeys: INVALIDATE_APP_STATE,
    onStart: limparErro,
    onErrorMessage: setActionError,
  });

  const criarMutation = useModificacoes({
    mutationFn: (payload: CriarHinoPayload) => criarHino(payload),
    invalidateQueryKeys: INVALIDATE_APP_STATE,
    onStart: limparErro,
    onErrorMessage: setActionError,
  });

  const removerMutation = useModificacoes({
    mutationFn: (id: number) => removerHino(id),
    invalidateQueryKeys: INVALIDATE_APP_STATE,
    onStart: limparErro,
    onErrorMessage: setActionError,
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
