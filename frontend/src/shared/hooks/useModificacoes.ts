"use client";

import {
  useMutation,
  useQueryClient,
  type QueryKey,
  type UseMutationOptions,
  type UseMutationResult,
} from "@tanstack/react-query";

const DEFAULT_MUTATION_ERROR = "Algo deu errado. Tente novamente.";

export function formatMutationError(
  cause: unknown,
  fallback: string = DEFAULT_MUTATION_ERROR,
): string {
  return cause instanceof Error ? cause.message : fallback;
}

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

export function useModificacoes<
  TData = unknown,
  TError = Error,
  TVariables = void,
  TContext = unknown,
>(
  options: UseModificacoesOptions<TData, TError, TVariables, TContext>,
): UseModificacoesResult<TData, TError, TVariables, TContext> {
  const {
    invalidateQueryKeys,
    fallbackErrorMessage = DEFAULT_MUTATION_ERROR,
    onStart,
    onErrorMessage,
    onMutate,
    onSuccess,
    onError,
    onSettled,
    ...mutationOptions
  } = options;

  const queryClient = useQueryClient();

  const mutation = useMutation<TData, TError, TVariables, TContext | undefined>({
    ...mutationOptions,
    ...(onMutate !== undefined
      ? {
          onMutate: async (variables, context) => {
            onStart?.(variables);
            return await onMutate(variables, context);
          },
        }
      : onStart !== undefined
        ? {
            onMutate: (variables) => {
              onStart(variables);
              return undefined;
            },
          }
        : {}),
    onSuccess: async (data, variables, onMutateResult, context) => {
      if (invalidateQueryKeys !== undefined && invalidateQueryKeys.length > 0) {
        await Promise.all(
          invalidateQueryKeys.map((queryKey) =>
            queryClient.invalidateQueries({ queryKey }),
          ),
        );
      }
      if (onSuccess !== undefined) {
        await onSuccess(data, variables, onMutateResult, context);
      }
    },
    onError: async (error, variables, onMutateResult, context) => {
      onErrorMessage?.(
        formatMutationError(error, fallbackErrorMessage),
        error,
        variables,
      );
      if (onError !== undefined) {
        await onError(error, variables, onMutateResult, context);
      }
    },
    ...(onSettled !== undefined
      ? {
          onSettled: async (data, error, variables, onMutateResult, context) => {
            await onSettled(data, error, variables, onMutateResult, context);
          },
        }
      : {}),
  });

  const errorMessage = mutation.isError
    ? formatMutationError(mutation.error, fallbackErrorMessage)
    : null;

  return {
    ...mutation,
    errorMessage,
  };
}
