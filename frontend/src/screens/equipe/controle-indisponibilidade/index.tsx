"use client";

import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import {
  indisponibilidadeEsquema,
  type IndisponibilidadeFormValues,
} from "../esquemas";
import type { ControleIndisponibilidadeProps } from "../tipos";

export function ControleIndisponibilidade({
  musicianId,
  musicianName,
  datas,
  busy,
  onDefinirIndisponiveis,
  onRemover,
}: ControleIndisponibilidadeProps) {
  const { register, handleSubmit, watch, reset } =
    useForm<IndisponibilidadeFormValues>({
      resolver: zodResolver(indisponibilidadeEsquema),
      defaultValues: { data: "" },
    });

  const dataSelecionada = watch("data");

  const marcarIndisponivel = async (
    values: IndisponibilidadeFormValues,
  ): Promise<void> => {
    await onDefinirIndisponiveis(musicianId, [...datas, values.data]);
    reset();
  };

  return (
    <form
      className="unavailable-controls"
      onSubmit={(event) => {
        void handleSubmit(marcarIndisponivel)(event);
      }}
    >
      <input
        type="date"
        aria-label={`Data indisponível de ${musicianName}`}
        {...register("data")}
      />
      <button type="submit" disabled={busy || dataSelecionada === ""}>
        Marcar indisponível
      </button>
      {datas.length > 0 && (
        <button
          type="button"
          disabled={busy}
          onClick={() => void onDefinirIndisponiveis(musicianId, [])}
        >
          Limpar
        </button>
      )}
      <button
        type="button"
        className="danger"
        disabled={busy}
        onClick={() => void onRemover(musicianId)}
      >
        Remover
      </button>
    </form>
  );
}
