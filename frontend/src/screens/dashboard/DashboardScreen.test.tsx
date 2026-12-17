import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { TestAppWrapper } from "@/shared/test/TestProviders";
import { DashboardScreen } from "./index";
import * as api from "@/shared/lib/api";
import * as escalasApi from "@/screens/escalas/api/modificacoes";
import type { AppState } from "@/shared/types/types";

const pushMock = vi.fn();

vi.mock("next/navigation", () => ({
  useRouter: () => ({ push: pushMock }),
}));

const EMPTY_STATE: AppState = {
  hinos: [],
  musicos: [],
  escalas: [],
  indisponiveis: {},
  respostas: [],
};

const POPULATED_STATE: AppState = {
  hinos: [
    {
      id: 1,
      titulo: "Ele é exaltado",
      tomMusical: "G",
      tomReferencia: "G",
      letra: "",
      palavrasChave: [],
      vezesUsado: 1,
      ultimaDataUso: "2026-12-20",
    },
    {
      id: 2,
      titulo: "Na unção de Deus",
      tomMusical: "F",
      tomReferencia: "F",
      letra: "",
      palavrasChave: [],
      vezesUsado: 1,
      ultimaDataUso: "2026-12-20",
    },
  ],
  musicos: [
    {
      id: 10,
      name: "Lucas",
      instrumentos: ["Violão"],
      vezesEscalado: 1,
      ultimaDataEscalado: "2026-12-20",
    },
  ],
  escalas: [
    {
      date: "2026-12-20",
      palavraDoLider: "Poder",
      hinosIds: [1, 2],
      alocacoes: { Violão: 10 },
      status: "draft",
    },
  ],
  indisponiveis: {},
  respostas: [],
};

beforeEach(() => {
  pushMock.mockReset();
  window.localStorage.setItem("hinos-tour-done", "1");
});

afterEach(() => {
  vi.restoreAllMocks();
  window.localStorage.clear();
});

describe("DashboardScreen", () => {
  it("renders empty state when there are no escalas and navigates to /escalas", async () => {
    vi.spyOn(api, "fetchState").mockResolvedValue(EMPTY_STATE);
    vi.spyOn(api, "assistantProblems").mockResolvedValue({ problemas: [] });
    const user = userEvent.setup();

    render(
      <TestAppWrapper>
        <DashboardScreen />
      </TestAppWrapper>,
    );

    await waitFor(() => {
      expect(screen.getByText("Nenhuma escala montada ainda")).toBeInTheDocument();
    });

    await user.click(screen.getByRole("button", { name: /Montar a primeira escala/i }));
    expect(pushMock).toHaveBeenCalledWith("/escalas");
  });

  it("renders next Sunday details and confirms plan on click", async () => {
    vi.spyOn(api, "fetchState").mockResolvedValue(POPULATED_STATE);
    vi.spyOn(api, "assistantProblems").mockResolvedValue({ problemas: [] });
    const updateSpy = vi
      .spyOn(escalasApi, "atualizarEscala")
      .mockResolvedValue({ ...POPULATED_STATE.escalas[0]!, status: "confirmed" });
    const user = userEvent.setup();

    render(
      <TestAppWrapper>
        <DashboardScreen />
      </TestAppWrapper>,
    );

    await waitFor(() => {
      expect(screen.getAllByText("20/12/2026").length).toBeGreaterThan(0);
    });
    expect(screen.getByText("Ele é exaltado")).toBeInTheDocument();
    expect(screen.getByText("Lucas")).toBeInTheDocument();

    await user.click(screen.getByRole("button", { name: /Confirmar este domingo/i }));
    expect(updateSpy).toHaveBeenCalledWith("2026-12-20", { status: "confirmed" });
  });
});
