import type { Instrument } from "@/shared/types/types";

export interface ControleIndisponibilidadeProps {
  musicianId: number;
  musicianName: string;
  datas: readonly string[];
  busy: boolean;
  onDefinirIndisponiveis: (
    musicianId: number,
    datas: string[],
  ) => Promise<unknown>;
  onRemover: (musicianId: number) => Promise<unknown>;
}

export interface FormularioNovoMusicoProps {
  busy: boolean;
  onCriar: (payload: {
    name: string;
    instrumentos: Instrument[];
  }) => Promise<unknown>;
}
