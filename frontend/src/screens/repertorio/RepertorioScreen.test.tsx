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
    {
      id: 3,
      titulo: "Na unção de Deus",
      tomMusical: "F",
      tomReferencia: "F",
      letra: "",
      palavrasChave: ["unção"],
      vezesUsado: 1,
      ultimaDataUso: "2026-12-07",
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

  it("exibe itens em leitura limpa com key-badge e linguagem natural de uso (0, 1 e N vezes)", async () => {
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
    expect(screen.getByText("Equipe: G")).toHaveClass("key-badge");
    expect(screen.getByText("Equipe: a definir")).toHaveClass("key-badge");
    expect(screen.getByText("poder")).toBeInTheDocument();
    expect(
      screen.getByText("cantado 4 vezes · último uso em 14/12/2026"),
    ).toBeInTheDocument();
    expect(
      screen.getByText("cantado 1 vez · último uso em 07/12/2026"),
    ).toBeInTheDocument();
    expect(screen.getByText("ainda não cantado")).toBeInTheDocument();
  });

  it("edita um hino inline com foco por teclado: cancelar restaura foco sem chamar API e salvar envia payload atual", async () => {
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
    expect(document.activeElement).toBe(tomInput);

    await user.clear(tomInput);
    await user.type(tomInput, "A");
    await user.click(screen.getByRole("button", { name: "Cancelar" }));

    expect(saveSpy).not.toHaveBeenCalled();
    expect(screen.queryByLabelText("Tom da equipe")).not.toBeInTheDocument();
    expect(document.activeElement).toBe(
      screen.getAllByRole("button", { name: "Editar" })[0],
    );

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

  it("troca de visão direto se edição não foi alterada e pede confirmação inline quando há alterações não salvas", async () => {
    vi.spyOn(api, "fetchState").mockResolvedValue(POPULATED_STATE);
    const saveSpy = vi.spyOn(repertorioApi, "salvarHino");
    const user = userEvent.setup();

    render(
      <TestAppWrapper>
        <RepertorioScreen />
      </TestAppWrapper>,
    );

    await waitFor(() => {
      expect(screen.getByText("Ele é exaltado")).toBeInTheDocument();
    });

    // Abre edição sem alterar -> troca direto
    await user.click(screen.getAllByRole("button", { name: "Editar" })[0]!);
    await user.click(screen.getByRole("button", { name: "Uso nas escalas" }));
    expect(screen.getByText("Próximos domingos")).toBeInTheDocument();

    // Volta ao Repertório, altera campo -> troca pede confirmação inline
    await user.click(screen.getByRole("button", { name: "Repertório" }));
    await user.click(screen.getAllByRole("button", { name: "Editar" })[0]!);
    const tomInput = screen.getByLabelText("Tom da equipe");
    await user.clear(tomInput);
    await user.type(tomInput, "Bb");

    await user.click(screen.getByRole("button", { name: "Uso nas escalas" }));
    expect(
      screen.getByText(/Você tem alterações não salvas em .*Ele é exaltado.*\./),
    ).toBeInTheDocument();

    // Continuar editando mantém visão e edição
    await user.click(
      screen.getByRole("button", { name: "Continuar editando" }),
    );
    expect(screen.getByLabelText("Tom da equipe")).toHaveValue("Bb");

    // Descartar e trocar muda de visão sem chamar API
    await user.click(screen.getByRole("button", { name: "Uso nas escalas" }));
    await user.click(
      screen.getByRole("button", { name: "Descartar e trocar" }),
    );
    expect(screen.getByText("Próximos domingos")).toBeInTheDocument();
    expect(saveSpy).not.toHaveBeenCalled();
  });

  it("pede confirmação inline ao remover: Manter hino restaura foco sem chamar API e Remover confirma", async () => {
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
    expect(document.activeElement).toBe(
      screen.getAllByRole("button", { name: "Remover" })[0],
    );

    await user.click(screen.getAllByRole("button", { name: "Remover" })[0]!);
    const confirmButton = screen
      .getAllByRole("button", { name: "Remover" })
      .find((btn) => btn.closest(".hinos-confirm-row") !== null);
    await user.click(confirmButton!);

    expect(removeSpy).toHaveBeenCalledWith(1);
  });

  it("adiciona um novo hino pelo fluxo no topo com foco inicial no campo Nome do hino", async () => {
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
    const nomeInput = screen.getByLabelText("Nome do hino");
    expect(document.activeElement).toBe(nomeInput);

    await user.type(nomeInput, "Grande é o Senhor");
    await user.click(screen.getByRole("button", { name: "Adicionar" }));

    expect(createSpy).toHaveBeenCalledWith({
      titulo: "Grande é o Senhor",
      tomMusical: "",
      tomReferencia: "",
      letra: "",
      palavrasChave: [],
    });
  });

  it("exibe a linha do tempo com encerramento └─ Fim do domingo e estado derivado sem segundo selo", async () => {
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
    expect(screen.getByText("Confirmada")).toHaveClass("badge");
    expect(screen.getByText("Rascunho")).toHaveClass("badge");
    expect(screen.getByText("próximo domingo")).toHaveClass("muted");
    expect(screen.getByText("utilizado")).toHaveClass("muted");
    expect(screen.getByText("Hino removido")).toBeInTheDocument();
    expect(screen.getAllByText("└─ Fim do domingo")).toHaveLength(2);
  });
});
