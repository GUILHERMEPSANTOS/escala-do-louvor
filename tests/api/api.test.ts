import { promises as fs } from "node:fs";
import os from "node:os";
import path from "node:path";
import * as XLSX from "xlsx";
import { beforeEach, describe, expect, test } from "vitest";
import { POST as generate } from "@/app/api/generate/route";
import { POST as exportExcel } from "@/app/api/export/route";
import { PATCH as patchPlan } from "@/app/api/plans/[date]/route";
import { GET as getStateRoute } from "@/app/api/state/route";
import { POST as postResponse } from "@/app/api/responses/route";
import { POST as postAssistant } from "@/app/api/assistant/route";
import type { SundayPlan } from "@/domain/types";

const dataFile = path.join(os.tmpdir(), "hinos-node-react-test-state.json");
process.env.HINOS_DATA_FILE = dataFile;

function jsonRequest(body: unknown): Request {
  return new Request("http://localhost/api", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body),
  });
}

async function generateQuarter(leaderWords: string): Promise<SundayPlan[]> {
  const response = await generate(
    jsonRequest({ mode: "quarter", date: "2026-12-20", leaderWords }),
  );
  expect(response.status).toBe(200);
  const data = (await response.json()) as { plans: SundayPlan[] };
  return data.plans;
}

beforeEach(async () => {
  await fs.rm(dataFile, { force: true });
});

describe("API de geração", () => {
  test("estado inicial traz 3 hinos e 12 músicos/cantores", async () => {
    const response = await getStateRoute();
    expect(response.status).toBe(200);
    const state = (await response.json()) as {
      hymns: unknown[];
      musicians: unknown[];
      plans: unknown[];
    };
    expect(state.hymns).toHaveLength(3);
    expect(state.musicians).toHaveLength(12);
    expect(state.plans).toHaveLength(0);
  });

  test('trimestre com "Poder" gera 20/12 com Na unção de Deus e Vem cantar louvores', async () => {
    const plans = await generateQuarter("Poder");
    expect(plans).toHaveLength(13);
    expect(plans[0]?.date).toBe("2026-12-20");
    expect(plans[0]?.hymnIds).toEqual([3, 2]);
  });

  test("modo inválido retorna erro 400 estruturado", async () => {
    const response = await generate(jsonRequest({ mode: "ano", leaderWords: "" }));
    expect(response.status).toBe(400);
    const data = (await response.json()) as { error: { message: string } };
    expect(data.error.message).toContain("mode");
  });

  test("remontar o trimestre preserva o domingo confirmado", async () => {
    await generateQuarter("Poder");
    const confirmResponse = await patchPlan(
      new Request("http://localhost/api/plans/2026-12-20", {
        method: "PATCH",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ status: "confirmed" }),
      }),
      { params: Promise.resolve({ date: "2026-12-20" }) },
    );
    expect(confirmResponse.status).toBe(200);

    const plans = await generateQuarter("Unção");
    expect(plans[0]?.status).toBe("confirmed");
    expect(plans[0]?.leaderWords).toBe("Poder");
    expect(plans[1]?.leaderWords).toBe("Unção");
  });
});

describe("API de respostas e assistente", () => {
  test('"Não posso" sugere substituto da mesma função', async () => {
    const plans = await generateQuarter("Unção");
    const first = plans[0];
    expect(first).toBeDefined();
    const tecladoId = first?.assignments["Teclado"];
    expect(tecladoId).toBeDefined();

    const response = await postResponse(
      jsonRequest({
        date: "2026-12-20",
        musicianId: tecladoId,
        instrument: "Teclado",
        status: "cannot",
      }),
    );
    expect(response.status).toBe(200);
    const data = (await response.json()) as {
      suggestion: { name: string } | null;
    };
    expect(data.suggestion).not.toBeNull();
    expect(data.suggestion?.name).not.toBe("");
  });

  test("assistente lista problemas e explica o domingo", async () => {
    await generateQuarter("Unção");
    const problemsResponse = await postAssistant(
      jsonRequest({ kind: "problems" }),
    );
    expect(problemsResponse.status).toBe(200);
    const problems = (await problemsResponse.json()) as {
      problems: unknown[];
    };
    expect(Array.isArray(problems.problems)).toBe(true);

    const explainResponse = await postAssistant(
      jsonRequest({ kind: "explain", date: "2026-12-20" }),
    );
    expect(explainResponse.status).toBe(200);
    const explain = (await explainResponse.json()) as { lines: string[] };
    expect(explain.lines.length).toBeGreaterThan(0);
    expect(explain.lines.join(" ")).toContain("Na unção de Deus");
  });
});

describe("API de exportação", () => {
  test("exporta um .xlsx válido com as abas Escala, Repertório e Equipe", async () => {
    await generateQuarter("Poder");
    const response = await exportExcel(jsonRequest({ dates: [] }));
    expect(response.status).toBe(200);
    expect(response.headers.get("content-type")).toContain("spreadsheetml");

    const buffer = Buffer.from(await response.arrayBuffer());
    // Arquivos .xlsx são zips: começam com a assinatura "PK".
    expect(buffer.subarray(0, 2).toString("utf8")).toBe("PK");

    const workbook = XLSX.read(buffer, { type: "buffer" });
    expect(workbook.SheetNames).toEqual(["Escala", "Repertório", "Equipe"]);
    const escala = workbook.Sheets["Escala"];
    expect(escala).toBeDefined();
    const rows = XLSX.utils.sheet_to_json<string[]>(escala as XLSX.WorkSheet, {
      header: 1,
    });
    expect(rows[1]?.[0]).toBe("2026-12-20");
    expect(rows[1]?.[3]).toContain("Na unção de Deus");
    expect(rows[1]?.[4]).toContain("Vem cantar louvores");
  });
});
