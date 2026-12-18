"use client";

import { useCallback } from "react";
import {
  useQuery,
  useQueryClient,
  type QueryKey,
  type UseQueryOptions,
  type UseQueryResult,
} from "@tanstack/react-query";

export type LoadState<TData> =
  | { status: "loading" }
  | { status: "error"; message: string }
  | { status: "success"; data: TData };

export interface UseBuscasOptions<
  TQueryFnData,
  TError = Error,
  TData = TQueryFnData,
  TQueryKey extends QueryKey = QueryKey,
> extends UseQueryOptions<TQueryFnData, TError, TData, TQueryKey> {
  fallbackErrorMessage?: string;
}

export type UseBuscasResult<TData, TError = Error> = UseQueryResult<
  TData,
  TError
> & {
  loadState: LoadState<TData>;
  invalidate: () => Promise<void>;
};

const DEFAULT_FALLBACK_ERROR = "Não foi possível carregar os dados.";

function resolveLoadState<TData, TError>(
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

export function useBuscas<
  TQueryFnData,
  TError = Error,
  TData = TQueryFnData,
  TQueryKey extends QueryKey = QueryKey,
>(
  options: UseBuscasOptions<TQueryFnData, TError, TData, TQueryKey>,
): UseBuscasResult<TData, TError> {
  const { fallbackErrorMessage = DEFAULT_FALLBACK_ERROR, ...queryOptions } =
    options;
  const queryClient = useQueryClient();
  const query = useQuery(queryOptions);

  const loadState = resolveLoadState(query, fallbackErrorMessage);

  const invalidate = useCallback(async (): Promise<void> => {
    await queryClient.invalidateQueries({ queryKey: queryOptions.queryKey });
  }, [queryClient, queryOptions.queryKey]);

  return {
    ...query,
    loadState,
    invalidate,
  };
}
