using System.Net;
using Microsoft.EntityFrameworkCore;

namespace ShiftTech.Tests;

public class SemelhancaTests
{
    [Theory]
    [InlineData("Filtro de óleo", "FILTRO OLEO")]
    [InlineData("Pastilha de freio", "Pastilhas freio")]
    [InlineData("Filtro de óleo", "óleo filtro")]
    [InlineData("Bomba d'água", "bomba de agua")]
    public void Mesmo_nome_escrito_de_outro_jeito(string a, string b) => Assert.True(Semelhanca.Iguais(a, b, frase: true));

    [Theory]
    [InlineData("Filtro de óleo", "Filtro de ar")]
    [InlineData("Óleo 5W30", "Óleo 5W40")]
    [InlineData("Bateria 60 Ah", "Bateria 70 Ah")]
    [InlineData("Amortecedor dianteiro", "Amortecedor traseiro")]
    [InlineData("Ana Lima", "Ana Souza")]
    [InlineData("Óleo", "Óleo de câmbio")]
    [InlineData("", "")]
    [InlineData("de", "para")]
    public void Coisas_diferentes_nao_viram_parecidas(string a, string b) => Assert.False(Semelhanca.Parecidos(a, b, frase: true));

    [Theory]
    [InlineData("Ana Lima", "Ana Lima Souza")]
    [InlineData("Amortecedor dianteiro", "Amortecedor diantero")]
    [InlineData("Filtro de óleo", "Filtro de óleo Mann")]
    public void Parecidos_mas_nao_iguais(string a, string b)
    {
        Assert.False(Semelhanca.Iguais(a, b, frase: true));
        Assert.True(Semelhanca.Parecidos(a, b, frase: true));
    }

    [Theory]
    [InlineData("2.0 TSI", "TSI 2,0", true)]
    [InlineData("1.6 8V", "1.6 16V", false)]
    [InlineData("LT", "LTZ", false)]
    [InlineData("208", "206", false)]
    public void Motores_versoes_e_modelos(string a, string b, bool parecidos) => Assert.Equal(parecidos, Semelhanca.Parecidos(a, b));

    [Theory]
    [InlineData("FRE-010", "fre 010", true)]
    [InlineData("FRE-010", "FRE-020", false)]
    [InlineData("1-10", "11-0", false)]
    [InlineData("--", "//", false)]
    public void Codigos_de_peca(string a, string b, bool iguais) => Assert.Equal(iguais, Semelhanca.MesmoCodigo(a, b));

    [Theory]
    [InlineData("ABC1D23", "ABC1D24", true)]
    [InlineData("ABC1D23", "ABC1D32", true)]
    [InlineData("ABC1D23", "ABC1D23", false)]
    [InlineData("ABC1D23", "ABC9D99", false)]
    public void Placas(string a, string b, bool parecidas) => Assert.Equal(parecidas, Semelhanca.PlacasParecidas(a, b));

    [Fact]
    public void Telefone_ignora_pontuacao_zero_e_codigo_do_pais() =>
        Assert.All(["+55 (17) 99123-4567", "017 99123 4567"], t => Assert.Equal("17991234567", Semelhanca.Telefone(t)));

    [Fact]
    public void A_lista_inicial_nao_tem_iguais()
    {
        foreach (var marca in CatalogoVeiculos.Todos.GroupBy(c => c.Marca))
            SemIguais(marca.Key, [.. marca.Select(c => c.Modelo)]);
        foreach (var c in CatalogoVeiculos.Todos)
        {
            SemIguais(c.ToString(), [.. CatalogoMotores.De(c.Marca, c.Modelo).Select(m => m.Nome)]);
            SemIguais(c.ToString(), [.. CatalogoVersoes.De(c.Marca, c.Modelo)]);
        }

        static void SemIguais(string onde, string[] nomes)
        {
            for (var i = 0; i < nomes.Length; i++)
                for (var j = i + 1; j < nomes.Length; j++)
                    Assert.False(Semelhanca.Iguais(nomes[i], nomes[j]), $"{onde}: {nomes[i]} e {nomes[j]}");
        }
    }
}

