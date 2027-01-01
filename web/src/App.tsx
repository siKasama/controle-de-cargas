import { Link, Route, Routes } from 'react-router-dom';
import { Detalhe } from './paginas/Detalhe';
import { Lista } from './paginas/Lista';
import { NovaEncomenda } from './paginas/NovaEncomenda';

export function App() {
  return (
    <>
      <header className="topo">
        <Link to="/" className="marca">
          <img src="/icone.svg" alt="" width="28" height="28" />
          Controle de Cargas
        </Link>
        <Link to="/encomendas/nova" className="botao destaque">
          Nova encomenda
        </Link>
      </header>
      <main>
        <Routes>
          <Route path="/" element={<Lista />} />
          <Route path="/encomendas/nova" element={<NovaEncomenda />} />
          <Route path="/encomendas/:codigo" element={<Detalhe />} />
          <Route
            path="*"
            element={
              <p>
                Página não encontrada. <Link to="/">Voltar para a lista</Link>
              </p>
            }
          />
        </Routes>
      </main>
    </>
  );
}
