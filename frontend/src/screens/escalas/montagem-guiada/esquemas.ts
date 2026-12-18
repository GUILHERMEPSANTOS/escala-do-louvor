import { z } from "zod";

export const montagemGuiadaEsquema = z.object({
  modo: z.enum(["quarter", "mes", "date"]),
  date: z.string(),
  monthValue: z.string(),
  palavraDoLider: z.string(),
});

export type MontagemGuiadaFormValues = z.infer<typeof montagemGuiadaEsquema>;
