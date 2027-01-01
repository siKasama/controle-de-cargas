using System.Security.Cryptography;

namespace Cargas.Dominio;

/// <summary>
/// Encomenda transportada. O status só muda por <see cref="RegistrarEvento"/>,
/// que valida a transição e guarda o histórico.
/// </summary>
public class Encomenda
{
    private static readonly Dictionary<StatusEncomenda, StatusEncomenda[]> Transicoes = new()
    {
        [StatusEncomenda.Registrada] = [StatusEncomenda.EmTransito, StatusEncomenda.Cancelada],
        // Em trânsito pode se repetir: a carga passa por mais de uma filial.
        [StatusEncomenda.EmTransito] = [StatusEncomenda.EmTransito, StatusEncomenda.SaiuParaEntrega],
        // Voltar para Em trânsito representa uma tentativa de entrega sem sucesso.
        [StatusEncomenda.SaiuParaEntrega] = [StatusEncomenda.Entregue, StatusEncomenda.EmTransito],
        [StatusEncomenda.Entregue] = [],
        [StatusEncomenda.Cancelada] = []
    };

    private readonly List<EventoRastreio> _eventos = [];

    public int Id { get; private set; }
    public string Codigo { get; private set; } = "";
    public string Remetente { get; private set; } = "";
    public string Destinatario { get; private set; } = "";
    public Localidade Origem { get; private set; } = null!;
    public Localidade Destino { get; private set; } = null!;
    public Volume Volume { get; private set; } = null!;
    public decimal ValorMercadoria { get; private set; }
    /// <summary>Valor cobrado no registro. Mudanças futuras na tabela não alteram encomendas antigas.</summary>
    public decimal ValorFrete { get; private set; }
    public DateOnly PrazoEntrega { get; private set; }
    public StatusEncomenda Status { get; private set; }
    public DateTimeOffset CriadaEm { get; private set; }
    /// <summary>Versão da linha no SQL Server, usada para detectar edições simultâneas.</summary>
    public byte[] Versao { get; private set; } = [];

    public IReadOnlyCollection<EventoRastreio> Eventos => _eventos;
    public IReadOnlyCollection<StatusEncomenda> ProximosStatus => Transicoes[Status];

    private Encomenda() { }

    public static Encomenda Registrar(
        string remetente, string destinatario, Localidade origem, Localidade destino,
        Volume volume, decimal valorMercadoria, DateTimeOffset agora, DateOnly hoje)
    {
        var frete = CalculadoraFrete.Calcular(origem.Uf, destino.Uf, volume, valorMercadoria);

        var encomenda = new Encomenda
        {
            Codigo = GerarCodigo(),
            Remetente = remetente.Trim(),
            Destinatario = destinatario.Trim(),
            Origem = Normalizar(origem),
            Destino = Normalizar(destino),
            Volume = volume,
            ValorMercadoria = valorMercadoria,
            ValorFrete = frete.Total,
            PrazoEntrega = DiasUteis.Somar(hoje, frete.PrazoDiasUteis),
            Status = StatusEncomenda.Registrada,
            CriadaEm = agora
        };
        encomenda._eventos.Add(new EventoRastreio(
            StatusEncomenda.Registrada, $"{encomenda.Origem.Cidade}/{encomenda.Origem.Uf}", null, agora));
        return encomenda;
    }

    public void RegistrarEvento(StatusEncomenda novoStatus, string local, string? observacao, DateTimeOffset agora)
    {
        if (!Transicoes[Status].Contains(novoStatus))
            throw new RegraDeNegocioException($"Uma encomenda com status {Status} não pode passar para {novoStatus}.");

        observacao = string.IsNullOrWhiteSpace(observacao) ? null : observacao.Trim();
        var entregaFrustrada = Status == StatusEncomenda.SaiuParaEntrega && novoStatus == StatusEncomenda.EmTransito;
        if (observacao is null && (entregaFrustrada || novoStatus == StatusEncomenda.Cancelada))
            throw new RegraDeNegocioException("Informe o motivo na observação.");

        Status = novoStatus;
        _eventos.Add(new EventoRastreio(novoStatus, local.Trim(), observacao, agora));
    }

    public bool EstaAtrasada(DateOnly hoje) =>
        Status is not (StatusEncomenda.Entregue or StatusEncomenda.Cancelada) && PrazoEntrega < hoje;

    private static Localidade Normalizar(Localidade l) => new(l.Cidade.Trim(), l.Uf.ToUpperInvariant());

    // Sem 0/O e 1/I, que se confundem quando o código é lido em voz alta.
    private static string GerarCodigo() =>
        "CG" + RandomNumberGenerator.GetString("ABCDEFGHJKLMNPQRSTUVWXYZ23456789", 8);
}
