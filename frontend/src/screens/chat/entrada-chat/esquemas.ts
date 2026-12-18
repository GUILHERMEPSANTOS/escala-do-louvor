import { z } from "zod";

export const entradaChatEsquema = z.object({
  pergunta: z.string().trim().min(1, "Digite uma pergunta para o assistente."),
});

export type EntradaChatFormValues = z.infer<typeof entradaChatEsquema>;
