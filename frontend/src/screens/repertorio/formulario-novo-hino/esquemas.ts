import { z } from "zod";

export const novoHinoEsquema = z.object({
  titulo: z.string().trim().min(1, "Informe o nome do hino."),
});

export type NovoHinoFormValues = z.infer<typeof novoHinoEsquema>;
