"use client";

import { useRouter } from "next/navigation";
import { CalendarCheck, MessageCircle } from "lucide-react";
import { INSTRUMENTS, type SundayPlan } from "@/shared/types/types";
import { formatDate, hymnKeyLabel, musicianName } from "@/shared/lib/format";
import { useBuscas } from "@/shared/hooks/useBuscas";
import { fetchState } from "@/shared/lib/api";
import { APP_STATE_QUERY_KEY } from "@/shared/lib/queryKeys";
import { useDashboardActions } from "../hooks/useDashboardActions";

export function ProximoDomingo({ plano }: { plano: SundayPlan }) {
  const router = useRouter();
  const { loadState } = useBuscas({
    queryKey: APP_STATE_QUERY_KEY,
    queryFn: fetchState,
  });
  const { busy, confirmarDomingo, abrirWhatsApp } = useDashboardActions();
  if (loadState.status !== "success") return null;

  const { hinos, musicos } = loadState.data;

  return (
    <section className="card" aria-labelledby="proximo-domingo">
      <div className="next-sunday-head">
        <div>
          <p className="muted">Próximo domingo</p>
          <p className="next-sunday-date" id="proximo-domingo">
            {formatDate(plano.date)}
          </p>
        </div>
        <span className={plano.status === "confirmed" ? "badge confirmed" : "badge draft"}>
          {plano.status === "confirmed"
            ? "Confirmado"
            : "Rascunho — a equipe ainda não foi avisada"}
        </span>
      </div>

      <ul className="hymn-lines">
        {plano.hinosIds.map((id) => {
          const hymn = hinos.find((item) => item.id === id);
          return (
            <li key={id}>
              <span>{hymn?.titulo ?? "Hino removido"}</span>
              <span className="key-badge">{hymnKeyLabel(hymn)}</span>
            </li>
          );
        })}
      </ul>

      <div className="team-grid" aria-label="Equipe do próximo domingo">
        {INSTRUMENTS.map((instrumento) => (
          <div className="team-item" key={instrumento}>
            <span>{instrumento}</span>
            <strong>{musicianName(musicos, plano.alocacoes[instrumento])}</strong>
          </div>
        ))}
      </div>

      <div className="actions">
        {plano.status === "draft" && (
          <button
            type="button"
            className="primary"
            disabled={busy}
            onClick={() => void confirmarDomingo(plano.date)}
          >
            <CalendarCheck size={18} aria-hidden /> Confirmar este domingo
          </button>
        )}
        <button type="button" onClick={() => router.push("/escalas")}>
          Ver a escala completa
        </button>
        <button type="button" onClick={() => void abrirWhatsApp(plano.date)}>
          <MessageCircle size={18} aria-hidden /> Avisar a equipe no WhatsApp
        </button>
      </div>
    </section>
  );
}
