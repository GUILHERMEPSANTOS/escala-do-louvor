"use client";

import { useRouter } from "next/navigation";
import type { SundayPlan } from "@/shared/types/types";
import { formatDate } from "@/shared/lib/format";
import { useBuscas } from "@/shared/hooks/useBuscas";
import { fetchState } from "@/shared/lib/api";
import { APP_STATE_QUERY_KEY } from "@/shared/lib/queryKeys";
import { useUi } from "@/shared/context/UiContext";

export function ProximosDomingos({ proximos }: { proximos: SundayPlan[] }) {
  const router = useRouter();
  const { loadState } = useBuscas({
    queryKey: APP_STATE_QUERY_KEY,
    queryFn: fetchState,
  });
  const { setSelectedDate } = useUi();
  if (loadState.status !== "success") return null;

  const { hinos } = loadState.data;

  return (
    <section className="card" aria-labelledby="proximos">
      <h2 id="proximos">Próximos domingos</h2>
      <ul className="upcoming-list">
        {proximos.map((plan) => (
          <li key={plan.date}>
            <button
              type="button"
              className="upcoming-row"
              onClick={() => {
                setSelectedDate(plan.date);
                router.push("/escalas");
              }}
            >
              <span>
                <strong>{formatDate(plan.date)}</strong> ·{" "}
                {plan.hinosIds
                  .map((id) => hinos.find((h) => h.id === id)?.titulo ?? "")
                  .join(" + ")}
              </span>
              <span className={plan.status === "confirmed" ? "badge confirmed" : "badge draft"}>
                {plan.status === "confirmed" ? "Confirmado" : "Rascunho"}
              </span>
            </button>
          </li>
        ))}
      </ul>
    </section>
  );
}
