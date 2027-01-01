import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState, type FormEvent } from 'react';
import { Link, useParams } from 'react-router-dom';
import { api, type EncomendaDetalhe, type NovoEvento, type Status } from '../api';
import { Aviso } from '../componentes/Aviso';
import { SeloStatus } from '../componentes/SeloStatus';
import { formatarData, formatarDataHora, formatarMoeda, formatarPeso, rotuloStatus } from '../formato';

const ETAPAS: Status[] = ['Registrada', 'EmTransito', 'SaiuParaEntrega', 'Entregue'];

export function Detalhe() {
  const { codigo = '' } = useParams();
  const consulta = useQuery({
    queryKey: ['encomenda', codigo],
    queryFn: ({ signal }) => api.obter(codigo, signal),
  });

  if (consulta.isPending) return <p role="status">Carregando encomenda…</p>;
  if (consulta.isError) return <Aviso erro={consulta.error} aoTentarDeNovo={() => consulta.refetch()} />;

  const e = consulta.data;
  return (
    <>
      <p>
        <Link to="/">Voltar para a lista</Link>
      </p>
      <div className="titulo">
        <h1 className="codigo">{e.codigo}</h1>
        <SeloStatus status={e.status} />
        {e.atrasada && <span className="atrasada">Atrasada</span>}
      </div>

      <Rota encomenda={e} />

      <div className="duas-colunas">
        <section>
          <h2>Histórico</h2>
          <ol className="historico">
            {e.eventos.map((evento, i) => (
              <li key={e.eventos.length - i}>
                <strong>{rotuloStatus[evento.status]}</strong>
                <span>{evento.local}</span>
                {evento.observacao && <span>{evento.observacao}</span>}
                <time dateTime={evento.registradoEm}>{formatarDataHora(evento.registradoEm)}</time>
              </li>
            ))}
          </ol>
        </section>

        <aside>
          {e.proximosStatus.length > 0 && <FormularioEvento key={e.eventos.length} encomenda={e} />}
          <div className="resumo">
            <h2>Dados da carga</h2>
            <dl className="dados">
              <dt>Remetente</dt>
              <dd>{e.remetente}</dd>
              <dt>Destinatário</dt>
              <dd>{e.destinatario}</dd>
              <dt>Peso</dt>
              <dd>{formatarPeso(e.pesoKg)}</dd>
              <dt>Peso cobrado</dt>
              <dd>{formatarPeso(e.pesoCobradoKg)}</dd>
              <dt>Mercadoria</dt>
              <dd>{formatarMoeda(e.valorMercadoria)}</dd>
              <dt>Frete</dt>
              <dd>{formatarMoeda(e.valorFrete)}</dd>
              <dt>Prazo</dt>
              <dd>{formatarData(e.prazoEntrega)}</dd>
            </dl>
          </div>
        </aside>
      </div>
    </>
  );
}

function Rota({ encomenda: e }: { encomenda: EncomendaDetalhe }) {
  const atual = ETAPAS.indexOf(e.status); // -1 quando cancelada
  return (
    <div className="rota">
      <div className="pontas">
        <span>{e.origem}</span>
        <span>{e.destino}</span>
      </div>
      <ol>
        {ETAPAS.map((etapa, i) => (
          <li key={etapa} className={i <= atual ? 'feita' : undefined} aria-current={i === atual ? 'step' : undefined}>
            {rotuloStatus[etapa]}
          </li>
        ))}
      </ol>
    </div>
  );
}

function FormularioEvento({ encomenda }: { encomenda: EncomendaDetalhe }) {
  // A API informa os próximos status válidos, e a regra não precisa ser repetida aqui.
  const [status, setStatus] = useState<Status>(encomenda.proximosStatus[0]!);
  const [local, setLocal] = useState('');
  const [observacao, setObservacao] = useState('');
  const consultas = useQueryClient();

  const registro = useMutation({
    mutationFn: (evento: NovoEvento) => api.registrarEvento(encomenda.codigo, evento),
    onSuccess: (atualizada) => {
      consultas.setQueryData(['encomenda', encomenda.codigo], atualizada);
      consultas.invalidateQueries({ queryKey: ['encomendas'] });
      consultas.invalidateQueries({ queryKey: ['painel'] });
    },
  });

  function enviar(evento: FormEvent) {
    evento.preventDefault();
    registro.mutate({ status, local, observacao: observacao || undefined });
  }

  return (
    <form className="resumo" onSubmit={enviar}>
      <h2>Registrar evento</h2>
      <label className="campo">
        Novo status
        <select value={status} onChange={(e) => setStatus(e.target.value as Status)}>
          {encomenda.proximosStatus.map((s) => (
            <option key={s} value={s}>
              {rotuloStatus[s]}
            </option>
          ))}
        </select>
      </label>
      <label className="campo">
        Local
        <input required maxLength={120} value={local} placeholder="Cidade/UF" onChange={(e) => setLocal(e.target.value)} />
      </label>
      <label className="campo">
        Observação
        <textarea maxLength={300} rows={2} value={observacao} onChange={(e) => setObservacao(e.target.value)} />
      </label>
      {registro.isError && <Aviso erro={registro.error} />}
      <button className="botao destaque" disabled={registro.isPending}>
        {registro.isPending ? 'Salvando…' : 'Salvar evento'}
      </button>
    </form>
  );
}