public class CadastroParecidoTests(Oficina oficina) : IClassFixture<Oficina>
{
    private const string Pergunta = "Ainda não foi salvo";

    private static async Task<string> TextoAsync(HttpResponseMessage resposta) => WebUtility.HtmlDecode(await resposta.Content.ReadAsStringAsync());

    private static (string, string)[] Cliente(string nome, string documento, string telefone, int id = 0) =>
        [("Id", id.ToString()), ("Nome", nome), ("Documento", documento), ("Telefone", telefone)];

    private static (string, string)[] Peca(string codigo, string nome) =>
        [("Codigo", codigo), ("Nome", nome), ("Preco", "10,00"), ("EstoqueMinimo", "0"), ("EstoqueInicial", "0")];

    private static (string, string)[] Carro(string placa, string marca, string modelo, int dono = 1) =>
        [("Id", "0"), ("ClienteId", dono.ToString()), ("Placa", placa), ("Marca", marca), ("Modelo", modelo), ("Ano", "2015")];

    [Fact]
    public async Task Cliente_parecido_so_entra_depois_de_confirmar()
    {
        var atendente = await oficina.EntrarAsync(Perfil.Atendente);
        var dados = Cliente("ANA LIMA", "390.533.447-05", "(11) 90000-0001");
        var html = await TextoAsync(await atendente.EnviarAsync("/clientes/novo", "/clientes/salvar", dados));
        Assert.Contains(Pergunta, html);
        Assert.Contains("mesmo nome", html);
        Assert.False(await oficina.ComBancoAsync(db => db.Clientes.AnyAsync(c => c.Documento == "39053344705")));

        // Confirmar um parecido não vale para outro que apareça depois.
        Assert.Contains(Pergunta, await TextoAsync(await atendente.EnviarAsync("/clientes/novo", "/clientes/salvar", [.. dados, ("ciente", "outra coisa")])));

        Assert.Equal(HttpStatusCode.Redirect, (await atendente.EnviarConfirmandoAsync("/clientes/novo", "/clientes/salvar", dados)).StatusCode);
        var id = await oficina.ComBancoAsync(db => db.Clientes.Where(c => c.Documento == "39053344705").Select(c => c.Id).SingleAsync());
        // Editar sem mudar nome nem telefone não pergunta de novo.
        Assert.Equal(HttpStatusCode.Redirect, (await atendente.EnviarAsync($"/clientes/editar/{id}", "/clientes/salvar", [.. Cliente("ANA LIMA", "390.533.447-05", "(11) 90000-0001", id), ("Cidade", "Bebedouro")])).StatusCode);
    }

    [Fact]
    public async Task Cliente_com_o_mesmo_telefone_e_avisado() =>
        Assert.Contains("mesmo telefone", await TextoAsync(await (await oficina.EntrarAsync(Perfil.Atendente))
            .EnviarAsync("/clientes/novo", "/clientes/salvar", Cliente("Zilda Moura", "390.533.447-05", "17 991234567"))));

    [Theory]
    [InlineData("fre 010", "Coisa nova", "Já existe uma peça com este código: FRE-010")]
    [InlineData("NOVO-1", "filtro oleo", "Esta peça já existe: Filtro de óleo")]
    [InlineData("NOVO-1", "Filtro de óleo Mann", Pergunta)]
    public async Task Peca_repetida_ou_parecida_nao_e_salva(string codigo, string nome, string mensagem)
    {
        var admin = await oficina.EntrarAsync(Perfil.Administrador);
        var antes = await oficina.ComBancoAsync(db => db.Pecas.CountAsync());
        Assert.Contains(mensagem, await TextoAsync(await admin.EnviarAsync("/pecas/nova", "/pecas/nova", Peca(codigo, nome))));
        Assert.Equal(antes, await oficina.ComBancoAsync(db => db.Pecas.CountAsync()));
    }

