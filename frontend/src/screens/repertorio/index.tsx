"use client";

import { useState } from "react";
import { useBuscas } from "@/shared/hooks/useBuscas";
import { fetchState } from "@/shared/lib/api";
import { APP_STATE_QUERY_KEY } from "@/shared/lib/queryKeys";
import { useRepertorioActions } from "./hooks/useRepertorioActions";
import { LinhaTempoUso } from "./linha-tempo-uso";
import { ListaRepertorio } from "./lista-repertorio";
import type { VisaoHinos } from "./tipos";

export function RepertorioScreen() {
  const { loadState } = useBuscas({
    queryKey: APP_STATE_QUERY_KEY,
    queryFn: fetchState,
  });
  const { busy, salvar, criar, remover } = useRepertorioActions();
  const [visao, setVisao] = useState<VisaoHinos>("repertorio");

  if (loadState.status !== "success") return null;
  const { hinos, escalas } = loadState.data;

  const criarPorTitulo = async (titulo: string): Promise<void> => {
    await criar({
      titulo,
      tomMusical: "",
      tomReferencia: "",
      letra: "",
      palavrasChave: [],
    });
  };

  return (
    <section className="card hinos-screen" aria-labelledby="hinos-titulo">
      <div className="hinos-header">
        <h2 id="hinos-titulo">Hinos</h2>
        <div
          className="hinos-view-switch"
          role="group"
          aria-label="Visões da aba Hinos"
        >
          <button
            type="button"
            className={
              visao === "repertorio"
                ? "hinos-view-btn active"
                : "hinos-view-btn"
            }
            aria-pressed={visao === "repertorio"}
            onClick={() => setVisao("repertorio")}
          >
            Repertório
          </button>
          <button
            type="button"
            className={
              visao === "uso" ? "hinos-view-btn active" : "hinos-view-btn"
            }
            aria-pressed={visao === "uso"}
            onClick={() => setVisao("uso")}
          >
            Uso nas escalas
          </button>
        </div>
      </div>

      {visao === "repertorio" ? (
        <ListaRepertorio
          hinos={hinos}
          busy={busy}
          onSalvar={async (hino) => {
            await salvar(hino);
          }}
          onCriar={criarPorTitulo}
          onRemover={async (id) => {
            await remover(id);
          }}
        />
      ) : (
        <LinhaTempoUso escalas={escalas} hinos={hinos} />
      )}
    </section>
  );
}
