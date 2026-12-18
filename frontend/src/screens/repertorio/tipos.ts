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
}

export interface ListaRepertorioProps {
  hinos: readonly Hymn[];
  onEdicaoSujaChange: (tituloHino: string | null) => void;
}

export interface GrupoDomingoProps {
  grupo: GrupoDomingoUso;
}

export interface LinhaTempoUsoProps {
  escalas: readonly SundayPlan[];
  hinos: readonly Hymn[];
}

export type ModoListaRepertorio =
  | { tipo: "idle" }
  | { tipo: "adicionando" }
  | {
      tipo: "editando";
      hinoId: number;
      edicaoSujaTitulo: string | null;
      paginaPendente: number | null;
    }
  | { tipo: "removendo"; hinoId: number };

export interface RepertorioListaContextValue {
  busy: boolean;
  adicionando: boolean;
  editandoId: number | null;
  removendoId: number | null;
  busca: string;
  edicaoSujaTitulo: string | null;
  paginaPendente: number | null;
  hinosFiltrados: readonly Hymn[];
  paginacao: PaginaHinos;
  resumoContagem: string;
  abrirAdicionar: () => void;
  fecharAdicionar: () => void;
  adicionarHino: (titulo: string) => Promise<void>;
  iniciarEdicao: (hinoId: number) => void;
  cancelarEdicao: () => void;
  marcarEdicaoSuja: (tituloHino: string | null) => void;
  salvarHino: (hinoAtualizado: Hymn) => Promise<void>;
  iniciarRemocao: (hinoId: number) => void;
  cancelarRemocao: () => void;
  confirmarRemocao: (hinoId: number) => Promise<void>;
  alterarBusca: (valor: string) => void;
  limparBusca: () => void;
  solicitarMudancaPagina: (proximaPagina: number) => void;
  cancelarMudancaPagina: () => void;
  descartarEMudarPagina: () => void;
}

export interface RepertorioListaProviderProps {
  hinos: readonly Hymn[];
  onEdicaoSujaChange: (tituloHino: string | null) => void;
  children: React.ReactNode;
}
