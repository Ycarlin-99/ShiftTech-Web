namespace ShiftTech.Tests;

public class FinanceiroTests
{
    private static readonly DateTime Agora = new(2026, 12, 15, 10, 0, 0);
    private static readonly DateOnly Hoje = DateOnly.FromDateTime(Agora);

    private static OrdemServico NovaOrdem() =>
        new(new Veiculo { Id = 1, ClienteId = 1, Cliente = new Cliente { Id = 1 } }, "Barulho", null, null, "Carla", Agora);

    private static Peca NovaPeca(decimal? custo)
    {
        var peca = new Peca { Codigo = "P1", Nome = "Pastilha", Preco = 100 };
        peca.DarEntrada(10, "Compra", Agora, custo);
        return peca;
    }

    [Fact]
    public void Entrada_com_custo_recalcula_a_media()
    {
        var peca = NovaPeca(40);
        peca.DarEntrada(10, "Compra", Agora, 60);
        Assert.Equal(50, peca.Custo);
    }

    [Fact]
    public void Entrada_sem_custo_mantem_o_atual()
    {
        var peca = NovaPeca(40);
        peca.DarEntrada(10, "Compra", Agora);
        Assert.Equal(40, peca.Custo);
    }

    [Fact]
    public void Custo_fica_gravado_na_ordem()
    {
        var peca = NovaPeca(40);
        var ordem = NovaOrdem();
        ordem.AdicionarPeca(peca, 2, Agora);
        peca.Custo = 90;
        Assert.Equal(80, ordem.CustoPecas);
        Assert.False(ordem.TemPecaSemCusto);
    }

    [Fact]
    public void Peca_sem_custo_e_sinalizada()
    {
        var ordem = NovaOrdem();
        ordem.AdicionarPeca(NovaPeca(null), 1, Agora);
        Assert.True(ordem.TemPecaSemCusto);
    }

    [Fact]
    public void Resultado_soma_gastos_e_calcula_o_lucro()
    {
        var r = new Resultado(1000, 300, 200) + new Resultado(500, 100, 0);
        Assert.Equal(600, r.Gastos);
        Assert.Equal(900, r.Lucro);
        Assert.Equal(0.6m, r.Margem);
        Assert.Null(new Resultado(0, 0, 50).Margem);
    }

    [Fact]
    public void Servico_sem_valor_trava_a_entrega_ate_ser_definido()
    {
        var ordem = NovaOrdem();
        ordem.AdicionarServico("Alinhamento", null);
        ordem.AtualizarDetalhes("Geometria", null, 0, null, null, Agora);
        ordem.AlterarStatus(StatusOrdem.EmAndamento, "Rafael", Agora);
        ordem.AlterarStatus(StatusOrdem.Concluida, "Rafael", Agora);
        Assert.Throws<RegraDeNegocioException>(() => ordem.AlterarStatus(StatusOrdem.Entregue, "Carla", Agora));

        ordem.DefinirValorDoServico(ordem.Itens.Single().Id, 120);
        ordem.AlterarStatus(StatusOrdem.Entregue, "Carla", Agora);
        Assert.Equal(120, ordem.Total);
    }

    [Theory]
    [InlineData("", 10, 0)]
    [InlineData("Luz", 0, 0)]
    [InlineData("Luz", 10, 1)]
    public void Despesa_invalida_e_recusada(string descricao, int valor, int dias) =>
        Assert.Throws<RegraDeNegocioException>(() => new Despesa(descricao, CategoriaDespesa.Contas, valor, Hoje.AddDays(dias), "Helena", Hoje));

    [Theory]
    [InlineData(Permissao.Nenhuma, Permissao.Nenhuma)]
    [InlineData(Permissao.VerFinanceiro, Permissao.VerFinanceiro | Permissao.VerValores)]
    [InlineData(Permissao.AlterarPrecos, Permissao.AlterarPrecos | Permissao.VerValores)]
    [InlineData((Permissao)8, Permissao.Nenhuma)]
    public void Permissoes_incluem_ver_valores(Permissao marcada, Permissao esperada) => Assert.Equal(esperada, marcada.Completar());
}
