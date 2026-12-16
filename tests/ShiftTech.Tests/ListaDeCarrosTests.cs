using System.Net;
using Microsoft.EntityFrameworkCore;

namespace ShiftTech.Tests;

public class BuscaDeCarrosTests
{
    private static readonly List<ModeloCarro> Lista = CatalogoVeiculos.Todos.Select(c =>
    {
        var modelo = new ModeloCarro(c.Marca, c.Modelo);
        modelo.Motores.AddRange(CatalogoMotores.De(c.Marca, c.Modelo).Select(m => new MotorCarro(m.Nome, m.Codigo, m.Tipo, m.Combustivel)));
        return modelo;
    }).ToList();

    private static List<string> Procurar(string texto) =>
        BuscaDeCarros.Procurar(Lista, texto, 15).Select(c => $"{c.Modelo.Descricao} {c.Motor?.Nome}".Trim()).ToList();

    [Theory]
    [InlineData("gol", "Volkswagen Gol")]
    [InlineData("vw golf", "Volkswagen Golf")]
    [InlineData("gol 1.0 tsi", null)]
    [InlineData("golf ea888", "Volkswagen Golf 2.0 TSI")]
    [InlineData("EA 888 golf", "Volkswagen Golf 2.0 TSI")]
    [InlineData("hb20 turbo", "Hyundai HB20 1.0 Turbo")]
    [InlineData("hr v", "Honda HR-V")]
    [InlineData("t cross 1.4", "Volkswagen T-Cross 1.4 TSI")]
    [InlineData("hb 20 turbo", "Hyundai HB20 1.0 Turbo")]
    [InlineData("grand siena", "Fiat Grand Siena")]
    [InlineData("corolla 1.8", "Toyota Corolla 1.8 16V")]
    [InlineData("megane 2,0", "Renault Mégane 2.0 16V")]
    [InlineData("corola", "Toyota Corolla")]
    [InlineData("wolksvagen fusca", "Volkswagen Fusca")]
    public void Acha_o_carro_em_primeiro(string texto, string? primeiro)
    {
        if (primeiro is null)
            Assert.DoesNotContain("Volkswagen Gol 1.0 TSI", Procurar(texto));
        else
            Assert.Equal(primeiro, Procurar(texto).FirstOrDefault());
    }

    [Fact]
    public void Mostra_o_modelo_parecido_antes_da_lista_de_motores() =>
        Assert.Equal(["Volkswagen Gol", "Volkswagen Golf"], Procurar("gol").Take(2));

    [Fact]
    public void Cilindrada_nao_se_confunde_com_o_nome_do_modelo() =>
        Assert.All(Procurar("peugeot 2.0"), c => Assert.Contains("2.0", c));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("--")]
    [InlineData("zzzzzz")]
    public void Sem_resultado_devolve_vazio(string texto) => Assert.Empty(Procurar(texto));
}

public class ListaDeCarrosTests(Oficina oficina) : IClassFixture<Oficina>
{
    private Task<ModeloCarro> ModeloAsync(string nome) => oficina.ComBancoAsync(db =>
        db.Modelos.AsNoTracking().Include(m => m.Motores).Include(m => m.Versoes).SingleAsync(m => m.Nome == nome));

    [Fact]
    public async Task Todo_modelo_da_lista_inicial_chega_ao_banco() =>
        Assert.True(await oficina.ComBancoAsync(db => db.Modelos.CountAsync()) >= CatalogoVeiculos.Todos.Count);

    [Fact]
    public async Task Administrador_corrige_um_motor_e_o_cadastro_ja_usa_o_certo()
    {
        var admin = await oficina.EntrarAsync(Perfil.Administrador);
        var modelo = await ModeloAsync("Etios");
        var motor = modelo.Motores.Single(m => m.Nome == "1.3 16V");
        var pagina = $"/catalogo/detalhes/{modelo.Id}";

        await admin.EnviarAsync(pagina, $"/catalogo/salvarmotor/{modelo.Id}",
            ("Form.Id", motor.Id.ToString()), ("Form.Nome", "1.3 DOHC"), ("Form.Codigo", "1NR-FBE"), ("Form.Tipo", "4 cilindros"), ("Form.Combustivel", "Flex"));
        await admin.EnviarAsync(pagina, $"/catalogo/adicionarversao/{modelo.Id}", ("versao", "Aibo"));

        var opcoes = await admin.GetStringAsync("/veiculos/opcoes?marca=toyota&modelo=etios");
        Assert.Contains("1NR-FBE", opcoes);
        Assert.DoesNotContain("1.3 16V", opcoes);
        Assert.Contains("Aibo", opcoes);
        Assert.Contains("1NR-FBE", await admin.GetStringAsync("/veiculos/procurar?texto=etios+dohc"));
    }

