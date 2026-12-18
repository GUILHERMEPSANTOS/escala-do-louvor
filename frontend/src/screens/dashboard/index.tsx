"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { CalendarPlus, MessageSquare } from "lucide-react";
import { useBuscas } from "@/shared/hooks/useBuscas";
import { fetchState } from "@/shared/lib/api";
import { APP_STATE_QUERY_KEY } from "@/shared/lib/queryKeys";
import { useUi } from "@/shared/context/UiContext";
import { ProximoDomingo } from "./proximo-domingo";
import { ListaPendencias } from "./lista-pendencias";
import { ProximosDomingos } from "./proximos-domingos";
import { todayIso } from "./utilidades";

export function DashboardScreen() {
  const router = useRouter();
  const { loadState } = useBuscas({
    queryKey: APP_STATE_QUERY_KEY,
    queryFn: fetchState,
  });
  const { setShowGuided } = useUi();
    
  if (loadState.status !== "success") return null;

  const today = todayIso();
  const ordered = [...loadState.data.escalas].sort((a, b) =>
    a.date.localeCompare(b.date),
  );
  const next =
    ordered.find((plan) => plan.date >= today) ?? ordered[ordered.length - 1];
  const upcoming = ordered.filter((plan) => plan.date >= today).slice(0, 6);

  return (
    <>
      {next === undefined ? (
        <section className="card empty">
          <h2>Nenhuma escala montada ainda</h2>
          <p>Monte o primeiro trimestre em 3 passos guiados.</p>
          <div className="actions" style={{ justifyContent: "center" }}>
            <button
              type="button"
              className="primary"
              onClick={() => {
                setShowGuided(true);
                router.push("/escalas");
              }}
            >
              <CalendarPlus size={18} aria-hidden /> Montar a primeira escala
            </button>
          </div>
        </section>
      ) : (
        <>
          <ProximoDomingo plano={next} />
          <ListaPendencias />
          <ProximosDomingos proximos={upcoming} />
        </>
      )}

      <section className="card chat-shortcut" aria-labelledby="atalho-chat">
        <div>
          <h2 id="atalho-chat">Pedir ajuda</h2>
          <p className="muted">
            Tire dúvidas sobre a escala, confira problemas ou gere o resumo da
            semana no Chat.
          </p>
        </div>
        <Link href="/chat" className="button-link">
          <MessageSquare size={18} aria-hidden /> Abrir Chat
        </Link>
      </section>
    </>
  );
}
