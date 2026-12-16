using System.Net;
using Microsoft.EntityFrameworkCore;

namespace ShiftTech.Tests;

public class CatalogoVeiculosTests
{
    [Fact]
    public void Nao_tem_modelo_repetido() =>
        Assert.Equal(CatalogoVeiculos.Todos.Count,
            CatalogoVeiculos.Todos.DistinctBy(c => (CatalogoVeiculos.Chave(c.Marca), CatalogoVeiculos.Chave(c.Modelo))).Count());

    [Theory]
    [InlineData("vw", "gol", "Volkswagen", "Gol")]
    [InlineData(" HONDA ", "hrv", "Honda", "HR-V")]
    [InlineData("citroen", "c4 cactus", "Citroën", "C4 Cactus")]
    [InlineData("Fiat", "Elba", "Fiat", "Elba")]
    [InlineData("Gurgel", "BR-800", "Gurgel", "BR-800")]
    public void Usa_a_grafia_da_lista_e_aceita_o_que_esta_fora(string marca, string modelo, string marcaCerta, string modeloCerto) =>
        Assert.Equal(new MarcaModelo(marcaCerta, modeloCerto), CatalogoVeiculos.Ajustar(marca, modelo, CatalogoVeiculos.Todos));
}

public class VeiculosTests(Oficina oficina) : IClassFixture<Oficina>
{
    private static (string, string)[] Carro(string placa, string marca = "Fiat", string modelo = "Uno", int id = 0, int dono = 1) =>
        [("Id", id.ToString()), ("ClienteId", dono.ToString()), ("Placa", placa), ("Marca", marca), ("Modelo", modelo), ("Ano", "2015")];

    [Theory]
    [InlineData("DLP-4821")]
    [InlineData("dlp4821")]
    [InlineData("DLP4I21")] // a mesma placa depois da troca para o padrão Mercosul
    public async Task Mesmo_carro_nao_e_cadastrado_duas_vezes(string placa)
    {
        var atendente = await oficina.EntrarAsync(Perfil.Atendente);
        var antes = await oficina.ComBancoAsync(db => db.Veiculos.CountAsync());
        var resposta = await atendente.EnviarAsync("/veiculos/novo", "/veiculos/salvar", Carro(placa, dono: 2));

        var html = WebUtility.HtmlDecode(await resposta.Content.ReadAsStringAsync());
        Assert.Contains("Este carro já está cadastrado: Fiat Uno, placa DLP-4821", html);
        Assert.Contains("/veiculos/detalhes/", html, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(antes, await oficina.ComBancoAsync(db => db.Veiculos.CountAsync()));
    }

    [Fact]
    public async Task O_banco_recusa_o_repetido_mesmo_sem_passar_pela_tela()
    {
        await Assert.ThrowsAsync<DbUpdateException>(() => oficina.ComBancoAsync(db =>
        {
            db.Veiculos.Add(new Veiculo { ClienteId = 1, Placa = "DLP4I21", Marca = "Fiat", Modelo = "Uno", Ano = 2012 });
            return db.SaveChangesAsync();
        }));
    }

    [Fact]
    public async Task Carro_que_trocou_de_placa_continua_com_o_mesmo_cadastro()
    {
        var atendente = await oficina.EntrarAsync(Perfil.Atendente);
        await atendente.EnviarAsync("/veiculos/novo", "/veiculos/salvar", Carro("XYZ1234", "vw", "gol"));
        var carro = await oficina.ComBancoAsync(db => db.Veiculos.AsNoTracking().SingleAsync(v => v.Placa == "XYZ1234"));
        Assert.Equal(("Volkswagen", "Gol"), (carro.Marca, carro.Modelo));

        await atendente.EnviarAsync($"/veiculos/editar/{carro.Id}", "/veiculos/salvar", Carro("XYZ1C34", "Volkswagen", "Gol", carro.Id));
        Assert.Equal("XYZ1C34", await oficina.ComBancoAsync(db => db.Veiculos.Where(v => v.Id == carro.Id).Select(v => v.Placa).SingleAsync()));
        // Procurar pela placa antiga ainda acha o carro.
        Assert.Contains($"/detalhes/{carro.Id}\"", await atendente.GetStringAsync("/veiculos?busca=XYZ-1234"), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Modelos_iguais_com_placas_diferentes_sao_carros_diferentes_e_o_novo_modelo_entra_na_lista()
    {
        var atendente = await oficina.EntrarAsync(Perfil.Atendente);
        foreach (var placa in new[] { "QQQ1A11", "QQQ1A12" })
            Assert.Equal(HttpStatusCode.Redirect, (await atendente.EnviarAsync("/veiculos/novo", "/veiculos/salvar", Carro(placa, "Gurgel", "BR-800"))).StatusCode);

        var html = WebUtility.HtmlDecode(await atendente.GetStringAsync("/veiculos/novo"));
        Assert.Contains("<option value=\"BR-800\" data-marca=\"Gurgel\">", html);
        Assert.Contains("<option value=\"Corolla\" data-marca=\"Toyota\">", html);
    }
}
