import { z } from "zod";

export const editarHinoEsquema = z.object({
  tomMusical: z.string().trim(),
  palavrasChave: z.string(),
});

export type EditarHinoFormValues = z.infer<typeof editarHinoEsquema>;
