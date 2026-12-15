using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ShiftTech.Web.Dados;

namespace ShiftTech.Tests;

/// <summary>O sistema como fica na internet: ambiente de produção e contas abertas a qualquer visitante.</summary>
public class OficinaPublica : Oficina
{
    protected override void Configurar(IWebHostBuilder builder) =>
        builder.UseEnvironment("Production").UseSetting("DemonstracaoPublica", "true").UseSetting("https_port", "443");

    protected override string Endereco => "https://localhost";
}

public class DemonstracaoPublicaTests(OficinaPublica oficina) : IClassFixture<OficinaPublica>
{
    private Task<Usuario> ContaAsync(Perfil perfil)
    {
        var email = Demonstracao.Contas.Single(c => c.Perfil == perfil).Email;
        return oficina.ComBancoAsync(db => db.Usuarios.AsNoTracking().SingleAsync(u => u.Email == email));
    }

    [Fact]
    public async Task Visitante_nao_muda_as_contas_dos_botoes()
    {
        var admin = await oficina.EntrarAsync(Perfil.Administrador);
        var alvo = await ContaAsync(Perfil.Mecanico);
        await admin.EnviarAsync($"/usuarios/editar/{alvo.Id}", "/usuarios/salvar",
            ("Id", alvo.Id.ToString()), ("Nome", "Invasor"), ("Email", alvo.Email), ("Perfil", "Mecanico"), ("Ativo", "false"), ("Senha", "outra-senha-longa"));
        await admin.EnviarAsync("/conta/senha", "/conta/senha",
            ("Atual", Demonstracao.Senha), ("Nova", "outra-senha-longa"), ("Confirmacao", "outra-senha-longa"));

        var depois = await ContaAsync(Perfil.Mecanico);
        Assert.Equal((alvo.Nome, alvo.Ativo, alvo.SenhaHash), (depois.Nome, depois.Ativo, depois.SenhaHash));
        await oficina.EntrarAsync(Perfil.Administrador); // a senha continua valendo
    }

    [Fact]
    public async Task Errar_a_senha_nao_bloqueia_a_conta_para_os_outros()
    {
        var conta = await ContaAsync(Perfil.Atendente);
        var cliente = oficina.Visitante();
        for (var i = 0; i < 6; i++)
            await cliente.EnviarAsync("/conta/entrar", "/conta/entrar", ("Email", conta.Email), ("Senha", "errada"));
        await oficina.EntrarAsync(Perfil.Atendente);
    }

    [Fact]
    public async Task Avisa_que_os_dados_sao_ficticios()
    {
        var admin = await oficina.EntrarAsync(Perfil.Administrador);
        foreach (var pagina in new[] { "/", "/conta/entrar" })
            Assert.Contains("Não digite dados reais", WebUtility.HtmlDecode(await (pagina == "/" ? admin : oficina.Visitante()).GetStringAsync(pagina)));
    }
}

/// <summary>Em separado, porque apaga e recria os dados.</summary>
public class RestauracaoTests
{
    [Fact]
    public async Task Restaura_os_dados_e_a_numeracao()
    {
        await using var oficina = new OficinaPublica();
        var antes = await oficina.ComBancoAsync(db => db.Ordens.Select(o => o.Id).OrderBy(i => i).ToListAsync());
        await oficina.ComBancoAsync(async db =>
        {
            db.Clientes.Add(new Cliente { Nome = "Visitante", Documento = "39053344705", Telefone = "17999990000" });
            return await db.SaveChangesAsync();
        });

        await oficina.Services.GetRequiredService<RestauradorDemonstracao>().RestaurarAsync();
        Assert.False(await oficina.ComBancoAsync(db => db.Clientes.AnyAsync(c => c.Nome == "Visitante")));
        Assert.Equal(antes, await oficina.ComBancoAsync(db => db.Ordens.Select(o => o.Id).OrderBy(i => i).ToListAsync()));
        Assert.Equal(1, antes[0]);
    }

    [Fact]
    public async Task Nunca_apaga_um_banco_de_verdade()
    {
        await using var oficina = new OficinaPublica();
        await oficina.ComBancoAsync(db => db.Usuarios.Where(u => u.Perfil == Perfil.Administrador)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.Email, "dona@oficina.exemplo")));

        var restaurador = oficina.Services.GetRequiredService<RestauradorDemonstracao>();
        await Assert.ThrowsAsync<InvalidOperationException>(() => restaurador.RestaurarAsync());
        Assert.True(await oficina.ComBancoAsync(db => db.Ordens.AnyAsync()));
    }

    [Fact]
    public async Task Fora_da_demonstracao_publica_a_restauracao_e_recusada()
    {
        await using var oficina = new Oficina();
        await Assert.ThrowsAsync<InvalidOperationException>(() => oficina.Services.GetRequiredService<RestauradorDemonstracao>().RestaurarAsync());
        Assert.True(await oficina.ComBancoAsync(db => db.Ordens.AnyAsync()));
    }
}
