namespace ShiftTech.Tests;

public class OrdemServicoTests
{
    private static readonly DateTime Agora = new(2026, 12, 15, 10, 0, 0);
    private static readonly DateOnly Hoje = DateOnly.FromDateTime(Agora);

    private static OrdemServico NovaOrdem(DateOnly? previsao = null)
    {
        var cliente = new Cliente { Id = 7, Nome = "Ana" };
        var veiculo = new Veiculo { Id = 3, ClienteId = 7, Cliente = cliente, Marca = "Fiat", Modelo = "Uno" };
        return new OrdemServico(veiculo, "Barulho ao frear", previsao, null, "Carla", Agora);
    }

    private static Peca NovaPeca(int estoque = 10, decimal preco = 50)
    {
        var peca = new Peca { Codigo = "PAST-01", Nome = "Pastilha de freio", Preco = preco, EstoqueMinimo = 2 };
        if (estoque > 0)
            peca.DarEntrada(estoque, "Compra", Agora);
        return peca;
    }

    [Fact]
    public void Cliente_da_ordem_vem_do_veiculo() => Assert.Equal(7, NovaOrdem().ClienteId);

    [Fact]
    public void Total_soma_pecas_servicos_e_mao_de_obra()
    {
        var ordem = NovaOrdem();
        ordem.AdicionarPeca(NovaPeca(preco: 89.90m), 2, Agora);
        ordem.AdicionarServico("Alinhamento", 60);
        ordem.AtualizarDetalhes("Pastilhas gastas", null, 120, null, null, Agora);

        Assert.Equal(359.80m, ordem.Total);
    }

    [Fact]
    public void Adicionar_peca_baixa_o_estoque_e_registra_a_saida()
    {
        var peca = NovaPeca(estoque: 10);
        NovaOrdem().AdicionarPeca(peca, 3, Agora);

        Assert.Equal(7, peca.Estoque);
        Assert.Equal(-3, peca.Movimentos.Last().Quantidade);
    }

