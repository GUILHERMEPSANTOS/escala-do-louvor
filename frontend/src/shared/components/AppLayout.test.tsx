import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { TestAppWrapper } from "@/shared/test/TestProviders";
import { AppLayout } from "./AppLayout";
import * as api from "@/shared/lib/api";
import type { AppState } from "@/shared/types/types";

vi.mock("next/navigation", () => ({
  usePathname: () => "/hinos",
  useRouter: () => ({ push: vi.fn() }),
}));

const MOCK_STATE: AppState = {
  hinos: [],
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

describe("AppLayout", () => {
  it("shows loading, then error with retry, and renders children on success", async () => {
    vi.spyOn(api, "fetchState")
      .mockRejectedValueOnce(new Error("API offline"))
      .mockResolvedValueOnce(MOCK_STATE);
    const user = userEvent.setup();

    render(
      <TestAppWrapper>
        <AppLayout>
          <p>Conteúdo da rota</p>
        </AppLayout>
      </TestAppWrapper>,
    );

    expect(screen.getByText("Carregando…")).toBeInTheDocument();

    await waitFor(() => {
      expect(screen.getByText("API offline")).toBeInTheDocument();
    });

    await user.click(screen.getByRole("button", { name: "Tentar novamente" }));

    await waitFor(() => {
      expect(screen.getByText("Conteúdo da rota")).toBeInTheDocument();
    });
  });

  it("renders navigation links and marks active route with aria-current", async () => {
    vi.spyOn(api, "fetchState").mockResolvedValue(MOCK_STATE);

    render(
      <TestAppWrapper>
        <AppLayout>
          <p>Hinos</p>
        </AppLayout>
      </TestAppWrapper>,
    );

    await waitFor(() => {
      expect(screen.getByRole("link", { name: "Hinos" })).toHaveAttribute("aria-current", "page");
    });
    expect(screen.getByRole("link", { name: "Escalas" })).toHaveAttribute("href", "/escalas");
    expect(screen.getByRole("link", { name: "Minha escala" })).toHaveAttribute(
      "href",
      "/minha-escala",
    );
    expect(screen.getByRole("link", { name: "Equipe" })).toHaveAttribute("href", "/equipe");
    expect(screen.getByRole("link", { name: "Ajuda" })).toHaveAttribute("href", "/ajuda");
  });
});
