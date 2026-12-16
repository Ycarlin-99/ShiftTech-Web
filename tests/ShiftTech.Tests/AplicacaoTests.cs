using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ShiftTech.Web.Dados;
using ShiftTech.Web.Infra;

namespace ShiftTech.Tests;

/// <summary>
/// Sobe o sistema inteiro contra um SQL Server de verdade, em um banco criado só para os testes.
/// Use a variável SHIFTTECH_TESTE_SQL para trocar o servidor (padrão: LocalDB).
/// </summary>
public class Oficina : WebApplicationFactory<Program>
{
    private readonly string _conexao =
        (Environment.GetEnvironmentVariable("SHIFTTECH_TESTE_SQL") ?? @"Server=(localdb)\MSSQLLocalDB;Trusted_Connection=True;TrustServerCertificate=True")
        + $";Database=ShiftTechTeste_{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:ShiftTech", _conexao);
        Configurar(builder);
    }

    protected virtual void Configurar(IWebHostBuilder builder) => builder.UseSetting("Demonstracao", "true");

    protected virtual string Endereco => "http://localhost";

    public HttpClient Visitante() =>
        CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri(Endereco) });

    public async Task<HttpClient> EntrarAsync(Perfil perfil)
    {
        var cliente = Visitante();
        var email = Demonstracao.Contas.Single(c => c.Perfil == perfil).Email;
        var resposta = await cliente.EnviarAsync("/conta/entrar", "/conta/entrar", ("Email", email), ("Senha", Demonstracao.Senha));
        Assert.Equal("/", resposta.Headers.Location?.ToString());
        return cliente;
    }

    public async Task<T> ComBancoAsync<T>(Func<OficinaDb, Task<T>> acao)
    {
        await using var escopo = Services.CreateAsyncScope();
        return await acao(escopo.ServiceProvider.GetRequiredService<OficinaDb>());
    }

    public override async ValueTask DisposeAsync()
    {
        await ComBancoAsync(db => db.Database.EnsureDeletedAsync());
        await base.DisposeAsync();
        GC.SuppressFinalize(this);
    }
}

internal static partial class Navegacao
{
    /// <summary>Abre a página do formulário, pega o token antifalsificação e envia, como um navegador.</summary>
    public static async Task<HttpResponseMessage> EnviarAsync(this HttpClient cliente, string pagina, string destino, params (string Nome, string Valor)[] campos)
    {
        var html = await cliente.GetStringAsync(pagina);
        var dados = campos.ToDictionary(c => c.Nome, c => c.Valor);
        dados["__RequestVerificationToken"] = Token().Match(html).Groups[1].Value;
        if (html.VersaoDaOrdem() is { Length: > 0 } versao)
            dados.TryAdd("Form.Versao", versao);
        return await cliente.PostAsync(destino, new FormUrlEncodedContent(dados));
    }

    /// <summary>Como a pessoa que lê o aviso de parecido, marca que conferiu e salva de novo.</summary>
    public static async Task<HttpResponseMessage> EnviarConfirmandoAsync(this HttpClient cliente, string pagina, string destino, params (string Nome, string Valor)[] campos)
    {
        var resposta = await cliente.EnviarAsync(pagina, destino, campos);
        var ciente = Ciente().Match(await resposta.Content.ReadAsStringAsync());
        return ciente.Success ? await cliente.EnviarAsync(pagina, destino, [.. campos, ("ciente", WebUtility.HtmlDecode(ciente.Groups[1].Value))]) : resposta;
    }

    [GeneratedRegex("name=\"ciente\" value=\"([^\"]+)\"")]
    private static partial Regex Ciente();

    public static string VersaoDaOrdem(this string html) => WebUtility.HtmlDecode(Versao().Match(html).Groups[1].Value);

