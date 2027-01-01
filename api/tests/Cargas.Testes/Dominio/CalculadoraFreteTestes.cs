using Cargas.Dominio;

namespace Cargas.Testes.Dominio;

public class CalculadoraFreteTestes
{
    private static readonly Volume Compacto = new(50m, 20, 30, 40); // cubado: 7,2 kg

    [Theory]
    [InlineData("SP", "SP", 40.00, 2)]
    [InlineData("SP", "RJ", 57.50, 4)]
    [InlineData("SP", "BA", 95.00, 8)]
    public void Tarifa_e_prazo_dependem_da_distancia(string origem, string destino, decimal esperado, int prazo)
    {
        var frete = CalculadoraFrete.Calcular(origem, destino, Compacto, 0);

        Assert.Equal(esperado, frete.Total);
        Assert.Equal(prazo, frete.PrazoDiasUteis);
    }

    [Fact]
    public void Carga_leve_e_volumosa_paga_pelo_peso_cubado()
    {
        var frete = CalculadoraFrete.Calcular("SP", "SP", new Volume(10m, 100, 100, 100), 0);

        Assert.Equal(300m, frete.PesoCobradoKg);
        Assert.Equal(240m, frete.FretePeso);
    }

    [Fact]
    public void Carga_pequena_paga_o_valor_minimo_da_faixa()
    {
        var frete = CalculadoraFrete.Calcular("SP", "SP", new Volume(1m, 10, 10, 10), 0);

        Assert.Equal(25m, frete.FretePeso);
    }

    [Fact]
    public void Ad_valorem_e_somado_ao_frete_peso()
    {
        var frete = CalculadoraFrete.Calcular("SP", "SP", Compacto, 1_000m);

        Assert.Equal(3m, frete.AdValorem);
        Assert.Equal(43m, frete.Total);
    }

    [Fact]
    public void Uf_desconhecida_e_recusada() =>
        Assert.Throws<RegraDeNegocioException>(() => CalculadoraFrete.Calcular("SP", "XX", Compacto, 0));
}
