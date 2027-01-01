namespace Cargas.Dominio;

/// <summary>Uma regra do negócio impediu a operação. A mensagem pode ser mostrada a quem usa o sistema.</summary>
public class RegraDeNegocioException(string mensagem) : Exception(mensagem);