    [Fact]
    public async Task Veiculo_com_placa_quase_igual_pede_confirmacao()
    {
        var atendente = await oficina.EntrarAsync(Perfil.Atendente);
        var html = await TextoAsync(await atendente.EnviarAsync("/veiculos/novo", "/veiculos/salvar", Carro("DLP4822", "Fiat", "Uno", 2)));
        Assert.Contains(Pergunta, html);
        Assert.Contains("DLP-4821", html);
        Assert.Equal(HttpStatusCode.Redirect, (await atendente.EnviarConfirmandoAsync("/veiculos/novo", "/veiculos/salvar", Carro("DLP4822", "Fiat", "Uno", 2))).StatusCode);
    }

    [Fact]
    public async Task Modelo_com_erro_de_digitacao_nao_entra_na_lista_sem_perguntar()
    {
        var atendente = await oficina.EntrarAsync(Perfil.Atendente);
        Assert.Contains("existe Toyota Corolla", await TextoAsync(await atendente.EnviarAsync("/veiculos/novo", "/veiculos/salvar", Carro("KKK7J77", "Toyota", "Corola"))));
        Assert.False(await oficina.ComBancoAsync(db => db.Modelos.AnyAsync(m => m.Nome == "Corola")));
    }

    [Fact]
    public async Task Lista_de_carros_recusa_igual_e_pergunta_parecido()
    {
        var admin = await oficina.EntrarAsync(Perfil.Administrador);
        var golf = await oficina.ComBancoAsync(db => db.Modelos.Where(m => m.Nome == "Golf").Select(m => m.Id).SingleAsync());
        var pagina = $"/catalogo/detalhes/{golf}";

        Assert.Contains("motor igual: 2.0 TSI", await TextoAsync(await admin.EnviarAsync(pagina, $"/catalogo/salvarmotor/{golf}", ("Form.Id", "0"), ("Form.Nome", "TSI 2.0"))));
        Assert.Contains("Versão Highline", await TextoAsync(await admin.EnviarAsync(pagina, $"/catalogo/adicionarversao/{golf}", ("versao", "Higline"))));
        Assert.Contains("existe Toyota Corolla", await TextoAsync(await admin.EnviarAsync("/catalogo", "/catalogo/novo", ("marca", "Toyota"), ("modelo", "Corola"))));
        Assert.Equal(HttpStatusCode.Redirect, (await admin.EnviarConfirmandoAsync(pagina, $"/catalogo/adicionarversao/{golf}", ("versao", "Higline"))).StatusCode);
        Assert.Contains("Higline", await admin.GetStringAsync(pagina));
    }

    [Fact]
    public async Task Segunda_ordem_do_mesmo_carro_e_despesa_repetida_pedem_confirmacao()
    {
        var admin = await oficina.EntrarAsync(Perfil.Administrador);
        var carro = await oficina.ComBancoAsync(db => db.Ordens.Where(o => o.Status == StatusOrdem.Aberta).Select(o => o.VeiculoId).FirstAsync());
        (string, string)[] ordem = [("Form.VeiculoId", carro.ToString()), ("Form.Problema", "Barulho")];
        Assert.Contains("deste veículo (aberta)", await TextoAsync(await admin.EnviarAsync($"/ordens/nova?veiculoId={carro}", "/ordens/nova", ordem)));
        Assert.Equal(HttpStatusCode.Redirect, (await admin.EnviarConfirmandoAsync($"/ordens/nova?veiculoId={carro}", "/ordens/nova", ordem)).StatusCode);

        var hoje = DateOnly.FromDateTime(DateTime.Now.AddDays(-1)).ToString("yyyy-MM-dd");
        (string, string)[] Luz(string nome) => [("Form.Descricao", nome), ("Form.Categoria", "Outros"), ("Form.Valor", "77,77"), ("Form.Data", hoje)];
        Assert.Equal(HttpStatusCode.Redirect, (await admin.EnviarAsync("/financeiro", "/financeiro/despesa", Luz("Conta de luz"))).StatusCode);
        Assert.Contains(Pergunta, await TextoAsync(await admin.EnviarAsync("/financeiro", "/financeiro/despesa", Luz("conta luz"))));
        Assert.Equal(1, await oficina.ComBancoAsync(db => db.Despesas.CountAsync(d => d.Valor == 77.77m)));
    }
}
