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

    [Fact]
    public void Motores_e_versoes_sao_de_modelos_que_existem_na_lista()
    {
        Assert.Empty(CatalogoMotores.Modelos.Except(CatalogoVeiculos.Todos));
        Assert.Empty(CatalogoVersoes.Modelos.Except(CatalogoVeiculos.Todos));
    }

    [Fact]
    public void Motores_cabem_no_banco_e_nao_repetem_nome_no_mesmo_modelo()
    {
        foreach (var carro in CatalogoMotores.Modelos)
        {
            var motores = CatalogoMotores.De(carro.Marca, carro.Modelo);
            Assert.True(motores.DistinctBy(m => CatalogoVeiculos.Chave(m.Nome)).Count() == motores.Count, $"{carro}: nome de motor repetido");
            Assert.All(motores, m =>
            {
                Assert.InRange(m.Nome.Length, 1, 30);
                Assert.InRange(m.Codigo.Length, 1, 20);
                Assert.True(m.Combustivel is null || ShiftTech.Web.Models.VeiculoForm.Combustiveis.Contains(m.Combustivel));
            });
        }
        Assert.All(CatalogoVersoes.Modelos, c => Assert.All(CatalogoVersoes.De(c.Marca, c.Modelo), v => Assert.InRange(v.Length, 1, 60)));
    }

    [Theory]
    [InlineData("Volkswagen", "Golf", "2.0 TSI", "EA888")]
    [InlineData("Volkswagen", "Polo", "1.0 tsi", "EA211")]
    [InlineData("Fiat", "Argo", "1.0 Firefly", "Firefly")]
    [InlineData("Fiat", "Argo", "9.9", null)]
    [InlineData("Gurgel", "BR-800", "0.8", null)]
    public void Motor_do_modelo_traz_a_familia(string marca, string modelo, string motor, string? codigo) =>
        Assert.Equal(codigo, CatalogoMotores.Procurar(marca, modelo, motor)?.Codigo);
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

    [Fact]
    public async Task Opcoes_seguem_o_modelo_e_o_motor_aparece_para_o_mecanico()
    {
        var atendente = await oficina.EntrarAsync(Perfil.Atendente);
        var golf = WebUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Unescape(await atendente.GetStringAsync("/veiculos/opcoes?marca=vw&modelo=golf")));
        Assert.Contains("EA888", golf);
        Assert.Contains("\"GTI\"", golf);
        Assert.DoesNotContain("Firefly", golf);

        // Sem informar o código, o sistema completa pela lista.
        (string, string)[] extra = [("Versao", "GTI"), ("Motor", "2.0 TSI"), ("Combustivel", "Gasolina")];
        var resposta = await atendente.EnviarAsync("/veiculos/novo", "/veiculos/salvar", [.. Carro("GTI2A20", "VW", "golf"), .. extra]);
        var mecanico = await oficina.EntrarAsync(Perfil.Mecanico);
        var html = WebUtility.HtmlDecode(await mecanico.GetStringAsync(resposta.Headers.Location));
        Assert.Contains("2.0 TSI (EA888)", html);
        Assert.Contains("4 cilindros, turbo", html);
        Assert.Contains("GTI2A20", await mecanico.GetStringAsync("/veiculos?busca=EA888"));
        Assert.Equal(HttpStatusCode.Redirect, (await mecanico.GetAsync("/veiculos/opcoes?marca=Fiat&modelo=Uno")).StatusCode);
    }

    [Fact]
    public async Task Versao_e_motor_digitados_passam_a_ser_oferecidos()
    {
        var atendente = await oficina.EntrarAsync(Perfil.Atendente);
        await atendente.EnviarAsync("/veiculos/novo", "/veiculos/salvar",
            [.. Carro("GUR1A88", "Gurgel", "Supermini"), ("Versao", "SL"), ("Motor", "0.8"), ("CodigoMotor", "Enertron")]);
        var opcoes = await atendente.GetStringAsync("/veiculos/opcoes?marca=gurgel&modelo=supermini");
        Assert.Contains("\"SL\"", opcoes);
        Assert.Contains("Enertron", opcoes);
    }
}