    [Fact]
    public void Nao_usa_mais_pecas_do_que_existem()
    {
        var peca = NovaPeca(estoque: 1);
        var ordem = NovaOrdem();

        Assert.Throws<RegraDeNegocioException>(() => ordem.AdicionarPeca(peca, 2, Agora));
        Assert.Equal(1, peca.Estoque);
        Assert.Empty(ordem.Itens);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Quantidade_precisa_ser_positiva(int quantidade)
    {
        var peca = NovaPeca();
        Assert.Throws<RegraDeNegocioException>(() => NovaOrdem().AdicionarPeca(peca, quantidade, Agora));
        Assert.Equal(10, peca.Estoque);
    }

    [Fact]
    public void Mesma_peca_vira_uma_linha_so()
    {
        var peca = NovaPeca();
        var ordem = NovaOrdem();
        ordem.AdicionarPeca(peca, 1, Agora);
        ordem.AdicionarPeca(peca, 2, Agora);

        Assert.Equal(3, Assert.Single(ordem.Itens).Quantidade);
    }

    [Fact]
    public void Reajuste_do_catalogo_nao_muda_orcamento_feito()
    {
        var peca = NovaPeca(preco: 50);
        var ordem = NovaOrdem();
        ordem.AdicionarPeca(peca, 1, Agora);
        peca.Preco = 80;

        Assert.Equal(50, ordem.Total);
    }

    [Fact]
    public void Remover_ou_cancelar_devolve_as_pecas()
    {
        var peca = NovaPeca(estoque: 10);
        var ordem = NovaOrdem();
        ordem.AdicionarPeca(peca, 4, Agora);
        ordem.RemoverItem(ordem.Itens.Single().Id, true, "Carla", Agora);
        Assert.Equal(10, peca.Estoque);

        ordem.AdicionarPeca(peca, 2, Agora);
        ordem.AlterarStatus(StatusOrdem.Cancelada, "Carla", Agora);
        Assert.Equal(10, peca.Estoque);
    }

    [Fact]
    public void Nao_pula_etapas()
    {
        var ordem = NovaOrdem();
        Assert.Throws<RegraDeNegocioException>(() => ordem.AlterarStatus(StatusOrdem.Entregue, "Carla", Agora));
        Assert.Equal(StatusOrdem.Aberta, ordem.Status);
        Assert.Single(ordem.Historico);
    }

    [Fact]
    public void So_conclui_com_diagnostico()
    {
        var ordem = NovaOrdem();
        ordem.AlterarStatus(StatusOrdem.EmAndamento, "Rafael", Agora);
        Assert.Throws<RegraDeNegocioException>(() => ordem.AlterarStatus(StatusOrdem.Concluida, "Rafael", Agora));
    }

    [Fact]
    public void Ciclo_completo_grava_datas_e_historico()
    {
        var ordem = NovaOrdem();
        ordem.AtualizarDetalhes("Pastilhas gastas", null, 100, null, null, Agora);
        ordem.AlterarStatus(StatusOrdem.EmAndamento, "Rafael", Agora);
        ordem.AlterarStatus(StatusOrdem.Concluida, "Rafael", Agora.AddHours(2));
        ordem.AlterarStatus(StatusOrdem.Entregue, "Carla", Agora.AddHours(3));

        Assert.Equal(Agora.AddHours(2), ordem.ConcluidaEm);
        Assert.Equal(Agora.AddHours(3), ordem.EntregueEm);
        Assert.Equal(4, ordem.Historico.Count);
        Assert.Throws<RegraDeNegocioException>(() => ordem.AdicionarServico("Extra", 10));
    }

    [Fact]
    public void Reabrir_limpa_a_data_de_conclusao()
    {
        var ordem = NovaOrdem();
        ordem.AtualizarDetalhes("Ok", null, 0, null, null, Agora);
        ordem.AlterarStatus(StatusOrdem.EmAndamento, "Rafael", Agora);
        ordem.AlterarStatus(StatusOrdem.Concluida, "Rafael", Agora);
        ordem.AlterarStatus(StatusOrdem.EmAndamento, "Rafael", Agora);

        Assert.Null(ordem.ConcluidaEm);
        Assert.True(ordem.PodeEditar);
    }

    [Fact]
    public void Atraso_comeca_no_dia_seguinte_a_previsao()
    {
        var ordem = NovaOrdem(Hoje);
        Assert.False(ordem.EstaAtrasada(Agora));
        Assert.True(ordem.EstaAtrasada(Agora.AddDays(1)));
    }

    [Fact]
    public void Previsao_nao_pode_estar_no_passado() =>
        Assert.Throws<RegraDeNegocioException>(() => NovaOrdem(Hoje.AddDays(-1)));

    [Fact]
    public void Quem_nao_ve_valores_remove_so_peca_e_servico_sem_preco()
    {
        var peca = NovaPeca(estoque: 5);
        var comPeca = NovaOrdem();
        comPeca.AdicionarPeca(peca, 2, Agora);
        comPeca.RemoverItem(comPeca.Itens.Single().Id, false, "Rafael", Agora);
        Assert.Equal(5, peca.Estoque);
        Assert.Equal("Removeu 2 x Pastilha de freio", comPeca.Historico.Last().Descricao);

        var semPreco = NovaOrdem();
        semPreco.AdicionarServico("Polimento", null);
        semPreco.RemoverItem(semPreco.Itens.Single().Id, false, "Rafael", Agora);
        Assert.Null(semPreco.Historico.Last().Valor);

        var comPreco = NovaOrdem();
        comPreco.AdicionarServico("Alinhamento", 60);
        Assert.Throws<RegraDeNegocioException>(() => comPreco.RemoverItem(comPreco.Itens.Single().Id, false, "Rafael", Agora));
        Assert.Single(comPreco.Itens);
    }
}
