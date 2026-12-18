"use client";

import { createContext, useContext, useState } from "react";
import type { Hymn } from "@/shared/types/types";
import { useRepertorioActions } from "./useRepertorioActions";
import {
  filtrarHinos,
  formatarResumoContagem,
  ordenarHinos,
  paginarHinos,
} from "../utilidades";
import type {
  ModoListaRepertorio,
  RepertorioListaContextValue,
  RepertorioListaProviderProps,
} from "../tipos";

const RepertorioListaContext =
  createContext<RepertorioListaContextValue | null>(null);

export function RepertorioListaProvider({
  hinos,
  onEdicaoSujaChange,
  children,
}: RepertorioListaProviderProps) {
  const { busy, salvar, criar, remover } = useRepertorioActions();
  const [modo, setModo] = useState<ModoListaRepertorio>({ tipo: "idle" });
  const [busca, setBusca] = useState("");
  const [pagina, setPagina] = useState(1);

  const adicionando = modo.tipo === "adicionando";
  const editandoId = modo.tipo === "editando" ? modo.hinoId : null;
  const removendoId = modo.tipo === "removendo" ? modo.hinoId : null;
  const edicaoSujaTitulo =
    modo.tipo === "editando" ? modo.edicaoSujaTitulo : null;
  const paginaPendente = modo.tipo === "editando" ? modo.paginaPendente : null;

  const hinosOrdenados = ordenarHinos(hinos);
  const hinosFiltrados = filtrarHinos(hinosOrdenados, busca);
  const paginacao = paginarHinos(hinosFiltrados, pagina);
  const temBusca = busca.trim() !== "";
  const resumoContagem = formatarResumoContagem(
    paginacao,
    hinos.length,
    temBusca,
  );

  const marcarEdicaoSuja = (titulo: string | null): void => {
    onEdicaoSujaChange(titulo);
    setModo((atual) =>
      atual.tipo === "editando"
        ? {
            ...atual,
            edicaoSujaTitulo: titulo,
            paginaPendente: titulo === null ? null : atual.paginaPendente,
          }
        : atual,
    );
  };

  const abrirAdicionar = (): void => {
    onEdicaoSujaChange(null);
    setModo({ tipo: "adicionando" });
  };

  const fecharAdicionar = (): void => {
    setModo({ tipo: "idle" });
  };

  const adicionarHino = async (titulo: string): Promise<void> => {
    await criar({
      titulo,
      tomMusical: "",
      tomReferencia: "",
      letra: "",
      palavrasChave: [],
    });
    setModo({ tipo: "idle" });
  };

  const iniciarEdicao = (hinoId: number): void => {
    setModo({
      tipo: "editando",
      hinoId,
      edicaoSujaTitulo: null,
      paginaPendente: null,
    });
  };

  const cancelarEdicao = (): void => {
    onEdicaoSujaChange(null);
    setModo({ tipo: "idle" });
  };

  const salvarHino = async (hinoAtualizado: Hymn): Promise<void> => {
    await salvar(hinoAtualizado);
    onEdicaoSujaChange(null);
    setModo({ tipo: "idle" });
  };

  const iniciarRemocao = (hinoId: number): void => {
    onEdicaoSujaChange(null);
    setModo({ tipo: "removendo", hinoId });
  };

  const cancelarRemocao = (): void => {
    setModo({ tipo: "idle" });
  };

  const confirmarRemocao = async (hinoId: number): Promise<void> => {
    await remover(hinoId);
    setModo({ tipo: "idle" });
  };

  const alterarBusca = (valor: string): void => {
    setBusca(valor);
    setPagina(1);
    setModo((atual) =>
      atual.tipo === "editando" ? { ...atual, paginaPendente: null } : atual,
    );
  };

  const limparBusca = (): void => {
    setBusca("");
    setPagina(1);
    setModo((atual) =>
      atual.tipo === "editando" ? { ...atual, paginaPendente: null } : atual,
    );
  };

  const solicitarMudancaPagina = (proximaPagina: number): void => {
    if (proximaPagina === paginacao.paginaAtual) return;
    if (modo.tipo === "editando" && modo.edicaoSujaTitulo !== null) {
      setModo({ ...modo, paginaPendente: proximaPagina });
      return;
    }
    setModo({ tipo: "idle" });
    setPagina(proximaPagina);
  };

  const cancelarMudancaPagina = (): void => {
    setModo((atual) =>
      atual.tipo === "editando" ? { ...atual, paginaPendente: null } : atual,
    );
  };

  const descartarEMudarPagina = (): void => {
    if (modo.tipo !== "editando" || modo.paginaPendente === null) return;
    setPagina(modo.paginaPendente);
    onEdicaoSujaChange(null);
    setModo({ tipo: "idle" });
  };

  return (
    <RepertorioListaContext.Provider
      value={{
        busy,
        adicionando,
        editandoId,
        removendoId,
        busca,
        edicaoSujaTitulo,
        paginaPendente,
        hinosFiltrados,
        paginacao,
        resumoContagem,
        abrirAdicionar,
        fecharAdicionar,
        adicionarHino,
        iniciarEdicao,
        cancelarEdicao,
        marcarEdicaoSuja,
        salvarHino,
        iniciarRemocao,
        cancelarRemocao,
        confirmarRemocao,
        alterarBusca,
        limparBusca,
        solicitarMudancaPagina,
        cancelarMudancaPagina,
        descartarEMudarPagina,
      }}
    >
      {children}
    </RepertorioListaContext.Provider>
  );
}

export function useRepertorioLista(): RepertorioListaContextValue {
  const ctx = useContext(RepertorioListaContext);
  if (ctx === null) {
    throw new Error(
      "useRepertorioLista deve ser usado dentro de RepertorioListaProvider",
    );
  }
  return ctx;
}
