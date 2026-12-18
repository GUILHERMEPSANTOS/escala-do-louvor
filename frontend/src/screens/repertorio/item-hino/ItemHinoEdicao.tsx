"use client";

import { useEffect, useRef } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { useRepertorioLista } from "../hooks/useRepertorioLista";
import { rascunhoAlterado } from "../utilidades";
import { editarHinoEsquema, type EditarHinoFormValues } from "./esquemas";
import type { ItemHinoEdicaoProps } from "./tipos";

export function ItemHinoEdicao({
  hino,
  onCancelar,
  onSalvo,
}: ItemHinoEdicaoProps) {
  const { busy, marcarEdicaoSuja, salvarHino } = useRepertorioLista();
  const tomInputRef = useRef<HTMLInputElement | null>(null);

  const { register, handleSubmit, getValues } = useForm<EditarHinoFormValues>({
    resolver: zodResolver(editarHinoEsquema),
    defaultValues: {
      tomMusical: hino.tomMusical,
      palavrasChave: hino.palavrasChave.join(", "),
    },
  });

  useEffect(() => {
    tomInputRef.current?.focus();
  }, []);

  const sincronizarAlteracaoSuja = (): void => {
    const atual = getValues();
    marcarEdicaoSuja(rascunhoAlterado(hino, atual) ? hino.titulo : null);
  };

  const salvarEdicao = async (values: EditarHinoFormValues): Promise<void> => {
    if (busy) return;
    try {
      onSalvo();
      await salvarHino({
        ...hino,
        tomMusical: values.tomMusical,
        palavrasChave: values.palavrasChave
          .split(",")
          .map((word) => word.trim())
          .filter(Boolean),
      });
    } catch {
      // Erro já exibido via onErrorMessage em useModificacoes
    }
  };

  const tomField = register("tomMusical", {
    onChange: sincronizarAlteracaoSuja,
  });
  const palavrasField = register("palavrasChave", {
    onChange: sincronizarAlteracaoSuja,
  });

  return (
    <tr className="hinos-row hinos-row-editing">
      <td colSpan={6} className="hinos-edit-cell">
        <div className="hinos-edit-panel">
          <strong className="hinos-item-title">{hino.titulo}</strong>
          <form
            className="hinos-edit-form"
            onSubmit={(event) => {
              void handleSubmit(salvarEdicao)(event);
            }}
          >
            <label htmlFor={`tom-equipe-${hino.id}`}>
              Tom da equipe
              <input
                id={`tom-equipe-${hino.id}`}
                type="text"
                placeholder="a definir"
                disabled={busy}
                {...tomField}
                ref={(el) => {
                  tomField.ref(el);
                  tomInputRef.current = el;
                }}
              />
            </label>

            <label htmlFor={`palavras-chave-${hino.id}`}>
              Palavras-chave (por vírgula)
              <input
                id={`palavras-chave-${hino.id}`}
                type="text"
                placeholder="Ex.: poder, exaltação"
                disabled={busy}
                {...palavrasField}
              />
            </label>

            <div className="hinos-edit-actions">
              <button type="button" disabled={busy} onClick={onCancelar}>
                Cancelar
              </button>
              <button type="submit" className="primary" disabled={busy}>
                Salvar
              </button>
            </div>
          </form>
        </div>
      </td>
    </tr>
  );
}
