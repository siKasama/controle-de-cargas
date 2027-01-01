namespace Cargas.Dominio;

public record Frete(
    decimal PesoCobradoKg,
    decimal FretePeso,
    decimal AdValorem,
    decimal Total,
    int PrazoDiasUteis);

/// <summary>
/// Calcula o frete por faixa de distância. Os valores da tabela são fictícios.
/// </summary>
public static class CalculadoraFrete
{
    /// <summary>Percentual sobre o valor da mercadoria, que cobre o risco do transporte.</summary>
    public const decimal TaxaAdValorem = 0.003m;

    private record Tarifa(decimal Minimo, decimal PorKg, int PrazoDiasUteis);

    private static readonly Tarifa MesmaUf = new(25m, 0.80m, 2);
    private static readonly Tarifa MesmaRegiao = new(38m, 1.15m, 4);
    private static readonly Tarifa OutraRegiao = new(62m, 1.90m, 8);

    public static Frete Calcular(string ufOrigem, string ufDestino, Volume volume, decimal valorMercadoria)
    {
        if (volume.PesoKg <= 0 || volume.AlturaCm <= 0 || volume.LarguraCm <= 0 || volume.ComprimentoCm <= 0)
            throw new RegraDeNegocioException("Peso e medidas devem ser maiores que zero.");
        if (valorMercadoria < 0)
            throw new RegraDeNegocioException("O valor da mercadoria não pode ser negativo.");

        var tarifa = EscolherTarifa(ufOrigem, ufDestino);
        var fretePeso = Arredondar(Math.Max(tarifa.Minimo, volume.PesoCobradoKg * tarifa.PorKg));
        var adValorem = Arredondar(valorMercadoria * TaxaAdValorem);

        return new Frete(volume.PesoCobradoKg, fretePeso, adValorem, fretePeso + adValorem, tarifa.PrazoDiasUteis);
    }

    private static Tarifa EscolherTarifa(string ufOrigem, string ufDestino)
    {
        var regiaoOrigem = Regioes.Obter(ufOrigem);
        var regiaoDestino = Regioes.Obter(ufDestino);

        if (string.Equals(ufOrigem, ufDestino, StringComparison.OrdinalIgnoreCase)) return MesmaUf;
        return regiaoOrigem == regiaoDestino ? MesmaRegiao : OutraRegiao;
    }

    private static decimal Arredondar(decimal valor) => decimal.Round(valor, 2, MidpointRounding.AwayFromZero);
}
