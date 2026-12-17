import type { Hymn } from "@/shared/types/types";

export type { Hymn };

export type CriarHinoPayload = Omit<Hymn, "id" | "vezesUsado" | "ultimaDataUso">;
