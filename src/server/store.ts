import { promises as fs } from "node:fs";
import path from "node:path";
import { seedHymns, seedMusicians } from "@/domain/seed";
import type {
  Hymn,
  Musician,
  SundayPlan,
  VolunteerResponse,
} from "@/domain/types";

/**
 * Estado persistido do aplicativo.
 *
 * A persistência é um arquivo JSON simples, adequada para um projeto de
 * estudo local. Em produção, esta camada seria trocada por um banco de
 * dados sem tocar nas regras de negócio.
 */
export interface AppState {
  hymns: Hymn[];
  musicians: Musician[];
  plans: SundayPlan[];
  /** musicianId -> datas ISO indisponíveis. */
  unavailable: Record<string, string[]>;
  /** Respostas "Posso"/"Não posso" dos voluntários. */
  responses: VolunteerResponse[];
}

function dataFilePath(): string {
  const fromEnv = process.env.HINOS_DATA_FILE;
  if (fromEnv !== undefined && fromEnv !== "") return fromEnv;
  return path.join(process.cwd(), "data", "state.json");
}

function initialState(): AppState {
  return {
    hymns: structuredClone(seedHymns),
    musicians: structuredClone(seedMusicians),
    plans: [],
    unavailable: {},
    responses: [],
  };
}

export async function loadState(): Promise<AppState> {
  const file = dataFilePath();
  try {
    const raw = await fs.readFile(file, "utf8");
    const parsed = JSON.parse(raw) as AppState;
    // Migração simples: estados antigos não têm "responses".
    if (!Array.isArray(parsed.responses)) parsed.responses = [];
    return parsed;
  } catch {
    const state = initialState();
    await saveState(state);
    return state;
  }
}

export async function saveState(state: AppState): Promise<void> {
  const file = dataFilePath();
  await fs.mkdir(path.dirname(file), { recursive: true });
  const tmp = `${file}.tmp`;
  await fs.writeFile(tmp, JSON.stringify(state, null, 2), "utf8");
  await fs.rename(tmp, file);
}