    [Fact]
    public async Task Nao_aceita_motor_versao_nem_modelo_repetido()
    {
        var admin = await oficina.EntrarAsync(Perfil.Administrador);
        var modelo = await ModeloAsync("Argo");
        var pagina = $"/catalogo/detalhes/{modelo.Id}";

        var resposta = await admin.EnviarAsync(pagina, $"/catalogo/salvarmotor/{modelo.Id}", ("Form.Id", "0"), ("Form.Nome", "1.0 FIREFLY"));
        Assert.Contains("já tem um motor", WebUtility.HtmlDecode(await resposta.Content.ReadAsStringAsync()));
        await admin.EnviarAsync(pagina, $"/catalogo/adicionarversao/{modelo.Id}", ("versao", "drive"));
        await admin.EnviarAsync("/catalogo", "/catalogo/novo", ("marca", "FIAT"), ("modelo", "argo"));

        var depois = await ModeloAsync("Argo");
        Assert.Equal((modelo.Motores.Count, modelo.Versoes.Count), (depois.Motores.Count, depois.Versoes.Count));
        Assert.Equal(1, await oficina.ComBancoAsync(db => db.Modelos.CountAsync(m => m.Nome == "Argo")));
    }

    [Fact]
    public async Task Motor_removido_nao_volta_quando_so_a_cor_do_carro_muda()
    {
        var admin = await oficina.EntrarAsync(Perfil.Administrador);
        (string, string)[] Carro(int id, string cor) =>
            [("Id", id.ToString()), ("ClienteId", "1"), ("Placa", "LST1A11"), ("Marca", "Fiat"), ("Modelo", "Bravo"), ("Ano", "2012"), ("Motor", "9.9 Teste"), ("Cor", cor)];
        await admin.EnviarAsync("/veiculos/novo", "/veiculos/salvar", Carro(0, "Azul"));
        var modelo = await ModeloAsync("Bravo");
        var motor = modelo.Motores.Single(m => m.Nome == "9.9 Teste");

        await admin.EnviarAsync($"/catalogo/detalhes/{modelo.Id}", $"/catalogo/removermotor/{modelo.Id}", ("motorId", motor.Id.ToString()));
        var id = await oficina.ComBancoAsync(db => db.Veiculos.Where(v => v.Placa == "LST1A11").Select(v => v.Id).SingleAsync());
        await admin.EnviarAsync($"/veiculos/editar/{id}", "/veiculos/salvar", Carro(id, "Preto"));

        Assert.DoesNotContain((await ModeloAsync("Bravo")).Motores, m => m.Nome == "9.9 Teste");
        Assert.Equal("9.9 Teste", await oficina.ComBancoAsync(db => db.Veiculos.Where(v => v.Id == id).Select(v => v.Motor).SingleAsync()));
    }

    [Fact]
    public async Task So_o_administrador_muda_a_lista_e_o_mecanico_nao_consulta()
    {
        var atendente = await oficina.EntrarAsync(Perfil.Atendente);
        Assert.Contains("/conta/semacesso", (await atendente.GetAsync("/catalogo")).Headers.Location!.ToString());
        Assert.Equal(HttpStatusCode.OK, (await atendente.GetAsync("/veiculos/procurar?texto=gol")).StatusCode);
        var mecanico = await oficina.EntrarAsync(Perfil.Mecanico);
        Assert.Equal(HttpStatusCode.Redirect, (await mecanico.GetAsync("/veiculos/procurar?texto=gol")).StatusCode);
    }

    [Theory]
    [InlineData("/catalogo")]
    [InlineData("/catalogo?busca=ea888&pagina=99")]
    [InlineData("/catalogo?busca=zzzz")]
    public async Task Paginas_da_lista_abrem(string pagina) =>
        Assert.Equal(HttpStatusCode.OK, (await (await oficina.EntrarAsync(Perfil.Administrador)).GetAsync(pagina)).StatusCode);
}
