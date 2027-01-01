using Cargas.Dominio;

namespace Cargas.Testes.Dominio;

public class EncomendaTestes
{
    private static readonly DateTimeOffset Agora = new(2026, 3, 6, 15, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Sexta = new(2026, 3, 6);

    private static Encomenda Nova() => Encomenda.Registrar(
        "Loja A", "Cliente B", new("Bauru", "sp"), new("Jaú", "SP"), new(5m, 20, 20, 20), 100m, Agora, Sexta);

    [Fact]
    public void Registro_define_prazo_em_dias_uteis_e_primeiro_evento()
    {
        var encomenda = Nova();

        Assert.Equal(new DateOnly(2026, 3, 10), encomenda.PrazoEntrega); // pula sábado e domingo
        Assert.Equal(StatusEncomenda.Registrada, Assert.Single(encomenda.Eventos).Status);
        Assert.Equal("SP", encomenda.Origem.Uf);
    }

    [Fact]
    public void Fluxo_completo_ate_a_entrega()
    {
        var encomenda = Nova();
        encomenda.RegistrarEvento(StatusEncomenda.EmTransito, "Bauru/SP", null, Agora);
        encomenda.RegistrarEvento(StatusEncomenda.SaiuParaEntrega, "Jaú/SP", null, Agora);
        encomenda.RegistrarEvento(StatusEncomenda.Entregue, "Jaú/SP", null, Agora);

        Assert.Equal(StatusEncomenda.Entregue, encomenda.Status);
        Assert.Equal(4, encomenda.Eventos.Count);
        Assert.Empty(encomenda.ProximosStatus);
    }

    [Theory]
    [InlineData(StatusEncomenda.Entregue)]
    [InlineData(StatusEncomenda.SaiuParaEntrega)]
    [InlineData(StatusEncomenda.Registrada)]
    public void Transicao_fora_da_ordem_e_recusada_e_nao_altera_a_encomenda(StatusEncomenda status)
    {
        var encomenda = Nova();

        Assert.Throws<RegraDeNegocioException>(() => encomenda.RegistrarEvento(status, "Bauru/SP", null, Agora));
        Assert.Equal(StatusEncomenda.Registrada, encomenda.Status);
        Assert.Single(encomenda.Eventos);
    }

    [Fact]
    public void Depois_de_despachada_nao_pode_ser_cancelada()
    {
        var encomenda = Nova();
        encomenda.RegistrarEvento(StatusEncomenda.EmTransito, "Bauru/SP", null, Agora);

        Assert.Throws<RegraDeNegocioException>(
            () => encomenda.RegistrarEvento(StatusEncomenda.Cancelada, "Bauru/SP", "Desistência", Agora));
    }

    [Fact]
    public void Entrega_sem_sucesso_exige_motivo()
    {
        var encomenda = Nova();
        encomenda.RegistrarEvento(StatusEncomenda.EmTransito, "Bauru/SP", null, Agora);
        encomenda.RegistrarEvento(StatusEncomenda.SaiuParaEntrega, "Jaú/SP", null, Agora);

        Assert.Throws<RegraDeNegocioException>(
            () => encomenda.RegistrarEvento(StatusEncomenda.EmTransito, "Jaú/SP", " ", Agora));
        encomenda.RegistrarEvento(StatusEncomenda.EmTransito, "Jaú/SP", "Destinatário ausente", Agora);
        Assert.Equal(StatusEncomenda.EmTransito, encomenda.Status);
    }

    [Fact]
    public void So_atrasa_depois_do_dia_do_prazo_e_enquanto_estiver_em_aberto()
    {
        var encomenda = Nova();
        Assert.False(encomenda.EstaAtrasada(encomenda.PrazoEntrega));
        Assert.True(encomenda.EstaAtrasada(encomenda.PrazoEntrega.AddDays(1)));

        encomenda.RegistrarEvento(StatusEncomenda.Cancelada, "Bauru/SP", "Desistência", Agora);
        Assert.False(encomenda.EstaAtrasada(encomenda.PrazoEntrega.AddDays(1)));
    }
}
