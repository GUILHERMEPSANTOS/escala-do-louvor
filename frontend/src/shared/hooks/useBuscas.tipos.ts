import type {
  QueryKey,
  UseQueryOptions,
  UseQueryResult,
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
