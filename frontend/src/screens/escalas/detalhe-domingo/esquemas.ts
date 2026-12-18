import { z } from "zod";

export const ajusteDomingoEsquema = z.object({
  firstHymn: z.number().int().positive("Escolha o primeiro hino."),
  secondHymn: z.number().int().positive("Escolha o segundo hino."),
  alocacoes: z.record(z.string(), z.string()),
});

export type AjusteDomingoFormValues = z.infer<typeof ajusteDomingoEsquema>;
