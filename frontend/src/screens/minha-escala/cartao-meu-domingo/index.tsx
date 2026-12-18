"use client";

import { Check, Undo2, X } from "lucide-react";
import { formatDate, hymnKeyLabel, hymnTitle } from "@/shared/lib/format";
import type { CartaoMeuDomingoProps } from "../tipos";

export function CartaoMeuDomingo({
  plan,
  instrumento,
  hinos,
  response,
  sugestao,
  busy,
  onResponder,
  onSubstituir,
}: CartaoMeuDomingoProps) {
  const mostrarSugestao =
    sugestao !== null &&
    sugestao.date === plan.date &&
    sugestao.instrumento === instrumento;

  return (
    <article className="my-sunday">
      <div className="my-sunday-head">
        <strong>Domingo {formatDate(plan.date)}</strong>
        <span
          className={
            plan.status === "confirmed" ? "badge confirmed" : "badge draft"
          }
        >
          {plan.status === "confirmed" ? "Confirmado" : "Rascunho"}
        </span>
      </div>
      <p>
        Você toca/canta: <strong>{instrumento}</strong>
      </p>
      <p className="muted">
        Hinos:{" "}
        {plan.hinosIds
          .map(
            (id) =>
              `${hymnTitle(hinos, id)} (${hymnKeyLabel(hinos.find((h) => h.id === id))})`,
          )
          .join(" · ")}
      </p>

      <div className="response-actions">
        <button
          type="button"
          className={response === "can" ? "can-active" : ""}
          disabled={busy}
          onClick={() => void onResponder(plan.date, instrumento, "can")}
        >
          <Check size={18} aria-hidden /> Posso
        </button>
        <button
          type="button"
          className={response === "cannot" ? "cannot-active" : ""}
          disabled={busy}
          onClick={() => void onResponder(plan.date, instrumento, "cannot")}
        >
          <X size={18} aria-hidden /> Não posso neste domingo
        </button>
      </div>

      {mostrarSugestao && (
        <div className="suggestion" role="status">
          <p>
            Sem problema. <strong>{sugestao.substitute.name}</strong> pode tocar{" "}
            {instrumento} neste domingo.
          </p>
          <div className="actions">
            <button
              type="button"
              className="primary"
              disabled={busy}
              onClick={() =>
                void onSubstituir({
                  date: plan.date,
                  instrumento,
                  musicoId: sugestao.substitute.id,
                })
              }
            >
              Trocar por {sugestao.substitute.name}
            </button>
            <button
              type="button"
              onClick={() => void onResponder(plan.date, instrumento, "can")}
            >
              <Undo2 size={18} aria-hidden /> Desfazer (eu posso)
            </button>
          </div>
        </div>
      )}
    </article>
  );
}
