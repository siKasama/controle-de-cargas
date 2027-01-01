using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using Cargas.Api.Dados;
using Cargas.Dominio;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Cargas.Testes.Api;

public class EncomendasApiTestes(ApiFixture api) : IClassFixture<ApiFixture>
{
    private readonly HttpClient _http = api.CreateClient();

    private static object Pedido(string remetente = "Loja A", decimal peso = 50m, string ufDestino = "SP") => new
    {
        remetente, destinatario = "Cliente B",
        cidadeOrigem = "Bauru", ufOrigem = "SP", cidadeDestino = "Jaú", ufDestino,
        pesoKg = peso, alturaCm = 20, larguraCm = 30, comprimentoCm = 40, valorMercadoria = 1000
    };

    private async Task<string> RegistrarAsync(string remetente = "Loja A")
    {
        var resposta = await _http.PostAsJsonAsync("/api/encomendas", Pedido(remetente));
        Assert.Equal(HttpStatusCode.Created, resposta.StatusCode);
        return (await LerAsync(resposta))["codigo"]!.GetValue<string>();
    }

    private static async Task<JsonNode> LerAsync(HttpResponseMessage r) =>
        (await r.Content.ReadFromJsonAsync<JsonNode>())!;

    [Fact]
    public async Task Registra_e_consulta_pelo_codigo()
    {
        var codigo = await RegistrarAsync();

        var detalhe = (await _http.GetFromJsonAsync<JsonNode>($"/api/encomendas/{codigo}"))!;

        Assert.Equal(43m, detalhe["valorFrete"]!.GetValue<decimal>());
        Assert.Equal("Registrada", detalhe["status"]!.GetValue<string>());
        Assert.Equal(["EmTransito", "Cancelada"], detalhe["proximosStatus"]!.AsArray().Select(s => s!.GetValue<string>()));
        Assert.Single(detalhe["eventos"]!.AsArray());
    }

    [Fact]
    public async Task Evento_valido_muda_o_status_e_invalido_devolve_422()
    {
        var codigo = await RegistrarAsync();
        var url = $"/api/encomendas/{codigo}/eventos";

        var valido = await _http.PostAsJsonAsync(url, new { status = "EmTransito", local = "Bauru/SP" });
        var invalido = await _http.PostAsJsonAsync(url, new { status = "Entregue", local = "Jaú/SP" });

        Assert.Equal(HttpStatusCode.OK, valido.StatusCode);
        Assert.Equal(2, (await LerAsync(valido))["eventos"]!.AsArray().Count);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, invalido.StatusCode);
        Assert.Contains("não pode passar", (await LerAsync(invalido))["detail"]!.GetValue<string>());
    }

    [Fact]
    public async Task Dados_invalidos_devolvem_400_e_uf_inexistente_devolve_422()
    {
        var semPeso = await _http.PostAsJsonAsync("/api/encomendas", Pedido(peso: 0));
        var ufErrada = await _http.PostAsJsonAsync("/api/encomendas", Pedido(ufDestino: "XX"));

        Assert.Equal(HttpStatusCode.BadRequest, semPeso.StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, ufErrada.StatusCode);
    }

    [Fact]
    public async Task Codigo_inexistente_devolve_404() =>
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/encomendas/NAOEXISTE")).StatusCode);

    [Fact]
    public async Task Lista_filtra_por_texto_e_pagina()
    {
        var remetente = $"Busca {Guid.NewGuid():N}";
        for (var i = 0; i < 3; i++) await RegistrarAsync(remetente);

        var pagina = (await _http.GetFromJsonAsync<JsonNode>(
            $"/api/encomendas?busca={Uri.EscapeDataString(remetente)}&tamanho=2&pagina=2"))!;

        Assert.Equal(3, pagina["total"]!.GetValue<int>());
        Assert.Single(pagina["itens"]!.AsArray());
    }

    [Fact]
    public async Task Painel_e_filtro_de_atrasadas_contam_so_as_vencidas_em_aberto()
    {
        var antes = (await _http.GetFromJsonAsync<JsonNode>("/api/painel"))!;
        var remetente = $"Atraso {Guid.NewGuid():N}";
        await using (var escopo = api.Services.CreateAsyncScope())
        {
            var db = escopo.ServiceProvider.GetRequiredService<CargasDbContext>();
            var passado = DateTimeOffset.UtcNow.AddDays(-30);
            var dia = DateOnly.FromDateTime(passado.DateTime);
            Encomenda Antiga() => Encomenda.Registrar(remetente, "B", new("Bauru", "SP"), new("Jaú", "SP"),
                new(5m, 20, 20, 20), 0, passado, dia);
            var cancelada = Antiga();
            cancelada.RegistrarEvento(StatusEncomenda.Cancelada, "Bauru/SP", "Desistência", passado);
            db.AddRange(Antiga(), cancelada);
            await db.SaveChangesAsync();
        }

        var depois = (await _http.GetFromJsonAsync<JsonNode>("/api/painel"))!;
        var lista = (await _http.GetFromJsonAsync<JsonNode>(
            $"/api/encomendas?atrasadas=true&busca={Uri.EscapeDataString(remetente)}"))!;

        Assert.Equal(antes["atrasadas"]!.GetValue<int>() + 1, depois["atrasadas"]!.GetValue<int>());
        Assert.Equal(1, lista["total"]!.GetValue<int>());
        Assert.True(lista["itens"]![0]!["atrasada"]!.GetValue<bool>());
    }

    [Fact]
    public async Task Edicao_simultanea_e_detectada_pelo_banco()
    {
        var codigo = await RegistrarAsync();
        await using var escopo1 = api.Services.CreateAsyncScope();
        await using var escopo2 = api.Services.CreateAsyncScope();
        var db1 = escopo1.ServiceProvider.GetRequiredService<CargasDbContext>();
        var db2 = escopo2.ServiceProvider.GetRequiredService<CargasDbContext>();
        var copia1 = await db1.Encomendas.SingleAsync(e => e.Codigo == codigo);
        var copia2 = await db2.Encomendas.SingleAsync(e => e.Codigo == codigo);

        copia1.RegistrarEvento(StatusEncomenda.EmTransito, "Bauru/SP", null, DateTimeOffset.UtcNow);
        await db1.SaveChangesAsync();
        copia2.RegistrarEvento(StatusEncomenda.Cancelada, "Bauru/SP", "Desistência", DateTimeOffset.UtcNow);

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => db2.SaveChangesAsync());
    }
}
