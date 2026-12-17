import { afterEach, describe, expect, it, vi } from "vitest";
import { assistantAsk, createHymn, extractProblemMessage, fetchState } from "./api";

afterEach(() => {
  vi.restoreAllMocks();
});

describe("extractProblemMessage", () => {
  it("extracts RFC 7807 message and detalhe fields", () => {
    expect(extractProblemMessage({ message: "Hino em uso." })).toBe("Hino em uso.");
    expect(extractProblemMessage({ detail: "Conflito de escala." })).toBe("Conflito de escala.");
  });

  it("extracts legacy error and validation errors dictionary", () => {
    expect(extractProblemMessage({ error: { message: "Erro legado" } })).toBe("Erro legado");
    expect(extractProblemMessage({ errors: { titulo: ["Título obrigatório"] } })).toBe(
      "Título obrigatório",
    );
  });

  it("returns empty string for non-object or empty payloads", () => {
    expect(extractProblemMessage(null)).toBe("");
    expect(extractProblemMessage("raw")).toBe("");
    expect(extractProblemMessage({})).toBe("");
  });
});

describe("api client", () => {
  it("returns parsed JSON on successful fetchState", async () => {
    const payload = {
      hinos: [],
      musicos: [],
      escalas: [],
      indisponiveis: {},
      respostas: [],
    };
    vi.stubGlobal(
      "fetch",
      vi.fn().mockResolvedValue(
        new Response(JSON.stringify(payload), {
          status: 200,
          headers: { "Content-Type": "application/json" },
        }),
      ),
    );

    await expect(fetchState()).resolves.toEqual(payload);
  });

  it("throws ProblemDetails message on HTTP error", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn().mockResolvedValue(
        new Response(JSON.stringify({ detail: "Hino já existe." }), {
          status: 409,
          headers: { "Content-Type": "application/json" },
        }),
      ),
    );

    await expect(
      createHymn({
        titulo: "Ele é exaltado",
        tomMusical: "G",
        tomReferencia: "G",
        letra: "",
        palavrasChave: [],
      }),
    ).rejects.toThrow("Hino já existe.");
  });

  it("throws fallback message when error body is not JSON", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn().mockResolvedValue(new Response("Internal Error", { status: 500 })),
    );

    await expect(assistantAsk("Conferir problemas")).rejects.toThrow(
      "Algo deu errado. Tente novamente.",
    );
  });

  it("propagates network errors", async () => {
    vi.stubGlobal("fetch", vi.fn().mockRejectedValue(new Error("Falha de rede")));

    await expect(fetchState()).rejects.toThrow("Falha de rede");
  });
});
