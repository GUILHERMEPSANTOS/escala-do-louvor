import type { AppState, Musician } from "@/shared/types/types";

export type { AppState, Musician };

export type CriarMusicoPayload = Pick<Musician, "name" | "instrumentos">;
