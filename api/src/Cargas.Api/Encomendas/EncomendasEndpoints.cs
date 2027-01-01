using System.ComponentModel.DataAnnotations;
using Cargas.Api.Dados;
using Cargas.Api.Infra;
using Cargas.Dominio;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Cargas.Api.Encomendas;

public static class EncomendasEndpoints
{
    public static void MapEncomendas(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");

        api.MapPost("/fretes/simulacao", Simular).WithSummary("Simula o frete sem gravar nada")
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        api.MapGet("/painel", ObterPainel).WithSummary("Totais mostrados no topo da lista");
        api.MapGet("/encomendas", Listar).WithSummary("Lista encomendas com filtros e paginação");
        api.MapGet("/encomendas/{codigo}", Obter).WithSummary("Detalhes e histórico de uma encomenda");
        api.MapPost("/encomendas", Registrar).WithSummary("Registra uma encomenda e calcula frete e prazo")
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
        api.MapPost("/encomendas/{codigo}/eventos", RegistrarEvento).WithSummary("Registra um evento e muda o status")
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }

    private static Ok<Frete> Simular(SimularFreteRequest r) =>
        TypedResults.Ok(CalculadoraFrete.Calcular(r.UfOrigem, r.UfDestino,
            new Volume(r.PesoKg, r.AlturaCm, r.LarguraCm, r.ComprimentoCm), r.ValorMercadoria));

    private static async Task<Ok<Painel>> ObterPainel(CargasDbContext db, Relogio relogio, CancellationToken ct)
    {
        var hoje = relogio.Hoje;
        // Uma única consulta agrupada: o banco soma e a API só distribui os totais.
        var grupos = await db.Encomendas
            .GroupBy(e => e.Status)
            .Select(g => new
            {
                Status = g.Key,
                Quantidade = g.Count(),
                Frete = g.Sum(e => e.ValorFrete),
                Vencidas = g.Count(e => e.PrazoEntrega < hoje)
            })
            .ToListAsync(ct);

        var abertas = grupos.Where(g => g.Status is not (StatusEncomenda.Entregue or StatusEncomenda.Cancelada)).ToList();
        return TypedResults.Ok(new Painel(
            abertas.Sum(g => g.Quantidade),
            abertas.Sum(g => g.Vencidas),
            grupos.Where(g => g.Status == StatusEncomenda.Entregue).Sum(g => g.Quantidade),
            abertas.Sum(g => g.Frete)));
    }

    private static async Task<Ok<Pagina<EncomendaResumo>>> Listar(
        CargasDbContext db, Relogio relogio, CancellationToken ct,
        StatusEncomenda? status = null, bool atrasadas = false, [StringLength(120)] string? busca = null,
        [Range(1, 100_000)] int pagina = 1, [Range(1, 100)] int tamanho = 10)
    {
        var hoje = relogio.Hoje;
        var consulta = db.Encomendas.AsNoTracking();

        if (status is not null)
            consulta = consulta.Where(e => e.Status == status);
        if (atrasadas)
            consulta = consulta.Where(e => e.PrazoEntrega < hoje
                && e.Status != StatusEncomenda.Entregue && e.Status != StatusEncomenda.Cancelada);
        if (!string.IsNullOrWhiteSpace(busca))
        {
            var termo = busca.Trim();
            consulta = consulta.Where(e => e.Codigo.StartsWith(termo)
                || e.Remetente.Contains(termo) || e.Destinatario.Contains(termo));
        }

        var total = await consulta.CountAsync(ct);
        var itens = await consulta
            .OrderByDescending(e => e.CriadaEm).ThenByDescending(e => e.Id)
            .Skip((pagina - 1) * tamanho).Take(tamanho)
            .Select(e => new EncomendaResumo(
                e.Codigo, e.Remetente, e.Destinatario,
                e.Origem.Cidade + "/" + e.Origem.Uf, e.Destino.Cidade + "/" + e.Destino.Uf,
                e.Status, e.PrazoEntrega, e.ValorFrete,
                e.PrazoEntrega < hoje && e.Status != StatusEncomenda.Entregue && e.Status != StatusEncomenda.Cancelada))
            .ToListAsync(ct);

        return TypedResults.Ok(new Pagina<EncomendaResumo>(itens, total, pagina, tamanho));
    }

    private static async Task<Results<Ok<EncomendaDetalhe>, NotFound>> Obter(
        string codigo, CargasDbContext db, Relogio relogio, CancellationToken ct)
    {
        var encomenda = await db.Encomendas.AsNoTracking()
            .Include(e => e.Eventos).SingleOrDefaultAsync(e => e.Codigo == codigo, ct);
        return encomenda is null
            ? TypedResults.NotFound()
            : TypedResults.Ok(EncomendaDetalhe.De(encomenda, relogio.Hoje));
    }

    private static async Task<Created<EncomendaDetalhe>> Registrar(
        RegistrarEncomendaRequest r, CargasDbContext db, Relogio relogio, CancellationToken ct)
    {
        var encomenda = Encomenda.Registrar(
            r.Remetente, r.Destinatario,
            new Localidade(r.CidadeOrigem, r.UfOrigem), new Localidade(r.CidadeDestino, r.UfDestino),
            new Volume(r.PesoKg, r.AlturaCm, r.LarguraCm, r.ComprimentoCm), r.ValorMercadoria,
            relogio.Agora, relogio.Hoje);

        db.Encomendas.Add(encomenda);
        await db.SaveChangesAsync(ct);
        return TypedResults.Created($"/api/encomendas/{encomenda.Codigo}", EncomendaDetalhe.De(encomenda, relogio.Hoje));
    }

    private static async Task<Results<Ok<EncomendaDetalhe>, NotFound>> RegistrarEvento(
        string codigo, RegistrarEventoRequest r, CargasDbContext db, Relogio relogio, CancellationToken ct)
    {
        var encomenda = await db.Encomendas
            .Include(e => e.Eventos).SingleOrDefaultAsync(e => e.Codigo == codigo, ct);
        if (encomenda is null) return TypedResults.NotFound();

        encomenda.RegistrarEvento(r.Status!.Value, r.Local, r.Observacao, relogio.Agora);
        await db.SaveChangesAsync(ct);
        return TypedResults.Ok(EncomendaDetalhe.De(encomenda, relogio.Hoje));
    }
}
