namespace Cargas.Dominio;

public enum Regiao { Norte, Nordeste, CentroOeste, Sudeste, Sul }

public static class Regioes
{
    private static readonly Dictionary<string, Regiao> PorUf = new(StringComparer.OrdinalIgnoreCase)
    {
        ["AC"] = Regiao.Norte, ["AM"] = Regiao.Norte, ["AP"] = Regiao.Norte, ["PA"] = Regiao.Norte,
        ["RO"] = Regiao.Norte, ["RR"] = Regiao.Norte, ["TO"] = Regiao.Norte,
        ["AL"] = Regiao.Nordeste, ["BA"] = Regiao.Nordeste, ["CE"] = Regiao.Nordeste,
        ["MA"] = Regiao.Nordeste, ["PB"] = Regiao.Nordeste, ["PE"] = Regiao.Nordeste,
        ["PI"] = Regiao.Nordeste, ["RN"] = Regiao.Nordeste, ["SE"] = Regiao.Nordeste,
        ["DF"] = Regiao.CentroOeste, ["GO"] = Regiao.CentroOeste,
        ["MS"] = Regiao.CentroOeste, ["MT"] = Regiao.CentroOeste,
        ["ES"] = Regiao.Sudeste, ["MG"] = Regiao.Sudeste, ["RJ"] = Regiao.Sudeste, ["SP"] = Regiao.Sudeste,
        ["PR"] = Regiao.Sul, ["RS"] = Regiao.Sul, ["SC"] = Regiao.Sul
    };

    public static Regiao Obter(string uf) =>
        PorUf.TryGetValue(uf, out var regiao)
            ? regiao
            : throw new RegraDeNegocioException($"UF inválida: {uf}.");
}
