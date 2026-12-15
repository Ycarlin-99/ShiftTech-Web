using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using ShiftTech.Web.Dados;

namespace ShiftTech.Tests;

/// <summary>Cada conta só recebe os valores que pode ver, mesmo enviando requisições à mão.</summary>
public class PermissoesTests(Oficina oficina) : IClassFixture<Oficina>
{
    private static async Task<string> LerAsync(HttpClient cliente, string pagina) => WebUtility.HtmlDecode(await cliente.GetStringAsync(pagina));

    private Task<int> OrdemAsync(StatusOrdem status) =>
        oficina.ComBancoAsync(db => db.Ordens.Where(o => o.Status == status && o.Itens.Any(i => i.Tipo == TipoItem.Peca)).Select(o => o.Id).FirstAsync());

    [Fact]
    public async Task Mecanico_nao_recebe_nenhum_valor_em_reais()
    {
        var mecanico = await oficina.EntrarAsync(Perfil.Mecanico);
        var aberta = await OrdemAsync(StatusOrdem.EmAndamento);
        var entregue = await OrdemAsync(StatusOrdem.Entregue);
        foreach (var pagina in new[] { "/", "/ordens", $"/ordens/detalhes/{aberta}", $"/ordens/detalhes/{entregue}", "/veiculos/detalhes/1", "/pecas", "/pecas/detalhes/1", "/compras", "/compras/compradas" })
            Assert.DoesNotContain("R$", await LerAsync(mecanico, pagina));
    }

