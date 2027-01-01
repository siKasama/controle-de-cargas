namespace Cargas.Dominio;

public class EventoRastreio
{
    public int Id { get; private set; }
    public StatusEncomenda Status { get; private set; }
    public string Local { get; private set; } = "";
    public string? Observacao { get; private set; }
    public DateTimeOffset RegistradoEm { get; private set; }

    private EventoRastreio() { }

    internal EventoRastreio(StatusEncomenda status, string local, string? observacao, DateTimeOffset registradoEm)
    {
        Status = status;
        Local = local;
        Observacao = observacao;
        RegistradoEm = registradoEm;
    }
}