    [GeneratedRegex("name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"")]
    private static partial Regex Token();

    [GeneratedRegex("<input[^>]*value=\"([^\"]+)\"[^>]*name=\"Form.Versao\"")]
    private static partial Regex Versao();
}

public class AplicacaoTests(Oficina oficina) : IClassFixture<Oficina>
{
    [Theory]
    [InlineData("/")]
    [InlineData("/ordens")]
    [InlineData("/clientes")]
    [InlineData("/usuarios")]
    public async Task Sem_login_vai_para_a_entrada(string pagina)
    {
        var cliente = oficina.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var resposta = await cliente.GetAsync(pagina);
        Assert.Equal(HttpStatusCode.Redirect, resposta.StatusCode);
        Assert.Contains("/conta/entrar", resposta.Headers.Location!.ToString());
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/ordens")]
    [InlineData("/ordens?atrasadas=true&status=EmAndamento&busca=a")]
    [InlineData("/ordens/nova?busca=gol")]
    [InlineData("/ordens/nova?veiculoId=1")]
    [InlineData("/ordens/detalhes/1")]
    [InlineData("/ordens/imprimir/1")]
    [InlineData("/clientes?busca=529.982")]
    [InlineData("/clientes/detalhes/1")]
    [InlineData("/clientes/editar/1")]
    [InlineData("/veiculos?busca=fkt")]
    [InlineData("/veiculos/detalhes/1")]
    [InlineData("/veiculos/editar/1")]
    [InlineData("/pecas?mostrar=Repor")]
    [InlineData("/compras")]
    [InlineData("/compras/compradas")]
    [InlineData("/pecas/nova")]
    [InlineData("/pecas/detalhes/1")]
    [InlineData("/usuarios")]
    [InlineData("/usuarios/editar/2")]
    [InlineData("/conta/senha")]
    public async Task Paginas_abrem_para_o_administrador(string pagina)
    {
        var admin = await oficina.EntrarAsync(Perfil.Administrador);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync(pagina)).StatusCode);
    }

    [Theory]
    [InlineData("/clientes")]
    [InlineData("/usuarios")]
    [InlineData("/pecas/nova")]
    [InlineData("/ordens/nova")]
    public async Task Mecanico_nao_acessa_atendimento_nem_administracao(string pagina)
    {
        var mecanico = await oficina.EntrarAsync(Perfil.Mecanico);
        var resposta = await mecanico.GetAsync(pagina);
        Assert.Contains("/conta/semacesso", resposta.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Mecanico_nao_cancela_nem_enviando_o_formulario_a_mao()
    {
        var mecanico = await oficina.EntrarAsync(Perfil.Mecanico);
        var id = await oficina.ComBancoAsync(db => db.Ordens.Where(o => o.Status == StatusOrdem.Aberta).Select(o => o.Id).FirstAsync());
        await mecanico.EnviarAsync($"/ordens/detalhes/{id}", $"/ordens/alterarstatus/{id}", ("status", "Cancelada"));
        Assert.NotEqual(StatusOrdem.Cancelada, await oficina.ComBancoAsync(db => db.Ordens.Where(o => o.Id == id).Select(o => o.Status).SingleAsync()));
    }

    [Fact]
    public async Task Atendente_abre_ordem_e_adiciona_peca_com_baixa_no_estoque()
    {
        var atendente = await oficina.EntrarAsync(Perfil.Atendente);
        var veiculo = await oficina.ComBancoAsync(db => db.Veiculos.SingleAsync(v => v.Placa == "BTR3390"));
        var peca = await oficina.ComBancoAsync(db => db.Pecas.SingleAsync(p => p.Codigo == "ELE-200"));

        var resposta = await atendente.EnviarConfirmandoAsync($"/ordens/nova?veiculoId={veiculo.Id}", "/ordens/nova",
            ("Form.VeiculoId", veiculo.Id.ToString()), ("Form.Problema", "Não dá partida"));
        var detalhes = resposta.Headers.Location!.ToString();
        var id = int.Parse(detalhes.Split('/').Last());

        await atendente.EnviarAsync(detalhes, $"/ordens/adicionarpeca/{id}", ("pecaId", peca.Id.ToString()), ("quantidade", "2"));
        await atendente.EnviarAsync(detalhes, detalhes, ("Form.Diagnostico", "Bateria sem carga"), ("Form.MaoDeObra", "89,90"));

        var ordem = await oficina.ComBancoAsync(db => db.Ordens.Include(o => o.Itens).SingleAsync(o => o.Id == id));
        Assert.Equal(veiculo.ClienteId, ordem.ClienteId);
        Assert.Equal(2 * peca.Preco + 89.90m, ordem.Total);
        Assert.Equal(peca.Estoque - 2, await oficina.ComBancoAsync(db => db.Pecas.Where(p => p.Id == peca.Id).Select(p => p.Estoque).SingleAsync()));
    }

    [Fact]
    public async Task Cancelar_pela_tela_devolve_o_estoque()
    {
        var admin = await oficina.EntrarAsync(Perfil.Administrador);
        var ordem = await oficina.ComBancoAsync(db => db.Ordens.Include(o => o.Itens).FirstAsync(o => o.Status == StatusOrdem.AguardandoAprovacao));
        var item = ordem.Itens.First(i => i.Tipo == TipoItem.Peca);
        Task<int> Estoque() => oficina.ComBancoAsync(db => db.Pecas.Where(p => p.Id == item.PecaId).Select(p => p.Estoque).SingleAsync());
        var antes = await Estoque();

        await admin.EnviarAsync($"/ordens/detalhes/{ordem.Id}", $"/ordens/alterarstatus/{ordem.Id}", ("status", "Cancelada"));
        Assert.Equal(antes + item.Quantidade, await Estoque());
    }

    [Fact]
    public async Task Duas_pessoas_nao_gastam_a_mesma_ultima_peca()
    {
        await using var escopoA = oficina.Services.CreateAsyncScope();
        await using var escopoB = oficina.Services.CreateAsyncScope();
        var a = escopoA.ServiceProvider.GetRequiredService<OficinaDb>();
        var b = escopoB.ServiceProvider.GetRequiredService<OficinaDb>();
        var agora = DateTime.Now;

        async Task PrepararAsync(OficinaDb db)
        {
            var ordem = await db.Ordens.Include(o => o.Itens).FirstAsync(o => o.Status == StatusOrdem.AguardandoPecas);
            ordem.AdicionarPeca(await db.Pecas.SingleAsync(p => p.Codigo == "ARR-040"), 1, agora);
        }

        await PrepararAsync(a);
        await PrepararAsync(b);
        await a.SaveChangesAsync();
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => b.SaveChangesAsync());
    }

    [Fact]
    public async Task Cliente_com_veiculo_nao_e_excluido()
    {
        var admin = await oficina.EntrarAsync(Perfil.Administrador);
        await admin.EnviarAsync("/clientes/detalhes/1", "/clientes/excluir/1");
        Assert.True(await oficina.ComBancoAsync(db => db.Clientes.AnyAsync(c => c.Id == 1)));
        Assert.Contains("não pode ser excluído", WebUtility.HtmlDecode(await admin.GetStringAsync("/clientes/detalhes/1")));
    }

    [Fact]
    public async Task Cpf_repetido_mostra_erro_no_campo()
    {
        var admin = await oficina.EntrarAsync(Perfil.Administrador);
        var resposta = await admin.EnviarAsync("/clientes/novo", "/clientes/salvar",
            ("Id", "0"), ("Nome", "Outra Ana"), ("Documento", "529.982.247-25"), ("Telefone", "(17) 99999-0000"));
        Assert.Contains("Já existe um cliente", WebUtility.HtmlDecode(await resposta.Content.ReadAsStringAsync()));
    }

    [Fact]
    public async Task Formulario_mostra_todos_os_erros_de_uma_vez()
    {
        var admin = await oficina.EntrarAsync(Perfil.Administrador);
        var resposta = await admin.EnviarAsync("/clientes/novo", "/clientes/salvar",
            ("Id", "0"), ("Nome", ""), ("Documento", "111.111.111-11"), ("Telefone", "12"));
        var html = WebUtility.HtmlDecode(await resposta.Content.ReadAsStringAsync());
        Assert.Contains("Informe o nome.", html);
        Assert.Contains("CPF ou CNPJ inválido", html);
        Assert.Contains("telefone com DDD", html);
    }

    [Fact]
    public async Task Pagina_do_cliente_nao_revela_dados_pessoais()
    {
        var ordem = await oficina.ComBancoAsync(db => db.Ordens.Include(o => o.Cliente).Include(o => o.Veiculo).FirstAsync(o => o.Status == StatusOrdem.Concluida));
        var html = WebUtility.HtmlDecode(await oficina.CreateClient().GetStringAsync($"/acompanhar/{ordem.CodigoAcompanhamento}"));

        Assert.Contains(ordem.Veiculo.Modelo, html);
        Assert.DoesNotContain(ordem.Cliente.Nome, html);
        Assert.DoesNotContain(ordem.Cliente.Telefone, html);
        Assert.DoesNotContain(ordem.Veiculo.Placa, html);
        Assert.Equal(HttpStatusCode.NotFound, (await oficina.CreateClient().GetAsync("/acompanhar/" + new string('0', 24))).StatusCode);
    }

    [Fact]
    public async Task Formulario_sem_token_e_recusado()
    {
        var admin = await oficina.EntrarAsync(Perfil.Administrador);
        var resposta = await admin.PostAsync("/clientes/excluir/1", new FormUrlEncodedContent([]));
        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Cinco_senhas_erradas_bloqueiam_a_conta()
    {
        var cliente = oficina.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        const string Email = "tiago@shifttech.exemplo";
        for (var i = 0; i < 5; i++)
            await cliente.EnviarAsync("/conta/entrar", "/conta/entrar", ("Email", Email), ("Senha", "errada"));

        var resposta = await cliente.EnviarAsync("/conta/entrar", "/conta/entrar", ("Email", Email), ("Senha", Demonstracao.Senha));
        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.NotNull(await oficina.ComBancoAsync(db => db.Usuarios.Where(u => u.Email == Email).Select(u => u.BloqueadoAte).SingleAsync()));
    }

    [Fact]
    public async Task Senha_nunca_fica_legivel_no_banco() =>
        Assert.DoesNotContain(await oficina.ComBancoAsync(db => db.Usuarios.Select(u => u.SenhaHash).ToListAsync()), h => h.Contains(Demonstracao.Senha));
}

/// <summary>Primeira execução de verdade: sem dados fictícios e com o administrador vindo da configuração.</summary>
public class OficinaReal : Oficina
{
    public const string Email = "dona@oficina.exemplo";
    public const string Senha = "senha-so-deste-teste";

    protected override void Configurar(IWebHostBuilder builder) => builder
        .UseSetting("Demonstracao", "false").UseSetting("Admin:Email", Email).UseSetting("Admin:Senha", Senha);
}

public class PrimeiraExecucaoTests(OficinaReal oficina) : IClassFixture<OficinaReal>
{
    [Fact]
    public async Task Cria_so_o_administrador_configurado_e_esconde_a_demonstracao()
    {
        var cliente = oficina.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        Assert.DoesNotContain(Demonstracao.Senha, await cliente.GetStringAsync("/conta/entrar"));
        Assert.Equal(1, await oficina.ComBancoAsync(db => db.Usuarios.CountAsync()));
        Assert.Equal(0, await oficina.ComBancoAsync(db => db.Clientes.CountAsync()));

        var resposta = await cliente.EnviarAsync("/conta/entrar", "/conta/entrar", ("Email", OficinaReal.Email), ("Senha", OficinaReal.Senha));
        Assert.Equal("/", resposta.Headers.Location?.ToString());
        foreach (var pagina in new[] { "/", "/ordens", "/ordens/nova", "/clientes", "/veiculos", "/pecas" })
            Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync(pagina)).StatusCode);
    }
}

public class DecimalBrasileiroTests
{
    [Theory]
    [InlineData("89,90", 89.90)]
    [InlineData("89.90", 89.90)]
    [InlineData("1.500", 1500)]
    [InlineData("1.500,50", 1500.50)]
    [InlineData("R$ 80", 80)]
    public void Entende_os_formatos_digitados(string texto, double esperado)
    {
        Assert.True(DecimalBrasileiro.TentarLer(texto, out var numero));
        Assert.Equal((decimal)esperado, numero);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("99999999999")]
    public void Recusa_o_que_nao_e_valor(string texto) => Assert.False(DecimalBrasileiro.TentarLer(texto, out _));
}
