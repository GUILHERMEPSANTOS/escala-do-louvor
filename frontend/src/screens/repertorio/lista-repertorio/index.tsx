"use client";

import { Plus } from "lucide-react";
import { BarraBuscaRepertorio } from "../barra-busca-repertorio";
import { FormularioNovoHino } from "../formulario-novo-hino";
import {
  RepertorioListaProvider,
  useRepertorioLista,
} from "../hooks/useRepertorioLista";
import { ItemHino } from "../item-hino";
import { PaginacaoRepertorio } from "../paginacao-repertorio";
import type { ListaRepertorioProps } from "../tipos";

function ListaRepertorioConteudo({ totalHinos }: { totalHinos: number }) {
  const {
    busy,
    adicionando,
    busca,
    edicaoSujaTitulo,
    paginaPendente,
    hinosFiltrados,
    paginacao,
    resumoContagem,
    abrirAdicionar,
    alterarBusca,
    limparBusca,
    solicitarMudancaPagina,
    cancelarMudancaPagina,
    descartarEMudarPagina,
  } = useRepertorioLista();

  return (
    <div className="hinos-repertorio">
      <div className="hinos-toolbar">
        {!adicionando && (
          <button
            type="button"
            className="primary"
            disabled={busy}
            onClick={abrirAdicionar}
          >
            <Plus size={18} aria-hidden /> Adicionar hino
          </button>
        )}
      </div>

      {adicionando && <FormularioNovoHino />}

      {totalHinos > 0 && (
        <BarraBuscaRepertorio
          busca={busca}
          onBuscaChange={alterarBusca}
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
            <button type="button" onClick={cancelarMudancaPagina}>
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

      {totalHinos === 0 ? (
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
                  <ItemHino key={hino.id} hino={hino} />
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

export function ListaRepertorio({
  hinos,
  onEdicaoSujaChange,
}: ListaRepertorioProps) {
  return (
    <RepertorioListaProvider
      hinos={hinos}
      onEdicaoSujaChange={onEdicaoSujaChange}
    >
      <ListaRepertorioConteudo totalHinos={hinos.length} />
    </RepertorioListaProvider>
  );
}
