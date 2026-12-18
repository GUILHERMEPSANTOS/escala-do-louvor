"use client";

import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { INSTRUMENTS, type Instrument } from "@/shared/types/types";
import { novoMusicoEsquema, type NovoMusicoFormValues } from "../esquemas";
import type { FormularioNovoMusicoProps } from "../tipos";

export function FormularioNovoMusico({
  busy,
  onCriar,
}: FormularioNovoMusicoProps) {
  const {
    register,
    handleSubmit,
    reset,
    watch,
    setValue,
    formState: { errors },
  } = useForm<NovoMusicoFormValues>({
    resolver: zodResolver(novoMusicoEsquema),
    defaultValues: { name: "", instrumentos: [] },
  });

  const instrumentos = watch("instrumentos");

  const toggleInstrument = (instrumento: Instrument): void => {
    const next = instrumentos.includes(instrumento)
      ? instrumentos.filter((item) => item !== instrumento)
      : [...instrumentos, instrumento];
    setValue("instrumentos", next, { shouldValidate: true });
  };

  const add = async (values: NovoMusicoFormValues): Promise<void> => {
    try {
      await onCriar({ name: values.name, instrumentos: values.instrumentos });
      reset();
    } catch {
      // Erro já exibido via onErrorMessage em useModificacoes
    }
  };

  return (
    <form
      className="add-musician"
      onSubmit={(event) => {
        void handleSubmit(add)(event);
      }}
    >
      <label>
        Novo músico ou cantor
        <input
          type="text"
          placeholder="Nome"
          aria-invalid={errors.name ? "true" : undefined}
          {...register("name")}
        />
        {errors.name && (
          <span className="muted" role="alert">
            {errors.name.message}
          </span>
        )}
      </label>
      <fieldset>
        <legend>Funções</legend>
        <div className="checkbox-row">
          {INSTRUMENTS.map((instrumento) => (
            <label key={instrumento} className="checkbox">
              <input
                type="checkbox"
                checked={instrumentos.includes(instrumento)}
                onChange={() => toggleInstrument(instrumento)}
              />
              {instrumento}
            </label>
          ))}
        </div>
        {errors.instrumentos && (
          <span className="muted" role="alert">
            {errors.instrumentos.message}
          </span>
        )}
      </fieldset>
      <button type="submit" className="primary" disabled={busy}>
        Adicionar à equipe
      </button>
    </form>
  );
}
