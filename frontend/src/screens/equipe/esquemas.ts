import { z } from "zod";
import { INSTRUMENTS } from "@/shared/types/types";

export const novoMusicoEsquema = z.object({
  name: z.string().trim().min(1, "Informe o nome do músico ou cantor."),
  instrumentos: z
    .array(z.enum(INSTRUMENTS))
    .min(1, "Selecione pelo menos uma função."),
});

export type NovoMusicoFormValues = z.infer<typeof novoMusicoEsquema>;

export const indisponibilidadeEsquema = z.object({
  data: z.string().trim().min(1, "Selecione uma data."),
});

export type IndisponibilidadeFormValues = z.infer<
  typeof indisponibilidadeEsquema
>;
