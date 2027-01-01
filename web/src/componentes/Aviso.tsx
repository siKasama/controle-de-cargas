interface Props {
  erro: Error;
  aoTentarDeNovo?: () => void;
}

export function Aviso({ erro, aoTentarDeNovo }: Props) {
  return (
    <div role="alert" className="aviso">
      <span>{erro.message}</span>
      {aoTentarDeNovo && (
        <button type="button" className="botao" onClick={aoTentarDeNovo}>
          Tentar de novo
        </button>
      )}
    </div>
  );
}
