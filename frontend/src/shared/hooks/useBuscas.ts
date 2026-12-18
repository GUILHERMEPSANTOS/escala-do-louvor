"use client";

import { useCallback } from "react";
import { useQuery, useQueryClient, type QueryKey } from "@tanstack/react-query";
import type { UseBuscasOptions, UseBuscasResult } from "./useBuscas.tipos";
import { DEFAULT_BUSCA_ERROR, resolveLoadState } from "./useBuscas.utilidades";

export function useBuscas<
  TQueryFnData,
  TError = Error,
  TData = TQueryFnData,
  TQueryKey extends QueryKey = QueryKey,
>(
  options: UseBuscasOptions<TQueryFnData, TError, TData, TQueryKey>,
): UseBuscasResult<TData, TError> {
  const { fallbackErrorMessage = DEFAULT_BUSCA_ERROR, ...queryOptions } =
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
