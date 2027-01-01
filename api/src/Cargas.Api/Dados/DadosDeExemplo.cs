using Cargas.Api.Infra;
using Cargas.Dominio;
using Microsoft.EntityFrameworkCore;

namespace Cargas.Api.Dados;

/// <summary>Cria encomendas fictícias quando o banco está vazio, para a demonstração não começar em branco.</summary>
public static class DadosDeExemplo
{
    private record Modelo(string Remetente, string Destinatario, Localidade Origem, Localidade Destino,
        Volume Volume, decimal Valor, int DiasAtras, StatusEncomenda[] Passos);

    public static async Task CriarAsync(CargasDbContext db, Relogio relogio)
    {
        if (await db.Encomendas.AnyAsync()) return;

        const StatusEncomenda transito = StatusEncomenda.EmTransito;
        const StatusEncomenda saiu = StatusEncomenda.SaiuParaEntrega;
        const StatusEncomenda entregue = StatusEncomenda.Entregue;

        Modelo[] modelos =
        [
            new("Livraria Ipê", "Ana Prado", new("Bauru", "SP"), new("Campinas", "SP"), new(4.5m, 20, 30, 40), 320m, 0, []),
            new("Oficina Trilho", "Auto Peças Serra", new("Bauru", "SP"), new("Curitiba", "PR"), new(38m, 40, 50, 60), 2150m, 1, [transito]),
            new("Malharia Azul", "Loja Maré", new("Blumenau", "SC"), new("Salvador", "BA"), new(12m, 60, 60, 80), 4800m, 20, [transito, transito]),
            new("Café do Vale", "Mercado Central", new("Varginha", "MG"), new("Belo Horizonte", "MG"), new(60m, 50, 40, 60), 1890m, 1, [transito, saiu]),
            new("Móveis Jatobá", "Pedro Lima", new("Ubá", "MG"), new("Vitória", "ES"), new(25m, 90, 70, 110), 1450m, 6, [transito, saiu, entregue]),
            new("Estúdio Papel", "Escola Girassol", new("Jaú", "SP"), new("Bauru", "SP"), new(9m, 30, 30, 45), 540m, 9, [transito]),
            new("Ferragens União", "Construtora Norte Sul", new("Goiânia", "GO"), new("Palmas", "TO"), new(120m, 50, 60, 100), 7300m, 3, [transito]),
            new("Ateliê Cerâmica", "Casa Lume", new("Cunha", "SP"), new("Rio de Janeiro", "RJ"), new(7m, 35, 35, 35), 980m, 2, [StatusEncomenda.Cancelada])
        ];

        foreach (var m in modelos)
        {
            var inicio = relogio.Agora.AddDays(-m.DiasAtras);
            var encomenda = Encomenda.Registrar(m.Remetente, m.Destinatario, m.Origem, m.Destino, m.Volume, m.Valor,
                inicio, relogio.Hoje.AddDays(-m.DiasAtras));

            for (var i = 0; i < m.Passos.Length; i++)
            {
                var status = m.Passos[i];
                var local = i == 0 ? m.Origem : m.Destino;
                var motivo = status == StatusEncomenda.Cancelada ? "Pedido cancelado pelo remetente" : null;
                encomenda.RegistrarEvento(status, $"{local.Cidade}/{local.Uf}", motivo, inicio.AddHours(5 * (i + 1)));
            }
            db.Encomendas.Add(encomenda);
        }
        await db.SaveChangesAsync();
    }
}
