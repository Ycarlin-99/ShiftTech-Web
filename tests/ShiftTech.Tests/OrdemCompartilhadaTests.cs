using System.Net;
using Microsoft.EntityFrameworkCore;

namespace ShiftTech.Tests;

/// <summary>Mecânico e atendimento mexendo na mesma OS: ninguém perde texto nem tira cobrança sem registro.</summary>
public class OrdemCompartilhadaTests(Oficina oficina) : IClassFixture<Oficina>
{
    private Task<OrdemServico> LerAsync(int id) =>
        oficina.ComBancoAsync(db => db.Ordens.AsNoTracking().Include(o => o.Itens).Include(o => o.Historico).SingleAsync(o => o.Id == id));

    private async Task<int> NovaOrdemAsync(HttpClient atendente)
    {
        var resposta = await atendente.EnviarConfirmandoAsync("/ordens/nova?veiculoId=1", "/ordens/nova", ("Form.VeiculoId", "1"), ("Form.Problema", "Revisão"));
        return int.Parse(resposta.Headers.Location!.ToString().Split('/').Last());
    }

    private static async Task ConcluirAsync(HttpClient cliente, int id)
    {
        var pagina = $"/ordens/detalhes/{id}";
        await cliente.EnviarAsync(pagina, pagina, ("Form.Diagnostico", "Feito"));
        foreach (var status in new[] { "EmAndamento", "Concluida" })
            await cliente.EnviarAsync(pagina, $"/ordens/alterarstatus/{id}", ("status", status));
    }

    [Fact]
    public async Task Quem_salva_depois_e_avisado_e_nao_apaga_o_texto_do_outro()
    {
        var atendente = await oficina.EntrarAsync(Perfil.Atendente);
        var mecanico = await oficina.EntrarAsync(Perfil.Mecanico);
        var pagina = $"/ordens/detalhes/{await NovaOrdemAsync(atendente)}";
        var id = int.Parse(pagina.Split('/').Last());
        var antiga = (await mecanico.GetStringAsync(pagina)).VersaoDaOrdem();
        Assert.NotEmpty(antiga);

        await atendente.EnviarAsync(pagina, pagina, ("Form.Diagnostico", "Texto do atendente"), ("Form.MaoDeObra", "80"));
        var resposta = await mecanico.EnviarAsync(pagina, pagina, ("Form.Diagnostico", "Texto do mecânico"), ("Form.Versao", antiga));

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var html = WebUtility.HtmlDecode(await resposta.Content.ReadAsStringAsync());
        Assert.Contains("Outra pessoa salvou", html);
        Assert.Contains("Texto do atendente", html);
        Assert.Contains("Texto do mecânico", html);
        Assert.DoesNotContain("R$", html);
        Assert.Equal("Texto do atendente", (await LerAsync(id)).Diagnostico);

        // A página de aviso já traz a versão nova: salvar de novo funciona.
        var nova = html.VersaoDaOrdem();
        Assert.NotEqual(antiga, nova);
        await mecanico.EnviarAsync(pagina, pagina, ("Form.Diagnostico", "Os dois textos"), ("Form.Versao", nova));
        var depois = await LerAsync(id);
        Assert.Equal(("Os dois textos", 80m), (depois.Diagnostico, depois.MaoDeObra));
    }

    [Fact]
    public async Task Quem_editava_uma_OS_que_foi_concluida_nao_perde_o_que_digitou()
    {
        var atendente = await oficina.EntrarAsync(Perfil.Atendente);
        var id = await NovaOrdemAsync(atendente);
        var pagina = $"/ordens/detalhes/{id}";
        var antiga = (await atendente.GetStringAsync(pagina)).VersaoDaOrdem();
        await ConcluirAsync(atendente, id);

        var resposta = await atendente.EnviarAsync(pagina, pagina, ("Form.Diagnostico", "Digitado tarde"), ("Form.Versao", antiga));
        Assert.Contains("Digitado tarde", WebUtility.HtmlDecode(await resposta.Content.ReadAsStringAsync()));
        Assert.Equal("Feito", (await LerAsync(id)).Diagnostico);
    }

    [Fact]
    public async Task Mecanico_nao_remove_servico_com_preco_e_a_remocao_fica_so_no_historico_interno()
    {
        var atendente = await oficina.EntrarAsync(Perfil.Atendente);
        var mecanico = await oficina.EntrarAsync(Perfil.Mecanico);
        var id = await NovaOrdemAsync(atendente);
        var pagina = $"/ordens/detalhes/{id}";
        await atendente.EnviarAsync(pagina, $"/ordens/adicionarservico/{id}", ("descricao", "Geometria"), ("valor", "60"));
        (string, string)[] item = [("itemId", (await LerAsync(id)).Itens.Single().Id.ToString())];

        Assert.DoesNotContain("Remover Geometria", await mecanico.GetStringAsync(pagina));
        await mecanico.EnviarAsync(pagina, $"/ordens/removeritem/{id}", item);
        Assert.Single((await LerAsync(id)).Itens);

        await atendente.EnviarAsync(pagina, $"/ordens/removeritem/{id}", item);
        var ordem = await LerAsync(id);
        Assert.Empty(ordem.Itens);
        Assert.Equal(("Removeu Geometria", 60m), (ordem.Historico.Last().Descricao, ordem.Historico.Last().Valor));

        var interna = await mecanico.GetStringAsync(pagina);
        Assert.Contains("Removeu Geometria", interna);
        Assert.DoesNotContain("R$", interna);
        Assert.DoesNotContain("Geometria", await oficina.CreateClient().GetStringAsync($"/acompanhar/{ordem.CodigoAcompanhamento}"));
    }

    [Fact]
    public async Task Atendente_lanca_mao_de_obra_na_OS_concluida_mas_o_mecanico_nao()
    {
        var atendente = await oficina.EntrarAsync(Perfil.Atendente);
        var mecanico = await oficina.EntrarAsync(Perfil.Mecanico);
        var id = await NovaOrdemAsync(atendente);
        var pagina = $"/ordens/detalhes/{id}";
        await ConcluirAsync(mecanico, id);

        var negada = await mecanico.EnviarAsync(pagina, $"/ordens/definirmaodeobra/{id}", ("valor", "1"));
        Assert.Contains("/conta/semacesso", negada.Headers.Location!.ToString());

        await atendente.EnviarAsync(pagina, $"/ordens/definirmaodeobra/{id}", ("valor", "150,50"));
        var ordem = await LerAsync(id);
        Assert.Equal((150.50m, StatusOrdem.Concluida), (ordem.MaoDeObra, ordem.Status));

        await atendente.EnviarAsync(pagina, $"/ordens/alterarstatus/{id}", ("status", "Entregue"));
        await atendente.EnviarAsync(pagina, $"/ordens/definirmaodeobra/{id}", ("valor", "1"));
        Assert.Equal(150.50m, (await LerAsync(id)).MaoDeObra);
    }
}
