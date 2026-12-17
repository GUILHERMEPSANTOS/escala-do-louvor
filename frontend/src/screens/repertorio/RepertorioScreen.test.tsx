import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { TestAppWrapper } from "@/shared/test/TestProviders";
import { RepertorioScreen } from "./index";
import * as api from "@/shared/lib/api";
import * as repertorioApi from "./api/modificacoes";
import type { AppState } from "@/shared/types/types";

vi.mock("next/navigation", () => ({
  useRouter: () => ({ push: vi.fn() }),
}));

const EMPTY_STATE: AppState = {
  hinos: [],
  musicos: [],
  escalas: [],
  indisponiveis: {},
  respostas: [],
};

const POPULATED_STATE: AppState = {
  ...EMPTY_STATE,
  hinos: [
    {
      id: 1,
      titulo: "Ele é exaltado",
      tomMusical: "G",
      tomReferencia: "G",
      letra: "",
      palavrasChave: ["exaltado"],
      vezesUsado: 2,
      ultimaDataUso: "2026-12-06",
    },
  ],
};

beforeEach(() => {
  window.localStorage.setItem("hinos-tour-done", "1");
});

afterEach(() => {
  vi.restoreAllMocks();
  window.localStorage.clear();
});

describe("RepertorioScreen", () => {
  it("renders empty message when there are no hinos", async () => {
    vi.spyOn(api, "fetchState").mockResolvedValue(EMPTY_STATE);

    render(
      <TestAppWrapper>
        <RepertorioScreen />
      </TestAppWrapper>,
    );

    await waitFor(() => {
      expect(screen.getByText("Nenhum hino cadastrado ainda.")).toBeInTheDocument();
    });
  });

  it("creates a new hymn when form is submitted", async () => {
    vi.spyOn(api, "fetchState").mockResolvedValue(POPULATED_STATE);
    const createSpy = vi
      .spyOn(repertorioApi, "criarHino")
      .mockResolvedValue(POPULATED_STATE.hinos[0]!);
    const user = userEvent.setup();

    render(
      <TestAppWrapper>
        <RepertorioScreen />
      </TestAppWrapper>,
    );

    await waitFor(() => {
      expect(screen.getByText("Ele é exaltado")).toBeInTheDocument();
    });

    const input = screen.getByLabelText("Novo hino");
    await user.type(input, "Grande é o Senhor");
    await user.click(screen.getByRole("button", { name: "Adicionar hino" }));

    expect(createSpy).toHaveBeenCalledWith({
      titulo: "Grande é o Senhor",
      tomMusical: "",
      tomReferencia: "",
      letra: "",
      palavrasChave: [],
    });
  });
});
