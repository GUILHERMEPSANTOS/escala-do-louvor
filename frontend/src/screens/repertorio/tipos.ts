import type { Hymn, SundayPlan } from "@/shared/types/types";

export type VisaoHinos = "repertorio" | "uso";

export interface RascunhoHino {
  tomMusical: string;
  palavrasChave: string;
}

export type EstadoDomingoTimeline =
  | "hoje"
  | "proximo"
  | "programado"
  | "utilizado";

export interface HinoNaSessao {
  ordem: number;
  hinoId: number;
  titulo: string;
  tomEquipe: string | null;
  removido: boolean;
}

export interface GrupoDomingoUso {
  date: string;
  status: SundayPlan["status"];
  estado: EstadoDomingoTimeline;
  hinos: readonly HinoNaSessao[];
}

export interface LinhaTempoAgrupada {
  proximos: readonly GrupoDomingoUso[];
  anteriores: readonly GrupoDomingoUso[];
}

export interface PaginaHinos {
  itens: readonly Hymn[];
  paginaAtual: number;
  totalPaginas: number;
  inicio: number;
  fim: number;
  totalItens: number;
}

export interface BarraBuscaRepertorioProps {
  busca: string;
  onBuscaChange: (valor: string) => void;
  onLimpar: () => void;
  resumoContagem: string;
}

export interface PaginacaoRepertorioProps {
  paginaAtual: number;
  totalPaginas: number;
  resumoContagem: string;
  onAnterior: () => void;
  onProxima: () => void;
}

export interface ItemHinoProps {
  hino: Hymn;
  busy: boolean;
  editando: boolean;
  confirmandoRemocao: boolean;
  onIniciarEdicao: () => void;
  onCancelarEdicao: () => void;
  onAlteracaoSuja: (suja: boolean) => void;
  onSalvar: (hinoAtualizado: Hymn) => Promise<void>;
  onIniciarRemocao: () => void;
  onCancelarRemocao: () => void;
  onConfirmarRemocao: () => Promise<void>;
}

export interface FormularioNovoHinoProps {
  busy: boolean;
  onAdicionar: (titulo: string) => Promise<void>;
  onCancelar: () => void;
}

export interface ListaRepertorioProps {
  hinos: readonly Hymn[];
  busy: boolean;
  onEdicaoSujaChange: (tituloHino: string | null) => void;
  onSalvar: (hino: Hymn) => Promise<void>;
  onCriar: (titulo: string) => Promise<void>;
  onRemover: (id: number) => Promise<void>;
}

export interface GrupoDomingoProps {
  grupo: GrupoDomingoUso;
}

export interface LinhaTempoUsoProps {
  escalas: readonly SundayPlan[];
  hinos: readonly Hymn[];
}
