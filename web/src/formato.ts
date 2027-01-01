import type { Status } from './api';

const moeda = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' });
const numero = new Intl.NumberFormat('pt-BR', { maximumFractionDigits: 2 });
const dataHora = new Intl.DateTimeFormat('pt-BR', {
  dateStyle: 'short',
  timeStyle: 'short',
  timeZone: 'America/Sao_Paulo',
});

export const formatarMoeda = (valor: number) => moeda.format(valor);
export const formatarPeso = (kg: number) => `${numero.format(kg)} kg`;
export const formatarDataHora = (iso: string) => dataHora.format(new Date(iso));

/** Datas sem hora não passam por Date, que mudaria o dia conforme o fuso do navegador. */
export const formatarData = (iso: string) => iso.split('-').reverse().join('/');

export const rotuloStatus: Record<Status, string> = {
  Registrada: 'Registrada',
  EmTransito: 'Em trânsito',
  SaiuParaEntrega: 'Saiu para entrega',
  Entregue: 'Entregue',
  Cancelada: 'Cancelada',
};
