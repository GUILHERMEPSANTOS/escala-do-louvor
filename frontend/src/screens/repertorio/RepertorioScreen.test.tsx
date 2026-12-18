import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { TestAppWrapper } from "@/shared/test/TestProviders";
import * as api from "@/shared/lib/api";
import type { AppState } from "@/shared/types/types";
import * as repertorioApi from "./api/modificacoes";
import { RepertorioScreen } from "./index";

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
      palavrasChave: ["poder", "exaltação"],
      vezesUsado: 4,
      ultimaDataUso: "2026-12-14",
    },
    {
      id: 2,
      titulo: "Vem cantar louvores",
      tomMusical: "",
      tomReferencia: "C",
      letra: "",
      palavrasChave: [],
      vezesUsado: 0,
      ultimaDataUso: null,
    },
  ],
  escalas: [
    {
      date: "2099-01-10",
      palavraDoLider: "Fé",
      hinosIds: [1, 999],
      alocacoes: {},
      status: "confirmed",
    },
    {
      date: "2020-01-05",
      palavraDoLider: "Graça",
      hinosIds: [2, 1],
      alocacoes: {},
      status: "draft",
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
  it("exibe estado vazio no repertório e na linha do tempo quando não há dados", async () => {
    vi.spyOn(api, "fetchState").mockResolvedValue(EMPTY_STATE);
    const user = userEvent.setup();

    render(
      <TestAppWrapper>
        <RepertorioScreen />
      </TestAppWrapper>,
    );

    await waitFor(() => {
      expect(
        screen.getByText("Nenhum hino cadastrado ainda."),
      ).toBeInTheDocument();
    });
    expect(
      screen.getByRole("button", { name: "Adicionar hino" }),
    ).toBeInTheDocument();

    await user.click(screen.getByRole("button", { name: "Uso nas escalas" }));
    expect(screen.getByText("Nenhuma escala montada ainda.")).toBeInTheDocument();
  });

  it("exibe itens em leitura limpa sem inputs abertos e destaca tom pendente", async () => {
    vi.spyOn(api, "fetchState").mockResolvedValue(POPULATED_STATE);

    render(
      <TestAppWrapper>
        <RepertorioScreen />
      </TestAppWrapper>,
    );

    await waitFor(() => {
      expect(screen.getByText("Ele é exaltado")).toBeInTheDocument();
    });

    expect(screen.queryByRole("textbox")).not.toBeInTheDocument();
    expect(screen.getByText("Referência: G")).toBeInTheDocument();
    expect(screen.getByText("Equipe: G")).toBeInTheDocument();
    expect(screen.getByText("Equipe: a definir")).toBeInTheDocument();
    expect(screen.getByText("poder")).toBeInTheDocument();
    expect(
      screen.getByText(/cantado 4× · último uso em 14\/12\/2026/),
    ).toBeInTheDocument();
  });

  it("edita um hino inline: cancelar não chama API e salvar envia payload atual", async () => {
    vi.spyOn(api, "fetchState").mockResolvedValue(POPULATED_STATE);
    const saveSpy = vi
      .spyOn(repertorioApi, "salvarHino")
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

    const editButtons = screen.getAllByRole("button", { name: "Editar" });
    await user.click(editButtons[0]!);

    const tomInput = screen.getByLabelText("Tom da equipe");
    await user.clear(tomInput);
    await user.type(tomInput, "A");
    await user.click(screen.getByRole("button", { name: "Cancelar" }));

    expect(saveSpy).not.toHaveBeenCalled();
    expect(screen.queryByLabelText("Tom da equipe")).not.toBeInTheDocument();

    await user.click(screen.getAllByRole("button", { name: "Editar" })[0]!);
    const tomInputAgain = screen.getByLabelText("Tom da equipe");
    await user.clear(tomInputAgain);
    await user.type(tomInputAgain, "A");
    const keywordsInput = screen.getByLabelText(
      "Palavras-chave (separadas por vírgula)",
    );
    await user.clear(keywordsInput);
    await user.type(keywordsInput, "glória, louvor");
    await user.click(screen.getByRole("button", { name: "Salvar" }));

    expect(saveSpy).toHaveBeenCalledWith({
      ...POPULATED_STATE.hinos[0],
      tomMusical: "A",
      palavrasChave: ["glória", "louvor"],
    });
  });

  it("pede confirmação inline ao remover: Manter hino não chama API e Remover confirma", async () => {
    vi.spyOn(api, "fetchState").mockResolvedValue(POPULATED_STATE);
    const removeSpy = vi
      .spyOn(repertorioApi, "removerHino")
      .mockResolvedValue({ ok: true });
    const user = userEvent.setup();

    render(
      <TestAppWrapper>
        <RepertorioScreen />
      </TestAppWrapper>,
    );

    await waitFor(() => {
      expect(screen.getByText("Ele é exaltado")).toBeInTheDocument();
    });

    await user.click(screen.getAllByRole("button", { name: "Remover" })[0]!);
    expect(screen.getByText(/Remover .*Ele é exaltado.*\?/)).toBeInTheDocument();

    await user.click(screen.getByRole("button", { name: "Manter hino" }));
    expect(removeSpy).not.toHaveBeenCalled();

    await user.click(screen.getAllByRole("button", { name: "Remover" })[0]!);
    const confirmButton = screen
      .getAllByRole("button", { name: "Remover" })
      .find((btn) => btn.closest(".hinos-confirm-row") !== null);
    await user.click(confirmButton!);

    expect(removeSpy).toHaveBeenCalledWith(1);
  });

  it("adiciona um novo hino pelo fluxo no topo com o payload atual", async () => {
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

    await user.click(screen.getByRole("button", { name: "Adicionar hino" }));
    await user.type(screen.getByLabelText("Nome do hino"), "Grande é o Senhor");
    await user.click(screen.getByRole("button", { name: "Adicionar" }));

    expect(createSpy).toHaveBeenCalledWith({
      titulo: "Grande é o Senhor",
      tomMusical: "",
      tomReferencia: "",
      letra: "",
      palavrasChave: [],
    });
  });

  it("exibe a linha do tempo em Uso nas escalas com próximos domingos, anteriores e hino removido", async () => {
    vi.spyOn(api, "fetchState").mockResolvedValue(POPULATED_STATE);
    const user = userEvent.setup();

    render(
      <TestAppWrapper>
        <RepertorioScreen />
      </TestAppWrapper>,
    );

    await waitFor(() => {
      expect(screen.getByText("Ele é exaltado")).toBeInTheDocument();
    });

    await user.click(screen.getByRole("button", { name: "Uso nas escalas" }));

    expect(screen.getByText("Próximos domingos")).toBeInTheDocument();
    expect(screen.getByText("Domingos anteriores")).toBeInTheDocument();
    expect(screen.getByText("Confirmada")).toBeInTheDocument();
    expect(screen.getByText("Rascunho")).toBeInTheDocument();
    expect(screen.getByText("próximo domingo")).toBeInTheDocument();
    expect(screen.getByText("utilizado")).toBeInTheDocument();
    expect(screen.getByText("Hino removido")).toBeInTheDocument();
    expect(screen.getAllByText("fim do domingo")).toHaveLength(2);
  });
});
