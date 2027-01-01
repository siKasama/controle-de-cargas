using System.ComponentModel.DataAnnotations;
using Cargas.Dominio;

namespace Cargas.Api.Encomendas;

public record SimularFreteRequest(
    [Required, StringLength(2, MinimumLength = 2)] string UfOrigem,
    [Required, StringLength(2, MinimumLength = 2)] string UfDestino,
    [Range(0.01, 30_000)] decimal PesoKg,
    [Range(1, 1_500)] decimal AlturaCm,
    [Range(1, 1_500)] decimal LarguraCm,
    [Range(1, 1_500)] decimal ComprimentoCm,
    [Range(0, 10_000_000)] decimal ValorMercadoria);

public record RegistrarEncomendaRequest(
    [Required, StringLength(120)] string Remetente,
    [Required, StringLength(120)] string Destinatario,
    [Required, StringLength(80)] string CidadeOrigem,
    [Required, StringLength(2, MinimumLength = 2)] string UfOrigem,
    [Required, StringLength(80)] string CidadeDestino,
    [Required, StringLength(2, MinimumLength = 2)] string UfDestino,
    [Range(0.01, 30_000)] decimal PesoKg,
    [Range(1, 1_500)] decimal AlturaCm,
    [Range(1, 1_500)] decimal LarguraCm,
    [Range(1, 1_500)] decimal ComprimentoCm,
    [Range(0, 10_000_000)] decimal ValorMercadoria);

public record RegistrarEventoRequest(
    [Required] StatusEncomenda? Status,
    [Required, StringLength(120)] string Local,
    [StringLength(300)] string? Observacao);

public record EncomendaResumo(
    string Codigo, string Remetente, string Destinatario, string Origem, string Destino,
    StatusEncomenda Status, DateOnly PrazoEntrega, decimal ValorFrete, bool Atrasada);

public record EventoResponse(StatusEncomenda Status, string Local, string? Observacao, DateTimeOffset RegistradoEm);

public record EncomendaDetalhe(
    string Codigo, string Remetente, string Destinatario, string Origem, string Destino,
    decimal PesoKg, decimal PesoCobradoKg, decimal ValorMercadoria, decimal ValorFrete,
    StatusEncomenda Status, DateOnly PrazoEntrega, bool Atrasada,
    IEnumerable<StatusEncomenda> ProximosStatus, IEnumerable<EventoResponse> Eventos)
{
    public static EncomendaDetalhe De(Encomenda e, DateOnly hoje) => new(
        e.Codigo, e.Remetente, e.Destinatario,
        $"{e.Origem.Cidade}/{e.Origem.Uf}", $"{e.Destino.Cidade}/{e.Destino.Uf}",
        e.Volume.PesoKg, e.Volume.PesoCobradoKg, e.ValorMercadoria, e.ValorFrete,
        e.Status, e.PrazoEntrega, e.EstaAtrasada(hoje), e.ProximosStatus,
        e.Eventos.OrderByDescending(x => x.RegistradoEm).ThenByDescending(x => x.Id)
            .Select(x => new EventoResponse(x.Status, x.Local, x.Observacao, x.RegistradoEm)));
}

public record Pagina<T>(IReadOnlyList<T> Itens, int Total, int Numero, int Tamanho);

public record Painel(int EmAberto, int Atrasadas, int Entregues, decimal FreteEmAberto);
