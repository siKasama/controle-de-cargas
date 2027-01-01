namespace Cargas.Dominio;

/// <summary>Peso e medidas do volume transportado.</summary>
public record Volume(decimal PesoKg, decimal AlturaCm, decimal LarguraCm, decimal ComprimentoCm)
{
    /// <summary>Fator de cubagem usual no transporte rodoviário: 1 m³ equivale a 300 kg.</summary>
    public const decimal FatorCubagem = 300m;

    public decimal PesoCubadoKg =>
        decimal.Round(AlturaCm * LarguraCm * ComprimentoCm / 1_000_000m * FatorCubagem, 2, MidpointRounding.AwayFromZero);

    /// <summary>Cargas leves e volumosas pagam pelo espaço que ocupam no caminhão.</summary>
    public decimal PesoCobradoKg => Math.Max(PesoKg, PesoCubadoKg);
}
