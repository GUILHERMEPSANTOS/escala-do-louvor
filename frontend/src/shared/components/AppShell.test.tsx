import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { AppShell } from "./AppShell";
import * as api from "@/shared/lib/api";
import type { AppState } from "@/shared/types/types";

const MOCK_STATE: AppState = {
  hinos: [
    {
      id: 1,
      titulo: "Ele é exaltado",
      tomMusical: "G",
      tomReferencia: "G",
      letra: "",
      palavrasChave: [],
      vezesUsado: 1,
      ultimaDataUso: null,
    },
  ],
  musicos: [],
  escalas: [],
  indisponiveis: {},
  respostas: [],
};

beforeEach(() => {
  window.localStorage.setItem("hinos-tour-done", "1");
});

afterEach(() => {
  vi.restoreAllMocks();
  window.localStorage.clear();
});

describe("AppShell", () => {
  it("shows loading, then error with retry, and recovers to success", async () => {
    vi.spyOn(api, "assistantProblems").mockResolvedValue({ problemas: [] });
    vi.spyOn(api, "fetchState")
      .mockRejectedValueOnce(new Error("API offline"))
      .mockResolvedValueOnce(MOCK_STATE);
    const user = userEvent.setup();

    render(<AppShell />);
    expect(screen.getByText("Carregando…")).toBeInTheDocument();

    await waitFor(() => {
      expect(screen.getByText("API offline")).toBeInTheDocument();
    });

    await user.click(screen.getByRole("button", { name: "Tentar novamente" }));

    await waitFor(() => {
      expect(screen.getByText("Nenhuma escala montada ainda")).toBeInTheDocument();
    });
  });

  it("navigates between tabs (Início -> Hinos -> Ajuda)", async () => {
    vi.spyOn(api, "assistantProblems").mockResolvedValue({ problemas: [] });
    vi.spyOn(api, "fetchState").mockResolvedValue(MOCK_STATE);
    const user = userEvent.setup();

    render(<AppShell />);

    await waitFor(() => {
      expect(screen.getByText("Nenhuma escala montada ainda")).toBeInTheDocument();
    });

    await user.click(screen.getByRole("button", { name: "Hinos" }));
    expect(screen.getByRole("heading", { name: "Repertório" })).toBeInTheDocument();
    expect(screen.getByText("Ele é exaltado")).toBeInTheDocument();

    await user.click(screen.getByRole("button", { name: "Ajuda" }));
    expect(screen.getByRole("heading", { name: "Ajuda" })).toBeInTheDocument();
  });
});
