"use client";

import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { useRepertorioLista } from "../hooks/useRepertorioLista";
import { novoHinoEsquema, type NovoHinoFormValues } from "./esquemas";

export function FormularioNovoHino() {
  const { busy, adicionarHino, fecharAdicionar } = useRepertorioLista();
  const {
    register,
    handleSubmit,
    reset,
    watch,
    formState: { errors },
  } = useForm<NovoHinoFormValues>({
    resolver: zodResolver(novoHinoEsquema),
    defaultValues: { titulo: "" },
  });

  const titulo = watch("titulo");

  const onSubmit = async (values: NovoHinoFormValues): Promise<void> => {
    if (busy) return;
    try {
      await adicionarHino(values.titulo);
      reset();
    } catch {
      // Erro já exibido via onErrorMessage em useModificacoes
    }
  };

  return (
    <form
      className="hinos-add-form"
      onSubmit={(event) => {
        void handleSubmit(onSubmit)(event);
      }}
    >
      <label className="hinos-add-field" htmlFor="novo-hino-nome">
        Nome do hino
        <input
          id="novo-hino-nome"
          type="text"
          placeholder="Ex.: Grande é o Senhor"
          disabled={busy}
          autoFocus
          aria-invalid={errors.titulo ? "true" : undefined}
          {...register("titulo")}
        />
        {errors.titulo && (
          <span className="muted" role="alert">
            {errors.titulo.message}
          </span>
        )}
      </label>
      <div className="hinos-add-actions">
        <button type="button" disabled={busy} onClick={fecharAdicionar}>
          Cancelar
        </button>
        <button
          type="submit"
          className="primary"
          disabled={busy || titulo.trim() === ""}
        >
          Adicionar
        </button>
      </div>
    </form>
  );
}