    [Fact]
    public async Task Atendente_ve_preco_mas_nao_custo_nem_lucro()
    {
        var atendente = await oficina.EntrarAsync(Perfil.Atendente);
        Assert.Contains("R$", await LerAsync(atendente, "/pecas/detalhes/1"));
        var entregue = await OrdemAsync(StatusOrdem.Entregue);
        foreach (var pagina in new[] { "/", "/pecas", "/pecas/detalhes/1", "/compras", "/compras/compradas", $"/ordens/detalhes/{entregue}" })
        {
            var html = await LerAsync(atendente, pagina);
            Assert.DoesNotContain("lucro", html, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("custo", html, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Theory]
    [InlineData(Perfil.Mecanico, "/financeiro")]
    [InlineData(Perfil.Mecanico, "/ordens/imprimir/1")]
    [InlineData(Perfil.Atendente, "/financeiro")]
    [InlineData(Perfil.Atendente, "/pecas/nova")]
    public async Task Pagina_sem_permissao_e_negada(Perfil perfil, string pagina)
    {
        var resposta = await (await oficina.EntrarAsync(perfil)).GetAsync(pagina);
        Assert.Contains("/conta/semacesso", resposta.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Atendente_nao_muda_preco_nem_custo_enviando_a_mao()
    {
        var atendente = await oficina.EntrarAsync(Perfil.Atendente);
        Task<Peca> LerPeca() => oficina.ComBancoAsync(db => db.Pecas.AsNoTracking().SingleAsync(p => p.Id == 2));
        var antes = await LerPeca();

        await atendente.EnviarAsync("/pecas/detalhes/2", "/pecas/detalhes/2",
            ("Form.Codigo", antes.Codigo), ("Form.Nome", antes.Nome), ("Form.Preco", "1"), ("Form.EstoqueMinimo", "1"));
        await atendente.EnviarAsync("/pecas/detalhes/2", "/pecas/entrada/2", ("quantidade", "1"), ("custo", "0,01"));

        var depois = await LerPeca();
        Assert.Equal((antes.Preco, antes.Custo), (depois.Preco, depois.Custo));
        Assert.Equal(antes.Estoque + 1, depois.Estoque);
    }

    [Fact]
    public async Task Mecanico_salva_o_diagnostico_sem_mudar_a_mao_de_obra()
    {
        var mecanico = await oficina.EntrarAsync(Perfil.Mecanico);
        var id = await OrdemAsync(StatusOrdem.EmAndamento);
        Task<OrdemServico> LerOrdem() => oficina.ComBancoAsync(db => db.Ordens.AsNoTracking().Include(o => o.Itens).SingleAsync(o => o.Id == id));
        var antes = await LerOrdem();

        await mecanico.EnviarAsync($"/ordens/detalhes/{id}", $"/ordens/detalhes/{id}", ("Form.Diagnostico", "Conferido"), ("Form.MaoDeObra", "1"));
        await mecanico.EnviarAsync($"/ordens/detalhes/{id}", $"/ordens/adicionarservico/{id}", ("descricao", "Polimento"), ("valor", "9999"));
        var depois = await LerOrdem();
        Assert.Equal("Conferido", depois.Diagnostico);
        Assert.Equal(antes.Total, depois.Total);
        var servico = depois.Itens.Single(i => i.Descricao == "Polimento");
        Assert.True(servico.ValorPendente);

        // O mecânico não define o valor; o atendente sim.
        (string, string)[] dados = [("itemId", servico.Id.ToString()), ("valor", "70")];
        await mecanico.EnviarAsync($"/ordens/detalhes/{id}", $"/ordens/definirvalor/{id}", dados);
        Assert.Equal(antes.Total, (await LerOrdem()).Total);
        await (await oficina.EntrarAsync(Perfil.Atendente)).EnviarAsync($"/ordens/detalhes/{id}", $"/ordens/definirvalor/{id}", dados);
        Assert.Equal(antes.Total + 70, (await LerOrdem()).Total);
    }

    [Fact]
    public async Task Administrador_libera_o_financeiro_para_uma_pessoa()
    {
        var admin = await oficina.EntrarAsync(Perfil.Administrador);
        const string Email = "gerente@oficina.exemplo";
        (string, string)[] Conta(int id, params (string, string)[] extra) =>
            [("Id", id.ToString()), ("Nome", "Gerente"), ("Email", Email), ("Perfil", "Atendente"), ("Ativo", "true"), .. extra];

        await admin.EnviarAsync("/usuarios/novo", "/usuarios/salvar", Conta(0, ("Senha", Demonstracao.Senha), ("Permissoes", "VerFinanceiro")));
        var usuario = await oficina.ComBancoAsync(db => db.Usuarios.AsNoTracking().SingleAsync(u => u.Email == Email));
        Assert.Equal(Permissao.VerFinanceiro | Permissao.VerValores, usuario.Permissoes);

        var gerente = oficina.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        await gerente.EnviarAsync("/conta/entrar", "/conta/entrar", ("Email", Email), ("Senha", Demonstracao.Senha));
        Assert.Equal(HttpStatusCode.OK, (await gerente.GetAsync("/financeiro")).StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await gerente.GetAsync("/usuarios")).StatusCode);

        // Tirar a permissão derruba a sessão que já estava aberta.
        await admin.EnviarAsync($"/usuarios/editar/{usuario.Id}", "/usuarios/salvar", Conta(usuario.Id));
        Assert.Contains("/conta/entrar", (await gerente.GetAsync("/financeiro")).Headers.Location!.ToString());
    }

    [Fact]
    public async Task Financeiro_bate_com_as_ordens_e_aceita_despesa()
    {
        var admin = await oficina.EntrarAsync(Perfil.Administrador);
        var mes = DateTime.Today.AddMonths(-1);
        var ordens = (await oficina.ComBancoAsync(db => db.Ordens.AsNoTracking().Include(o => o.Itens).Where(o => o.Status == StatusOrdem.Entregue).ToListAsync()))
            .Where(o => o.EntregueEm!.Value.Year == mes.Year && o.EntregueEm.Value.Month == mes.Month).ToList();
        Assert.NotEmpty(ordens);

        var data = new DateOnly(mes.Year, mes.Month, 3);
        await admin.EnviarAsync("/financeiro", "/financeiro/despesa",
            ("Form.Descricao", "Teste"), ("Form.Categoria", "Outros"), ("Form.Valor", "33,33"), ("Form.Data", data.ToString("yyyy-MM-dd")));
        var despesas = (await oficina.ComBancoAsync(db => db.Despesas.AsNoTracking().ToListAsync()))
            .Where(d => d.Data.Year == mes.Year && d.Data.Month == mes.Month).ToList();
        Assert.Contains(despesas, d => d.Valor == 33.33m);

        var esperado = new Resultado(ordens.Sum(o => o.Total), ordens.Sum(o => o.CustoPecas), despesas.Sum(d => d.Valor));
        var ptBr = System.Globalization.CultureInfo.GetCultureInfo("pt-BR");
        var html = await LerAsync(admin, $"/financeiro?mes={mes:yyyy-MM}");
        foreach (var valor in new[] { esperado.Faturamento, esperado.Gastos, esperado.Lucro })
            Assert.Contains($"<strong>{valor.ToString("C", ptBr)}</strong>", html);

        var id = despesas.Single(d => d.Valor == 33.33m).Id;
        await admin.EnviarAsync("/financeiro", $"/financeiro/excluirdespesa/{id}");
        Assert.False(await oficina.ComBancoAsync(db => db.Despesas.AnyAsync(d => d.Id == id)));
    }

    [Theory]
    [InlineData("/financeiro?mes=abc")]
    [InlineData("/financeiro?mes=2000-01")]
    [InlineData("/financeiro?mes=9999-12")]
    public async Task Mes_estranho_nao_quebra(string pagina) =>
        Assert.Equal(HttpStatusCode.OK, (await (await oficina.EntrarAsync(Perfil.Administrador)).GetAsync(pagina)).StatusCode);
}
