"use client";

import { useState } from "react";
import { Info, MessageCircle } from "lucide-react";
import { INSTRUMENTS, type Hymn, type Musician, type SundayPlan } from "@/shared/types/types";
import { formatDate, hymnKeyLabel, musicianName, planSummary } from "@/shared/lib/format";
import { assistantExplain } from "@/shared/lib/api";

interface SundayDetailProps {
  plan: SundayPlan;
  hinos: Hymn[];
  musicos: Musician[];
  busy: boolean;
  onUpdate: (date: string, patch: Record<string, unknown>) => Promise<void>;
  onWhatsApp: (date: string) => Promise<void>;
}

/** Detalhe de um domingo: hinos em destaque, equipe, confirmar/copiar/ajustar. */
export function SundayDetail({
  plan,
  hinos,
  musicos,
  busy,
  onUpdate,
  onWhatsApp,
}: SundayDetailProps) {
  const [editing, setEditing] = useState(false);
  const [copied, setCopied] = useState(false);
  const [whyLines, setWhyLines] = useState<string[] | null>(null);
  const [firstHymn, setFirstHymn] = useState<number>(plan.hinosIds[0]);
  const [secondHymn, setSecondHymn] = useState<number>(plan.hinosIds[1]);
  const [alocacoes, setAssignments] = useState<Record<string, string>>(() =>
    Object.fromEntries(
      INSTRUMENTS.map((instrumento) => [
        instrumento,
        String(plan.alocacoes[instrumento] ?? ""),
      ]),
    ),
  );

  const hymnById = (id: number): Hymn | undefined =>
    hinos.find((hymn) => hymn.id === id);

  const copySummary = async (): Promise<void> => {
    await navigator.clipboard.writeText(planSummary(plan, hinos, musicos));
    setCopied(true);
  };

  const saveAdjustments = async (): Promise<void> => {
    const nextAssignments: Record<string, number> = {};
    for (const instrumento of INSTRUMENTS) {
      const value = alocacoes[instrumento] ?? "";
      if (value !== "") nextAssignments[instrumento] = Number(value);
    }
    await onUpdate(plan.date, {
      hinosIds: [firstHymn, secondHymn],
      alocacoes: nextAssignments,
    });
    setEditing(false);
  };

  return (
    <section className="card detail" aria-labelledby="detalhe-titulo">
      <div className="detail-header">
        <h2 id="detalhe-titulo">Domingo {formatDate(plan.date)}</h2>
        <span className={plan.status === "confirmed" ? "badge confirmed" : "badge draft"}>
          {plan.status === "confirmed" ? "Confirmada" : "Rascunho"}
        </span>
      </div>
      {plan.palavraDoLider !== "" && (
        <p className="leader-words">Palavra do líder: {plan.palavraDoLider}</p>
      )}

      <ol className="detail-hymns">
        {plan.hinosIds.map((id) => (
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
            <strong>{musicianName(musicos, plan.alocacoes[instrumento])}</strong>
          </li>
        ))}
      </ul>

      <div className="actions">
        <button
          type="button"
          className="primary"
          disabled={busy}
          onClick={() =>
            void onUpdate(plan.date, {
              status: plan.status === "confirmed" ? "draft" : "confirmed",
            })
          }
        >
          {plan.status === "confirmed" ? "Reabrir escala" : "Confirmar escala"}
        </button>
        <button type="button" onClick={() => void onWhatsApp(plan.date)}>
          <MessageCircle size={18} aria-hidden /> Avisar no WhatsApp
        </button>
        <button type="button" onClick={() => void copySummary()}>
          {copied ? "Resumo copiado" : "Copiar resumo"}
        </button>
        <button
          type="button"
          onClick={() =>
            void assistantExplain(plan.date)
              .then((data) => setWhyLines(data.linhas))
              .catch(() => setWhyLines(["Não consegui explicar agora."]))
          }
        >
          <Info size={18} aria-hidden /> Por que esta escala?
        </button>
        <button type="button" onClick={() => setEditing((value) => !value)}>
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
        <form
          className="adjust-form"
          onSubmit={(event) => {
            event.preventDefault();
            void saveAdjustments();
          }}
        >
          <label>
            Hino 1
            <select
              value={firstHymn}
              onChange={(event) => setFirstHymn(Number(event.target.value))}
            >
              {hinos.map((hymn) => (
                <option key={hymn.id} value={hymn.id}>
                  {hymn.titulo}
                </option>
              ))}
            </select>
          </label>
          <label>
            Hino 2
            <select
              value={secondHymn}
              onChange={(event) => setSecondHymn(Number(event.target.value))}
            >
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
              <select
                value={alocacoes[instrumento] ?? ""}
                onChange={(event) =>
                  setAssignments((current) => ({
                    ...current,
                    [instrumento]: event.target.value,
                  }))
                }
              >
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
      )}
    </section>
  );
}
