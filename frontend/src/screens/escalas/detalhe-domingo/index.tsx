"use client";

import { useState } from "react";
import { Info, MessageCircle } from "lucide-react";
import { INSTRUMENTS, type Hymn } from "@/shared/types/types";
import {
  formatDate,
  hymnKeyLabel,
  musicianName,
  planSummary,
} from "@/shared/lib/format";
import { explicarEscala } from "../api/buscas";
import { useBuscas } from "@/shared/hooks/useBuscas";
import { fetchState } from "@/shared/lib/api";
import { APP_STATE_QUERY_KEY } from "@/shared/lib/queryKeys";
import { useEscalasActions } from "../hooks/useEscalasActions";
import type { AjusteDomingoFormValues } from "./esquemas";
import type { DetalheDomingoProps } from "./tipos";
import { FormularioAjusteDomingo } from "./FormularioAjusteDomingo";

export function DetalheDomingo({ plano }: DetalheDomingoProps) {
  const { loadState } = useBuscas({
    queryKey: APP_STATE_QUERY_KEY,
    queryFn: fetchState,
  });
  const { busy, atualizar, abrirWhatsApp } = useEscalasActions();
  const [editing, setEditing] = useState(false);
  const [copied, setCopied] = useState(false);
  const [whyLines, setWhyLines] = useState<string[] | null>(null);

  if (loadState.status !== "success") return null;
  const { hinos, musicos } = loadState.data;

  const hymnById = (id: number): Hymn | undefined =>
    hinos.find((hymn) => hymn.id === id);

  const copySummary = async (): Promise<void> => {
    await navigator.clipboard.writeText(planSummary(plano, hinos, musicos));
    setCopied(true);
  };

  const saveAdjustments = async (
    values: AjusteDomingoFormValues,
  ): Promise<void> => {
    const nextAssignments: Record<string, number> = {};
    for (const instrumento of INSTRUMENTS) {
      const value = values.alocacoes[instrumento] ?? "";
      if (value !== "") nextAssignments[instrumento] = Number(value);
    }
    try {
      await atualizar(plano.date, {
        hinosIds: [Number(values.firstHymn), Number(values.secondHymn)],
        alocacoes: nextAssignments,
      });
      setEditing(false);
    } catch {
      // Erro já exibido via onErrorMessage em useModificacoes
    }
  };

  return (
    <section className="card detail" aria-labelledby="detalhe-titulo">
      <div className="detail-header">
        <h2 id="detalhe-titulo">Domingo {formatDate(plano.date)}</h2>
        <span
          className={
            plano.status === "confirmed" ? "badge confirmed" : "badge draft"
          }
        >
          {plano.status === "confirmed" ? "Confirmada" : "Rascunho"}
        </span>
      </div>
      {plano.palavraDoLider !== "" && (
        <p className="leader-words">Palavra do líder: {plano.palavraDoLider}</p>
      )}

      <ol className="detail-hymns">
        {plano.hinosIds.map((id) => (
          <li key={id}>
            <strong>{hymnById(id)?.titulo ?? "Hino removido"}</strong>
            <span>{hymnKeyLabel(hymnById(id))}</span>
          </li>
        ))}
      </ol>

      <h3>Equipe</h3>
      <ul className="team-list">
        {INSTRUMENTS.map((instrumento) => (
          <li key={instrumento}>
            <span>{instrumento}</span>
            <strong>{musicianName(musicos, plano.alocacoes[instrumento])}</strong>
          </li>
        ))}
      </ul>

      <div className="actions">
        <button
          type="button"
          className="primary"
          disabled={busy}
          onClick={() =>
            void atualizar(plano.date, {
              status: plano.status === "confirmed" ? "draft" : "confirmed",
            })
          }
        >
          {plano.status === "confirmed" ? "Reabrir escala" : "Confirmar escala"}
        </button>
        <button type="button" onClick={() => void abrirWhatsApp(plano.date)}>
          <MessageCircle size={18} aria-hidden /> Avisar no WhatsApp
        </button>
        <button type="button" onClick={() => void copySummary()}>
          {copied ? "Resumo copiado" : "Copiar resumo"}
        </button>
        <button
          type="button"
          onClick={() =>
            void explicarEscala(plano.date)
              .then((data) => setWhyLines(data.linhas))
              .catch(() => setWhyLines(["Não consegui explicar agora."]))
          }
        >
          <Info size={18} aria-hidden /> Por que esta escala?
        </button>
        <button
          type="button"
          onClick={() => setEditing((value) => !value)}
        >
          {editing ? "Fechar ajustes" : "Ajustar"}
        </button>
      </div>

      {whyLines !== null && (
        <div className="why-box" role="status">
          <strong>Por que esta escala?</strong>
          <ul>
            {whyLines.map((line, index) => (
              <li key={index}>{line}</li>
            ))}
          </ul>
        </div>
      )}

      {editing && (
        <FormularioAjusteDomingo
          plano={plano}
          hinos={hinos}
          musicos={musicos}
          busy={busy}
          onSalvar={saveAdjustments}
        />
      )}
    </section>
  );
}
