import type { Hymn } from "@/shared/types/types";

export interface ItemHinoEdicaoProps {
  hino: Hymn;
  onCancelar: () => void;
  onSalvo: () => void;
}

export interface ItemHinoRemocaoProps {
  hino: Hymn;
  onCancelar: () => void;
}
