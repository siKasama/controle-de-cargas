import '@fontsource-variable/archivo';
import './estilos.css';
import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { BrowserRouter } from 'react-router-dom';
import { ErroApi } from './api';
import { App } from './App';

const clienteConsultas = new QueryClient({
  defaultOptions: {
    queries: {
      staleTime: 15_000,
      // Repetir só ajuda em falha de rede ou do servidor, não em erro 4xx.
      retry: (tentativas, erro) =>
        tentativas < 2 && !(erro instanceof ErroApi && erro.status >= 400 && erro.status < 500),
    },
  },
});

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <QueryClientProvider client={clienteConsultas}>
      {/* Sem transições, os filtros guardados na URL respondem na hora ao clique. */}
      <BrowserRouter useTransitions={false}>
        <App />
      </BrowserRouter>
    </QueryClientProvider>
  </StrictMode>,
);
