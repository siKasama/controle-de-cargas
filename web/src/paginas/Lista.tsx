import { keepPreviousData, useQuery } from '@tanstack/react-query';
import { useEffect, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { api, type Status } from '../api';
import { Aviso } from '../componentes/Aviso';
import { SeloStatus } from '../componentes/SeloStatus';
import { useValorAdiado } from '../componentes/useValorAdiado';
import { formatarData, formatarMoeda, rotuloStatus } from '../formato';

export function Lista() {
  // Os filtros ficam na URL: dá para compartilhar o link e usar o botão Voltar.
  const [filtros, setFiltros] = useSearchParams();
  const buscaNaUrl = filtros.get('busca') ?? '';
  const [busca, setBusca] = useState(buscaNaUrl);
  const buscaAdiada = useValorAdiado(busca);

  const painel = useQuery({ queryKey: ['painel'], queryFn: ({ signal }) => api.painel(signal) });
  const lista = useQuery({
    queryKey: ['encomendas', filtros.toString()],
    queryFn: ({ signal }) => api.listar(filtros, signal),
    placeholderData: keepPreviousData,
  });

  function filtrar(mudancas: Record<string, string>) {
    setFiltros(
      (atuais) => {
        const novos = new URLSearchParams(atuais);
        novos.delete('pagina');
        for (const [chave, valor] of Object.entries(mudancas)) {
          if (valor) novos.set(chave, valor);
          else novos.delete(chave);
        }
        return novos;
      },
      { replace: true },
    );
  }

  useEffect(() => {
    if (buscaAdiada !== buscaNaUrl) filtrar({ busca: buscaAdiada });
    // Só reage ao que foi digitado; os outros filtros já atualizam a URL direto.
  }, [buscaAdiada]);

  const dados = lista.data;
  const pagina = dados?.numero ?? 1;
  const totalPaginas = dados ? Math.max(1, Math.ceil(dados.total / dados.tamanho)) : 1;
  const temFiltro = ['busca', 'status', 'atrasadas'].some((f) => filtros.has(f));

  return (
    <>
      <h1>Encomendas</h1>

      {painel.data && (
        <dl className="painel">
          <div>
            <dt>Em aberto</dt>
            <dd>{painel.data.emAberto}</dd>
          </div>
          <div className={painel.data.atrasadas > 0 ? 'alerta' : undefined}>
            <dt>Atrasadas</dt>
            <dd>{painel.data.atrasadas}</dd>
          </div>
          <div>
            <dt>Entregues</dt>
            <dd>{painel.data.entregues}</dd>
          </div>
          <div>
            <dt>Frete em aberto</dt>
            <dd>{formatarMoeda(painel.data.freteEmAberto)}</dd>
          </div>
        </dl>
      )}

      <div className="filtros">
        <label className="campo cresce">
          Buscar
          <input
            type="search"
            value={busca}
            maxLength={120}
            placeholder="Código, remetente ou destinatário"
            onChange={(e) => setBusca(e.target.value)}
          />
        </label>
        <label className="campo">
          Status
          <select value={filtros.get('status') ?? ''} onChange={(e) => filtrar({ status: e.target.value })}>
            <option value="">Todos</option>
            {(Object.keys(rotuloStatus) as Status[]).map((s) => (
              <option key={s} value={s}>
                {rotuloStatus[s]}
              </option>
            ))}
          </select>
        </label>
        <label className="marcar">
          <input
            type="checkbox"
            checked={filtros.get('atrasadas') === 'true'}
            onChange={(e) => filtrar({ atrasadas: e.target.checked ? 'true' : '' })}
          />
          Só atrasadas
        </label>
      </div>

      {lista.isPending && <p role="status">Carregando encomendas…</p>}
      {lista.isError && <Aviso erro={lista.error} aoTentarDeNovo={() => lista.refetch()} />}
      {dados && dados.itens.length === 0 && (
        <p className="vazio">
          {temFiltro ? 'Nenhuma encomenda corresponde aos filtros.' : 'Nenhuma encomenda registrada ainda.'}
        </p>
      )}

      {dados && dados.itens.length > 0 && (
        <>
          <table className="tabela">
            <thead>
              <tr>
                <th>Código</th>
                <th>Remetente e destinatário</th>
                <th>Rota</th>
                <th>Status</th>
                <th>Prazo</th>
                <th className="num">Frete</th>
              </tr>
            </thead>
            <tbody>
              {dados.itens.map((e) => (
                <tr key={e.codigo}>
                  <td data-rotulo="Código">
                    <Link to={`/encomendas/${e.codigo}`} className="codigo">
                      {e.codigo}
                    </Link>
                  </td>
                  <td data-rotulo="De / para">
                    <span>
                      {e.remetente}
                      <small>para {e.destinatario}</small>
                    </span>
                  </td>
                  <td data-rotulo="Rota">
                    <span>
                      {e.origem}
                      <small>até {e.destino}</small>
                    </span>
                  </td>
                  <td data-rotulo="Status">
                    <SeloStatus status={e.status} />
                  </td>
                  <td data-rotulo="Prazo">
                    <span className={e.atrasada ? 'atrasada' : undefined}>
                      {formatarData(e.prazoEntrega)}
                      {e.atrasada && <small>Atrasada</small>}
                    </span>
                  </td>
                  <td data-rotulo="Frete" className="num">
                    {formatarMoeda(e.valorFrete)}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>

          {totalPaginas > 1 && (
            <nav className="paginacao" aria-label="Páginas">
              <button className="botao" disabled={pagina <= 1} onClick={() => filtrar({ pagina: String(pagina - 1) })}>
                Anterior
              </button>
              <span>
                Página {pagina} de {totalPaginas}
              </span>
              <button
                className="botao"
                disabled={pagina >= totalPaginas}
                onClick={() => filtrar({ pagina: String(pagina + 1) })}
              >
                Próxima
              </button>
            </nav>
          )}
        </>
      )}
    </>
  );
}
