import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { RepertorioScreen } from "./RepertorioScreen";
import type { Hymn } from "@/shared/types/types";

const HYMN: Hymn = {
  id: 1,
  titulo: "Ele é exaltado",
  tomMusical: "G",
  tomReferencia: "G",
  letra: "",
  palavrasChave: ["exaltado"],
  vezesUsado: 2,
  ultimaDataUso: "2026-12-06",
};

describe("RepertorioScreen", () => {
  it("renders empty message when there are no hinos", () => {
    render(
      <RepertorioScreen
        hinos={[]}
        busy={false}
        onSave={vi.fn().mockResolvedValue(undefined)}
        onCreate={vi.fn().mockResolvedValue(undefined)}
        onRemove={vi.fn().mockResolvedValue(undefined)}
      />,
    );

    expect(screen.getByText("Nenhum hino cadastrado ainda.")).toBeInTheDocument();
  });

  it("creates a new hymn when form is submitted", async () => {
    const onCreate = vi.fn().mockResolvedValue(undefined);
    const user = userEvent.setup();

    render(
      <RepertorioScreen
        hinos={[HYMN]}
        busy={false}
        onSave={vi.fn().mockResolvedValue(undefined)}
        onCreate={onCreate}
        onRemove={vi.fn().mockResolvedValue(undefined)}
      />,
    );

    const input = screen.getByLabelText("Novo hino");
    await user.type(input, "Grande é o Senhor");
    await user.click(screen.getByRole("button", { name: "Adicionar hino" }));

    expect(onCreate).toHaveBeenCalledWith({
      titulo: "Grande é o Senhor",
      tomMusical: "",
      tomReferencia: "",
      letra: "",
      palavrasChave: [],
    });
  });
});
