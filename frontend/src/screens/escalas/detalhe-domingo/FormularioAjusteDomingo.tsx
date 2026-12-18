"use client";

import { useEffect } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { INSTRUMENTS } from "@/shared/types/types";
import { ajusteDomingoEsquema, type AjusteDomingoFormValues } from "./esquemas";
import type { FormularioAjusteDomingoProps } from "./tipos";
import { buildAjusteFormValues } from "./utilidades";

export function FormularioAjusteDomingo({
  plano,
  hinos,
  musicos,
  busy,
  onSalvar,
}: FormularioAjusteDomingoProps) {
  const { register, handleSubmit, reset } = useForm<AjusteDomingoFormValues>({
    resolver: zodResolver(ajusteDomingoEsquema),
    defaultValues: buildAjusteFormValues(plano),
  });

  useEffect(() => {
    reset(buildAjusteFormValues(plano));
  }, [plano, reset]);

  return (
    <form
      className="adjust-form"
      onSubmit={(event) => {
        void handleSubmit(onSalvar)(event);
      }}
    >
      <label>
        Hino 1
        <select {...register("firstHymn", { valueAsNumber: true })}>
          {hinos.map((hymn) => (
            <option key={hymn.id} value={hymn.id}>
              {hymn.titulo}
            </option>
          ))}
        </select>
      </label>
      <label>
        Hino 2
        <select {...register("secondHymn", { valueAsNumber: true })}>
          {hinos.map((hymn) => (
            <option key={hymn.id} value={hymn.id}>
              {hymn.titulo}
            </option>
          ))}
        </select>
      </label>
      {INSTRUMENTS.map((instrumento) => (
        <label key={instrumento}>
          {instrumento}
          <select {...register(`alocacoes.${instrumento}`)}>
            <option value="">— ninguém —</option>
            {musicos
              .filter((musician) => musician.instrumentos.includes(instrumento))
              .map((musician) => (
                <option key={musician.id} value={musician.id}>
                  {musician.name}
                </option>
              ))}
          </select>
        </label>
      ))}
      <button type="submit" className="primary" disabled={busy}>
        Salvar ajustes
      </button>
    </form>
  );
}
