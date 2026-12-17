import { render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import { DashboardScreen } from "./DashboardScreen";
import * as api from "@/shared/lib/api";
import type { Hymn, Musician, SundayPlan } from "@/shared/types/types";

const HYMNS: Hymn[] = [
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
];

const MUSICIANS: Musician[] = [
  {
    id: 10,
    name: "Lucas",
    instrumentos: ["Violão"],
    vezesEscalado: 1,
    ultimaDataEscalado: "2026-12-20",
  },
];

const PLANS: SundayPlan[] = [
  {
    date: "2026-12-20",
    palavraDoLider: "Poder",
    hinosIds: [1, 2],
    alocacoes: { Violão: 10 },
    status: "draft",
  },
];

afterEach(() => {
  vi.restoreAllMocks();
});

describe("DashboardScreen", () => {
  it("renders empty state when there are no escalas and triggers guided setup", async () => {
    vi.spyOn(api, "assistantProblems").mockResolvedValue({ problemas: [] });
    const onOpenGuided = vi.fn();
    const user = userEvent.setup();

    render(
      <DashboardScreen
        escalas={[]}
        hinos={HYMNS}
        musicos={MUSICIANS}
        busy={false}
        onOpenSchedules={vi.fn()}
        onOpenGuided={onOpenGuided}
        onSelectPlan={vi.fn()}
        onConfirmPlan={vi.fn().mockResolvedValue(undefined)}
        onWhatsApp={vi.fn().mockResolvedValue(undefined)}
        onFixProblem={vi.fn().mockResolvedValue(undefined)}
      />,
    );

    expect(screen.getByText("Nenhuma escala montada ainda")).toBeInTheDocument();
    await user.click(screen.getByRole("button", { name: /Montar a primeira escala/i }));
    expect(onOpenGuided).toHaveBeenCalledTimes(1);
  });

  it("renders next Sunday details and confirms plan on click", async () => {
    vi.spyOn(api, "assistantProblems").mockResolvedValue({ problemas: [] });
    const onConfirmPlan = vi.fn().mockResolvedValue(undefined);
    const user = userEvent.setup();

    render(
      <DashboardScreen
        escalas={PLANS}
        hinos={HYMNS}
        musicos={MUSICIANS}
        busy={false}
        onOpenSchedules={vi.fn()}
        onOpenGuided={vi.fn()}
        onSelectPlan={vi.fn()}
        onConfirmPlan={onConfirmPlan}
        onWhatsApp={vi.fn().mockResolvedValue(undefined)}
        onFixProblem={vi.fn().mockResolvedValue(undefined)}
      />,
    );

    await waitFor(() => {
      expect(screen.getAllByText("20/12/2026").length).toBeGreaterThan(0);
    });
    expect(screen.getByText("Ele é exaltado")).toBeInTheDocument();
    expect(screen.getByText("Lucas")).toBeInTheDocument();

    await user.click(screen.getByRole("button", { name: /Confirmar este domingo/i }));
    expect(onConfirmPlan).toHaveBeenCalledWith("2026-12-20");
  });
});
