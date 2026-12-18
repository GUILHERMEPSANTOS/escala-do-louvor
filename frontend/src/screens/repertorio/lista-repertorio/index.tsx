"use client";

import { useState } from "react";
import { Plus } from "lucide-react";
import type { Hymn } from "@/shared/types/types";
import { BarraBuscaRepertorio } from "../barra-busca-repertorio";
import { FormularioNovoHino } from "../formulario-novo-hino";
import { ItemHino } from "../item-hino";
import { PaginacaoRepertorio } from "../paginacao-repertorio";
import type { ListaRepertorioProps } from "../tipos";
import {
  filtrarHinos,
  formatarResumoContagem,
  ordenarHinos,
  paginarHinos,
} from "../utilidades";

export function ListaRepertorio({
  hinos,
  busy,
  onEdicaoSujaChange,
  onSalvar,
  onCriar,
  onRemover,
}: ListaRepertorioProps) {
  const [adicionando, setAdicionando] = useState(false);
  const [editandoId, setEditandoId] = useState<number | null>(null);
  const [removendoId, setRemovendoId] = useState<number | null>(null);
  const [busca, setBusca] = useState("");
  const [pagina, setPagina] = useState(1);
  const [edicaoSujaTitulo, setEdicaoSujaTitulo] = useState<string | null>(null);
  const [paginaPendente, setPaginaPendente] = useState<number | null>(null);

  const hinosOrdenados = ordenarHinos(hinos);
  const hinosFiltrados = filtrarHinos(hinosOrdenados, busca);
  const paginacao = paginarHinos(hinosFiltrados, pagina);
  const temBusca = busca.trim() !== "";
  const resumoContagem = formatarResumoContagem(
    paginacao,
    hinos.length,
    temBusca,
  );

  const atualizarEdicaoSuja = (titulo: string | null): void => {
    setEdicaoSujaTitulo(titulo);
    onEdicaoSujaChange(titulo);
    if (titulo === null) {
      setPaginaPendente(null);
    }
  };

  const handleBuscaChange = (valor: string): void => {
    setBusca(valor);
    setPagina(1);
    setPaginaPendente(null);
  };

  const limparBusca = (): void => {
    setBusca("");
    setPagina(1);
    setPaginaPendente(null);
  };

  const solicitarMudancaPagina = (proximaPagina: number): void => {
    if (proximaPagina === paginacao.paginaAtual) return;
    if (edicaoSujaTitulo !== null) {
      setPaginaPendente(proximaPagina);
      return;
    }
    setEditandoId(null);
    setRemovendoId(null);
    setPaginaPendente(null);
    setPagina(proximaPagina);
  };

  const descartarEMudarPagina = (): void => {
    if (paginaPendente === null) return;
    setPagina(paginaPendente);
    setPaginaPendente(null);
    setEditandoId(null);
    atualizarEdicaoSuja(null);
  };

  const handleAdicionar = async (titulo: string): Promise<void> => {
    await onCriar(titulo);
    setAdicionando(false);
  };

  const handleSalvar = async (hinoAtualizado: Hymn): Promise<void> => {
    await onSalvar(hinoAtualizado);
    setEditandoId(null);
    atualizarEdicaoSuja(null);
  };

  const handleConfirmarRemocao = async (id: number): Promise<void> => {
    await onRemover(id);
    setRemovendoId(null);
  };

  return (
    <div className="hinos-repertorio">
      <div className="hinos-toolbar">
        {!adicionando && (
          <button
            type="button"
            className="primary"
            disabled={busy}
            onClick={() => {
              setEditandoId(null);
              setRemovendoId(null);
              atualizarEdicaoSuja(null);
              setAdicionando(true);
            }}
          >
            <Plus size={18} aria-hidden /> Adicionar hino
          </button>
        )}
      </div>

      {adicionando && (
        <FormularioNovoHino
          busy={busy}
          onAdicionar={handleAdicionar}
          onCancelar={() => setAdicionando(false)}
        />
      )}

      {hinos.length > 0 && (
        <BarraBuscaRepertorio
          busca={busca}
          onBuscaChange={handleBuscaChange}
          onLimpar={limparBusca}
          resumoContagem={resumoContagem}
        />
      )}

      {paginaPendente !== null && edicaoSujaTitulo !== null && (
        <div className="hinos-unsaved-banner" role="alert">
          <p>
            Você tem alterações não salvas em &ldquo;{edicaoSujaTitulo}&rdquo;.
          </p>
          <div className="hinos-item-actions">
            <button type="button" onClick={() => setPaginaPendente(null)}>
              Continuar editando
            </button>
            <button
              type="button"
              className="primary"
              onClick={descartarEMudarPagina}
            >
              Descartar e mudar de página
            </button>
          </div>
        </div>
      )}

      {hinos.length === 0 ? (
        <p className="empty">Nenhum hino cadastrado ainda.</p>
      ) : hinosFiltrados.length === 0 ? (
        <div className="hinos-empty-search">
          <p className="empty">Nenhum hino encontrado para sua busca.</p>
          <button type="button" onClick={limparBusca}>
            Limpar busca
          </button>
        </div>
      ) : (
        <>
          <div className="hinos-table-wrap">
            <table className="hinos-table">
              <thead>
                <tr>
                  <th scope="col">Nome</th>
                  <th scope="col">Referência</th>
                  <th scope="col">Equipe</th>
                  <th scope="col">Palavras-chave</th>
                  <th scope="col">Uso</th>
                  <th scope="col" className="hinos-th-acoes">
                    Ações
                  </th>
                </tr>
              </thead>
              <tbody>
                {paginacao.itens.map((hino) => (
                  <ItemHino
                    key={hino.id}
                    hino={hino}
                    busy={busy}
                    editando={editandoId === hino.id}
                    confirmandoRemocao={removendoId === hino.id}
                    onIniciarEdicao={() => {
                      setAdicionando(false);
                      setRemovendoId(null);
                      setPaginaPendente(null);
                      setEditandoId(hino.id);
                    }}
                    onCancelarEdicao={() => {
                      setEditandoId(null);
                      atualizarEdicaoSuja(null);
                    }}
                    onAlteracaoSuja={(suja) => {
                      atualizarEdicaoSuja(suja ? hino.titulo : null);
                    }}
                    onSalvar={handleSalvar}
                    onIniciarRemocao={() => {
                      setAdicionando(false);
                      setEditandoId(null);
                      atualizarEdicaoSuja(null);
                      setRemovendoId(hino.id);
                    }}
                    onCancelarRemocao={() => setRemovendoId(null)}
                    onConfirmarRemocao={() => handleConfirmarRemocao(hino.id)}
                  />
                ))}
              </tbody>
            </table>
          </div>

          <PaginacaoRepertorio
            paginaAtual={paginacao.paginaAtual}
            totalPaginas={paginacao.totalPaginas}
            resumoContagem={resumoContagem}
            onAnterior={() =>
              solicitarMudancaPagina(paginacao.paginaAtual - 1)
            }
            onProxima={() =>
              solicitarMudancaPagina(paginacao.paginaAtual + 1)
            }
          />
        </>
      )}
    </div>
  );
}
