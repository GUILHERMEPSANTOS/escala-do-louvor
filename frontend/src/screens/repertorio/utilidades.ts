import type { Hymn, SundayPlan } from "@/shared/types/types";
import type {
  EstadoDomingoTimeline,
  GrupoDomingoUso,
  HinoNaSessao,
  LinhaTempoAgrupada,
} from "./tipos";

export function hojeIso(): string {
  const now = new Date();
  const year = now.getFullYear();
  const month = String(now.getMonth() + 1).padStart(2, "0");
  const day = String(now.getDate()).padStart(2, "0");
  return `${year}-${month}-${day}`;
}

export function estadoDerivadoDoDomingo(
  dataIso: string,
  hoje: string,
  ehProximoFuturo = false,
): EstadoDomingoTimeline {
  if (dataIso === hoje) return "hoje";
  if (dataIso < hoje) return "utilizado";
  return ehProximoFuturo ? "proximo" : "programado";
}

export function rotuloEstadoDomingo(estado: EstadoDomingoTimeline): string {
  switch (estado) {
    case "hoje":
      return "hoje";
    case "proximo":
      return "próximo domingo";
    case "programado":
      return "programado";
    case "utilizado":
      return "utilizado";
  }
}

function mapearHinosDaSessao(
  hinosIds: readonly number[],
  hinoPorId: ReadonlyMap<number, Hymn>,
): readonly HinoNaSessao[] {
  return hinosIds.map((hinoId, index) => {
    const hino = hinoPorId.get(hinoId);
    if (hino === undefined) {
      return {
        ordem: index + 1,
        hinoId,
        titulo: "Hino removido",
        tomEquipe: null,
        removido: true,
      };
    }
    return {
      ordem: index + 1,
      hinoId,
      titulo: hino.titulo,
      tomEquipe: hino.tomMusical.trim() !== "" ? hino.tomMusical.trim() : null,
      removido: false,
    };
  });
}

export function agruparUsoPorDomingo(
  escalas: readonly SundayPlan[],
  hinos: readonly Hymn[],
  hoje: string,
): LinhaTempoAgrupada {
  const hinoPorId = new Map(hinos.map((hino) => [hino.id, hino]));

  const futurosOrdenados = escalas
    .filter((plan) => plan.date >= hoje)
    .sort((a, b) => a.date.localeCompare(b.date));

  const primeiroFuturoEstrito = futurosOrdenados.find(
    (plan) => plan.date > hoje,
  )?.date;

  const proximos: GrupoDomingoUso[] = futurosOrdenados.map((plan) => ({
    date: plan.date,
    status: plan.status,
    estado: estadoDerivadoDoDomingo(
      plan.date,
      hoje,
      plan.date === primeiroFuturoEstrito,
    ),
    hinos: mapearHinosDaSessao(plan.hinosIds, hinoPorId),
  }));

  const anteriores: GrupoDomingoUso[] = escalas
    .filter((plan) => plan.date < hoje)
    .sort((a, b) => b.date.localeCompare(a.date))
    .map((plan) => ({
      date: plan.date,
      status: plan.status,
      estado: estadoDerivadoDoDomingo(plan.date, hoje),
      hinos: mapearHinosDaSessao(plan.hinosIds, hinoPorId),
    }));

  return { proximos, anteriores };
}
