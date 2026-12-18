import type { UseQueryResult } from "@tanstack/react-query";
import type { LoadState } from "./useBuscas.tipos";

export const DEFAULT_BUSCA_ERROR = "Não foi possível carregar os dados.";

export function resolveLoadState<TData, TError>(
  query: UseQueryResult<TData, TError>,
  fallbackErrorMessage: string,
): LoadState<TData> {
  if (query.isPending) {
    return { status: "loading" };
  }
  if (query.isError) {
    return {
      status: "error",
      message:
        query.error instanceof Error
          ? query.error.message
          : fallbackErrorMessage,
    };
  }
  return { status: "success", data: query.data };
}
