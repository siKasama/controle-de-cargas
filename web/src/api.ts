export type Status = 'Registrada' | 'EmTransito' | 'SaiuParaEntrega' | 'Entregue' | 'Cancelada';

export interface EncomendaResumo {
  codigo: string;
  remetente: string;
  destinatario: string;
  origem: string;
  destino: string;
  status: Status;
  prazoEntrega: string;
  valorFrete: number;
  atrasada: boolean;
}

export interface Evento {
  status: Status;
  local: string;
  observacao: string | null;
  registradoEm: string;
}

export interface EncomendaDetalhe extends EncomendaResumo {
  pesoKg: number;
  pesoCobradoKg: number;
  valorMercadoria: number;
  proximosStatus: Status[];
  eventos: Evento[];
}

export interface Pagina<T> {
  itens: T[];
  total: number;
  numero: number;
  tamanho: number;
}

export interface Painel {
  emAberto: number;
  atrasadas: number;
  entregues: number;
  freteEmAberto: number;
}

export interface Frete {
  pesoCobradoKg: number;
  fretePeso: number;
  adValorem: number;
  total: number;
  prazoDiasUteis: number;
}

export interface DadosFrete {
  ufOrigem: string;
  ufDestino: string;
  pesoKg: number;
  alturaCm: number;
  larguraCm: number;
  comprimentoCm: number;
  valorMercadoria: number;
}

export interface NovaEncomenda extends DadosFrete {
  remetente: string;
  destinatario: string;
  cidadeOrigem: string;
  cidadeDestino: string;
}

export interface NovoEvento {
  status: Status;
  local: string;
  observacao?: string;
}

export class ErroApi extends Error {
  constructor(
    public readonly status: number,
    mensagem: string,
  ) {
    super(mensagem);
  }
}

async function requisitar<T>(caminho: string, opcoes?: RequestInit): Promise<T> {
  let resposta: Response;
  try {
    resposta = await fetch(`/api${caminho}`, {
      ...opcoes,
      headers: opcoes?.body ? { 'Content-Type': 'application/json' } : undefined,
    });
  } catch (erro) {
    if (erro instanceof DOMException && erro.name === 'AbortError') throw erro;
    throw new ErroApi(0, 'Não foi possível falar com o servidor. Verifique a conexão e tente de novo.');
  }
  if (!resposta.ok) throw new ErroApi(resposta.status, await mensagemDeErro(resposta));
  return resposta.json() as Promise<T>;
}

async function mensagemDeErro(resposta: Response): Promise<string> {
  if (resposta.status === 400) return 'Confira os dados informados e tente de novo.';
  if (resposta.status === 404) return 'Encomenda não encontrada.';
  // 409 e 422 trazem uma explicação escrita pela API para quem usa o sistema.
  const problema = (await resposta.json().catch(() => null)) as { detail?: string } | null;
  return problema?.detail ?? 'O servidor não conseguiu responder. Tente de novo em instantes.';
}

const enviar = (corpo: unknown): RequestInit => ({ method: 'POST', body: JSON.stringify(corpo) });

export const api = {
  painel: (signal?: AbortSignal) => requisitar<Painel>('/painel', { signal }),
  listar: (filtros: URLSearchParams, signal?: AbortSignal) =>
    requisitar<Pagina<EncomendaResumo>>(`/encomendas?${filtros}`, { signal }),
  obter: (codigo: string, signal?: AbortSignal) =>
    requisitar<EncomendaDetalhe>(`/encomendas/${encodeURIComponent(codigo)}`, { signal }),
  simular: (dados: DadosFrete, signal?: AbortSignal) =>
    requisitar<Frete>('/fretes/simulacao', { ...enviar(dados), signal }),
  registrar: (dados: NovaEncomenda) => requisitar<EncomendaDetalhe>('/encomendas', enviar(dados)),
  registrarEvento: (codigo: string, evento: NovoEvento) =>
    requisitar<EncomendaDetalhe>(`/encomendas/${encodeURIComponent(codigo)}/eventos`, enviar(evento)),
};
