export const DEFAULT_MUTATION_ERROR = "Algo deu errado. Tente novamente.";

export function formatMutationError(
  cause: unknown,
  fallback: string = DEFAULT_MUTATION_ERROR,
): string {
  return cause instanceof Error ? cause.message : fallback;
}
