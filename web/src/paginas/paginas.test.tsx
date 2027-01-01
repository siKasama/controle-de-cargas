import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import { beforeEach, expect, test, vi } from 'vitest';
import type { EncomendaDetalhe } from '../api';
import { App } from '../App';

const encomenda: EncomendaDetalhe = {
  codigo: 'CGTESTE123', remetente: 'Loja A', destinatario: 'Cliente B', origem: 'Bauru/SP', destino: 'Jaú/SP',
  status: 'SaiuParaEntrega', prazoEntrega: '2026-03-10', valorFrete: 43, atrasada: false,
  pesoKg: 5, pesoCobradoKg: 5, valorMercadoria: 100, proximosStatus: ['Entregue', 'EmTransito'],
  eventos: [{ status: 'SaiuParaEntrega', local: 'Jaú/SP', observacao: null, registradoEm: '2026-03-09T12:00:00Z' }],
};

const servidor = vi.fn<(metodo: string, url: string, corpo: unknown) => Response>();

beforeEach(() => {
  servidor.mockReset();
  vi.stubGlobal('fetch', async (url: string, opcoes?: RequestInit) =>
    servidor(opcoes?.method ?? 'GET', url, opcoes?.body ? JSON.parse(String(opcoes.body)) : undefined),
  );
});

function abrir(rota: string) {
  render(
    <QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}>
      <MemoryRouter initialEntries={[rota]}>
        <App />
      </MemoryRouter>
    </QueryClientProvider>,
  );
  return userEvent.setup();
}

test('a busca é enviada à API e o resultado aparece na lista', async () => {
  servidor.mockImplementation((_, url) =>
    url.includes('/painel')
      ? Response.json({ emAberto: 1, atrasadas: 0, entregues: 0, freteEmAberto: 43 })
      : Response.json(
          url.includes('busca=Loja')
            ? { itens: [encomenda], total: 1, numero: 1, tamanho: 10 }
            : { itens: [], total: 0, numero: 1, tamanho: 10 },
        ),
  );
  const usuario = abrir('/');
  expect(await screen.findByText('Nenhuma encomenda registrada ainda.')).toBeVisible();

  await usuario.type(screen.getByLabelText('Buscar'), 'Loja');

  expect(await screen.findByRole('link', { name: 'CGTESTE123' })).toBeVisible();
  expect(screen.getByText('10/03/2026')).toBeVisible();
});

test('o formulário de evento oferece só os status permitidos e mostra a recusa da API', async () => {
  servidor.mockImplementation((metodo) =>
    metodo === 'POST'
      ? Response.json({ detail: 'Informe o motivo na observação.' }, { status: 422 })
      : Response.json(encomenda),
  );
  const usuario = abrir('/encomendas/CGTESTE123');

  const status = await screen.findByLabelText('Novo status');
  expect([...status.querySelectorAll('option')].map((o) => o.textContent)).toEqual(['Entregue', 'Em trânsito']);

  await usuario.selectOptions(status, 'Em trânsito');
  await usuario.type(screen.getByLabelText('Local'), 'Jaú/SP');
  await usuario.click(screen.getByRole('button', { name: 'Salvar evento' }));

  expect(await screen.findByRole('alert')).toHaveTextContent('Informe o motivo na observação.');
});

test('o frete é simulado quando os dados ficam completos', async () => {
  servidor.mockImplementation(() =>
    Response.json({ pesoCobradoKg: 300, fretePeso: 240, adValorem: 3, total: 243, prazoDiasUteis: 2 }),
  );
  const usuario = abrir('/encomendas/nova');

  await usuario.selectOptions(screen.getByLabelText('UF de origem'), 'SP');
  await usuario.selectOptions(screen.getByLabelText('UF de destino'), 'SP');
  await usuario.type(screen.getByLabelText('Peso (kg)'), '10');
  await usuario.type(screen.getByLabelText('Altura (cm)'), '100');
  await usuario.type(screen.getByLabelText('Largura (cm)'), '100');
  await usuario.type(screen.getByLabelText('Comprimento (cm)'), '100');
  expect(servidor).not.toHaveBeenCalled();
  await usuario.type(screen.getByLabelText('Valor da mercadoria (R$)'), '1000');

  await waitFor(() => expect(screen.getByText(/243,00/)).toBeVisible());
  expect(screen.getByText(/usa o peso cubado/)).toBeVisible();
  expect(servidor).toHaveBeenLastCalledWith(
    'POST', '/api/fretes/simulacao', expect.objectContaining({ ufOrigem: 'SP', pesoKg: 10, valorMercadoria: 1000 }),
  );
});
