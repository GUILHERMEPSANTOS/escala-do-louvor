import type {
  QueryKey,
  UseMutationOptions,
  UseMutationResult,
} from "@tanstack/react-query";

export interface UseModificacoesOptions<
  TData = unknown,
  TError = Error,
  TVariables = void,
  TContext = unknown,
> extends UseMutationOptions<TData, TError, TVariables, TContext | undefined> {
  invalidateQueryKeys?: readonly QueryKey[];
  fallbackErrorMessage?: string;
  onStart?: (variables: TVariables) => void;
  onErrorMessage?: (
    message: string,
    error: TError,
    variables: TVariables,
  ) => void;
}

export type UseModificacoesResult<
  TData = unknown,
  TError = Error,
  TVariables = void,
  TContext = unknown,
> = UseMutationResult<TData, TError, TVariables, TContext | undefined> & {
  errorMessage: string | null;
};
