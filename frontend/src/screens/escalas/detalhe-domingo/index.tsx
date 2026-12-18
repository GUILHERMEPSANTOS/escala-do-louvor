"use client";

import { useState } from "react";
import { Info, MessageCircle } from "lucide-react";
import { INSTRUMENTS, type Hymn, type SundayPlan } from "@/shared/types/types";
import { formatDate, hymnKeyLabel, musicianName, planSummary } from "@/shared/lib/format";
import { explicarEscala } from "../api/buscas";
import { useBuscas } from "@/shared/hooks/useBuscas";
import { fetchState } from "@/shared/lib/api";
import { APP_STATE_QUERY_KEY } from "@/shared/lib/queryKeys";
import { useEscalasActions } from "../hooks/useEscalasActions";

export function DetalheDomingo({ plano }: { plano: SundayPlan }) {
  const { loadState } = useBuscas({
    queryKey: APP_STATE_QUERY_KEY,
    queryFn: fetchState,
  });
  const { busy, atualizar, abrirWhatsApp } = useEscalasActions();
  const [editing, setEditing] = useState(false);
  const [copied, setCopied] = useState(false);
  const [whyLines, setWhyLines] = useState<string[] | null>(null);
  const [firstHymn, setFirstHymn] = useState<number>(plano.hinosIds[0]);
  const [secondHymn, setSecondHymn] = useState<number>(plano.hinosIds[1]);
  const [alocacoes, setAlocacoes] = useState<Record<string, string>>(() =>
    Object.fromEntries(
      INSTRUMENTS.map((instrumento) => [
        instrumento,
        String(plano.alocacoes[instrumento] ?? ""),
      ]),
    ),
  );

  if (loadState.status !== "success") return null;
  const { hinos, musicos } = loadState.data;

  const hymnById = (id: number): Hymn | undefined =>
    hinos.find((hymn) => hymn.id === id);

  const copySummary = async (): Promise<void> => {
    await navigator.clipboard.writeText(planSummary(plano, hinos, musicos));
    setCopied(true);
  };

  const saveAdjustments = async (): Promise<void> => {
    const nextAssignments: Record<string, number> = {};
    for (const instrumento of INSTRUMENTS) {
      const value = alocacoes[instrumento] ?? "";
      if (value !== "") nextAssignments[instrumento] = Number(value);
    }
    await atualizar(plano.date, {
      hinosIds: [firstHymn, secondHymn],
      alocacoes: nextAssignments,
    });
    setEditing(false);
  };

  return (
    <section className="card detail" aria-labelledby="detalhe-titulo">
      <div className="detail-header">
        <h2 id="detalhe-titulo">Domingo {formatDate(plano.date)}</h2>
        <span className={plano.status === "confirmed" ? "badge confirmed" : "badge draft"}>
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
                  setAlocacoes((current) => ({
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
