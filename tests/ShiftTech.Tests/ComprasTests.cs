using System.Net;
using Microsoft.EntityFrameworkCore;
using ShiftTech.Web.Models;

namespace ShiftTech.Tests;

public class CompraTests
{
    private static readonly DateTime Agora = new(2026, 12, 15, 10, 0, 0);

    private static (Peca, Compra) Nova()
    {
        var peca = new Peca { Codigo = "P1", Nome = "Pastilha" };
        peca.DarEntrada(10, "Inicial", Agora, 40);
        return (peca, new Compra(peca, 5, " ", "Rafael", Agora));
    }

    [Fact]
    public void So_entra_no_estoque_quando_chega()
    {
        var (peca, compra) = Nova();
        compra.RegistrarCompra(10, "Paulista", 60, "Carla", Agora);
        Assert.Equal(10, peca.Estoque);

        compra.Receber(null, "Carla", Agora);
        Assert.Equal(20, peca.Estoque);
        Assert.Equal(50, peca.Custo);
    }

    [Fact]
    public void Nao_recebe_duas_vezes_nem_sem_comprar()
    {
        var (peca, compra) = Nova();
        Assert.Throws<RegraDeNegocioException>(() => compra.Receber(null, "Carla", Agora));
        compra.RegistrarCompra(5, null, null, "Carla", Agora);
        compra.Receber(null, "Carla", Agora);
        Assert.Throws<RegraDeNegocioException>(() => compra.Receber(null, "Carla", Agora));
        Assert.Throws<RegraDeNegocioException>(compra.Cancelar);
        Assert.Equal(15, peca.Estoque);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    [InlineData(100_001)]
    public void Quantidade_invalida_e_recusada(int quantidade) =>
        Assert.Throws<RegraDeNegocioException>(() => new Compra(new Peca(), quantidade, null, "Rafael", Agora));
}

public class ComprasNaTelaTests(Oficina oficina) : IClassFixture<Oficina>
{
    private Task<Peca> PecaAsync(string codigo) => oficina.ComBancoAsync(db => db.Pecas.AsNoTracking().SingleAsync(p => p.Codigo == codigo));
    private Task<List<Compra>> ComprasAsync(int pecaId) => oficina.ComBancoAsync(db => db.Compras.AsNoTracking().Where(c => c.PecaId == pecaId).ToListAsync());
    private async Task<bool> NaListaAsync(int pecaId) => (await oficina.ComBancoAsync(db => db.ParaComprarAsync())).Any(i => i.PecaId == pecaId);

    [Fact]
    public async Task Peca_no_minimo_vai_de_para_comprar_ate_o_estoque()
    {
        var peca = await PecaAsync("FIL-002");
        Assert.True(peca.EstoqueBaixo);
        Assert.True(await NaListaAsync(peca.Id));

        var atendente = await oficina.EntrarAsync(Perfil.Atendente);
        await atendente.EnviarAsync("/compras", "/compras/comprar",
            ("pecaId", peca.Id.ToString()), ("quantidade", "6"), ("fornecedor", "Paulista"), ("custo", "1"));
        var compra = (await ComprasAsync(peca.Id)).Single();
        Assert.Equal(StatusCompra.Comprada, compra.Status);
        Assert.Null(compra.CustoUnitario); // quem não vê o financeiro não lança custo
        Assert.False(await NaListaAsync(peca.Id));
        Assert.Equal(peca.Estoque, (await PecaAsync("FIL-002")).Estoque);

        for (var i = 0; i < 2; i++)
            await atendente.EnviarAsync("/compras", $"/compras/receber/{compra.Id}");
        var depois = await PecaAsync("FIL-002");
        Assert.Equal((peca.Estoque + 6, peca.Custo), (depois.Estoque, depois.Custo));
    }

    [Fact]
    public async Task Mecanico_pede_mas_nao_compra()
    {
        var peca = await PecaAsync("EMB-300");
        var mecanico = await oficina.EntrarAsync(Perfil.Mecanico);
        var pagina = $"/pecas/detalhes/{peca.Id}";
        for (var i = 0; i < 2; i++)
            await mecanico.EnviarAsync(pagina, "/compras/pedir", ("pecaId", peca.Id.ToString()), ("quantidade", "2"), ("observacao", "OS 12"));
        var pedido = (await ComprasAsync(peca.Id)).Single();
        Assert.Equal((4, StatusCompra.ParaComprar), (pedido.Quantidade, pedido.Status));
        Assert.Contains("OS 12", WebUtility.HtmlDecode(await mecanico.GetStringAsync("/compras")));

        var resposta = await mecanico.EnviarAsync(pagina, "/compras/comprar", ("pecaId", peca.Id.ToString()), ("quantidade", "4"));
        Assert.Contains("/conta/semacesso", resposta.Headers.Location!.ToString());
        await mecanico.EnviarAsync(pagina, $"/compras/cancelar/{pedido.Id}");
        Assert.Equal(StatusCompra.ParaComprar, (await ComprasAsync(peca.Id)).Single().Status);
    }

    [Fact]
    public async Task Custo_ilegivel_nao_registra_a_compra()
    {
        var peca = await PecaAsync("ARR-040");
        var admin = await oficina.EntrarAsync(Perfil.Administrador);
        await admin.EnviarAsync("/compras", "/compras/comprar", ("pecaId", peca.Id.ToString()), ("quantidade", "2"), ("custo", "abc"));
        Assert.Empty(await ComprasAsync(peca.Id));
    }
}
