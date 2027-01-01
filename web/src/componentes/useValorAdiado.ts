import { useEffect, useState } from 'react';

/** Devolve o valor só depois que ele para de mudar, para não consultar a API a cada tecla. */
export function useValorAdiado<T>(valor: T, atrasoMs = 350): T {
  const [adiado, setAdiado] = useState(valor);
  useEffect(() => {
    const temporizador = setTimeout(() => setAdiado(valor), atrasoMs);
    return () => clearTimeout(temporizador);
  }, [valor, atrasoMs]);
  return adiado;
}
