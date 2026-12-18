import { describe, expect, it } from "vitest";
import {
  DEFAULT_MUTATION_ERROR,
  formatMutationError,
} from "./useModificacoes.utilidades";

describe("formatMutationError", () => {
  it("retorna a mensagem quando o erro é instância de Error", () => {
    expect(formatMutationError(new Error("Falha ao salvar"))).toBe(
      "Falha ao salvar",
    );
  });

  it("retorna o fallback padrão quando o erro não é Error", () => {
    expect(formatMutationError("erro-desconhecido")).toBe(
      DEFAULT_MUTATION_ERROR,
    );
    expect(formatMutationError(null)).toBe(DEFAULT_MUTATION_ERROR);
  });

  it("permite sobrescrever a mensagem de fallback", () => {
    expect(formatMutationError(42, "Erro customizado")).toBe(
      "Erro customizado",
    );
  });
});
