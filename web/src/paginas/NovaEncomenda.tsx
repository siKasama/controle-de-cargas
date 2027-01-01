import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState, type FormEvent, type InputHTMLAttributes } from 'react';
import { useNavigate } from 'react-router-dom';
import { api, type DadosFrete, type NovaEncomenda as Dados } from '../api';
import { Aviso } from '../componentes/Aviso';
import { useValorAdiado } from '../componentes/useValorAdiado';
import { formatarMoeda, formatarPeso } from '../formato';

const UFS = 'AC AL AM AP BA CE DF ES GO MA MG MS MT PA PB PE PI PR RJ RN RO RR RS SC SE SP TO'.split(' ');

const VAZIO = {
  remetente: '', cidadeOrigem: '', ufOrigem: '',
  destinatario: '', cidadeDestino: '', ufDestino: '',
  pesoKg: '', alturaCm: '', larguraCm: '', comprimentoCm: '', valorMercadoria: '',
};
type Formulario = typeof VAZIO;
type Campo = keyof Formulario;

/** Devolve os dados do frete, ou null enquanto faltar algum campo. */
function dadosDoFrete(f: Formulario): DadosFrete | null {
  const dados = {
    ufOrigem: f.ufOrigem,
    ufDestino: f.ufDestino,
    pesoKg: Number(f.pesoKg),
    alturaCm: Number(f.alturaCm),
    larguraCm: Number(f.larguraCm),
    comprimentoCm: Number(f.comprimentoCm),
    valorMercadoria: Number(f.valorMercadoria),
  };
  const completo =
    dados.ufOrigem && dados.ufDestino && f.valorMercadoria !== '' && dados.valorMercadoria >= 0 &&
    dados.pesoKg > 0 && dados.alturaCm >= 1 && dados.larguraCm >= 1 && dados.comprimentoCm >= 1;
  return completo ? dados : null;
}

export function NovaEncomenda() {
  const [form, setForm] = useState(VAZIO);
  const navegar = useNavigate();
  const consultas = useQueryClient();

  const formAdiado = useValorAdiado(form);
  const paraSimular = dadosDoFrete(formAdiado);
  const simulacao = useQuery({
    queryKey: ['simulacao', paraSimular],
    queryFn: ({ signal }) => api.simular(paraSimular!, signal),
    enabled: paraSimular !== null,
  });

  const registro = useMutation({
    mutationFn: (dados: Dados) => api.registrar(dados),
    onSuccess: (encomenda) => {
      consultas.setQueryData(['encomenda', encomenda.codigo], encomenda);
      consultas.invalidateQueries({ queryKey: ['encomendas'] });
      consultas.invalidateQueries({ queryKey: ['painel'] });
      navegar(`/encomendas/${encomenda.codigo}`);
    },
  });

  function enviar(evento: FormEvent) {
    evento.preventDefault();
    const frete = dadosDoFrete(form);
    if (!frete) return;
    const { remetente, destinatario, cidadeOrigem, cidadeDestino } = form;
    registro.mutate({ ...frete, remetente, destinatario, cidadeOrigem, cidadeDestino });
  }

  const ligar = (campo: Campo) => ({
    value: form[campo],
    onChange: (e: { target: { value: string } }) => setForm((f) => ({ ...f, [campo]: e.target.value })),
  });

  return (
    <>
      <h1>Nova encomenda</h1>
      <form className="duas-colunas" onSubmit={enviar}>
        <div>
          <fieldset>
            <legend>Origem</legend>
            <Entrada rotulo="Remetente" maxLength={120} {...ligar('remetente')} />
            <div className="linha">
              <Entrada rotulo="Cidade de origem" maxLength={80} {...ligar('cidadeOrigem')} />
              <SelecaoUf rotulo="UF de origem" {...ligar('ufOrigem')} />
            </div>
          </fieldset>
          <fieldset>
            <legend>Destino</legend>
            <Entrada rotulo="Destinatário" maxLength={120} {...ligar('destinatario')} />
            <div className="linha">
              <Entrada rotulo="Cidade de destino" maxLength={80} {...ligar('cidadeDestino')} />
              <SelecaoUf rotulo="UF de destino" {...ligar('ufDestino')} />
            </div>
          </fieldset>
          <fieldset>
            <legend>Volume</legend>
            <div className="grade">
              <Entrada rotulo="Peso (kg)" type="number" min="0.01" max="30000" step="0.01" {...ligar('pesoKg')} />
              <Entrada rotulo="Altura (cm)" type="number" min="1" max="1500" step="0.01" {...ligar('alturaCm')} />
              <Entrada rotulo="Largura (cm)" type="number" min="1" max="1500" step="0.01" {...ligar('larguraCm')} />
              <Entrada rotulo="Comprimento (cm)" type="number" min="1" max="1500" step="0.01" {...ligar('comprimentoCm')} />
              <Entrada rotulo="Valor da mercadoria (R$)" type="number" min="0" max="10000000" step="0.01" {...ligar('valorMercadoria')} />
            </div>
          </fieldset>
        </div>

        <aside className="resumo" aria-live="polite">
          <h2>Frete</h2>
          {simulacao.data && paraSimular ? (
            <>
              <p className="total">{formatarMoeda(simulacao.data.total)}</p>
              <dl className="dados">
                <dt>Peso cobrado</dt>
                <dd>{formatarPeso(simulacao.data.pesoCobradoKg)}</dd>
                <dt>Frete peso</dt>
                <dd>{formatarMoeda(simulacao.data.fretePeso)}</dd>
                <dt>Ad valorem</dt>
                <dd>{formatarMoeda(simulacao.data.adValorem)}</dd>
                <dt>Prazo</dt>
                <dd>{simulacao.data.prazoDiasUteis} dias úteis</dd>
              </dl>
              {simulacao.data.pesoCobradoKg > paraSimular.pesoKg && (
                <p className="nota">O volume ocupa mais espaço do que pesa, então o frete usa o peso cubado.</p>
              )}
            </>
          ) : (
            !simulacao.isError && <p>Preencha as UFs e os dados do volume para ver o valor.</p>
          )}
          {simulacao.isError && <Aviso erro={simulacao.error} />}
          {registro.isError && <Aviso erro={registro.error} />}
          <button className="botao destaque" disabled={registro.isPending}>
            {registro.isPending ? 'Registrando…' : 'Registrar encomenda'}
          </button>
        </aside>
      </form>
    </>
  );
}

function Entrada({ rotulo, ...resto }: { rotulo: string } & InputHTMLAttributes<HTMLInputElement>) {
  return (
    <label className="campo cresce">
      {rotulo}
      <input required {...resto} />
    </label>
  );
}

interface SelecaoUfProps {
  rotulo: string;
  value: string;
  onChange: (e: { target: { value: string } }) => void;
}

function SelecaoUf({ rotulo, ...resto }: SelecaoUfProps) {
  return (
    <label className="campo">
      {rotulo}
      <select required {...resto}>
        <option value="" />
        {UFS.map((uf) => (
          <option key={uf}>{uf}</option>
        ))}
      </select>
    </label>
  );
}
