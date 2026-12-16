using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ShiftTech.Core;
using ShiftTech.Web.Infra;

namespace ShiftTech.Web.Dados;

/// <summary>
/// Como o sistema está rodando. "Demonstracao" cria dados fictícios em um banco vazio.
/// "DemonstracaoPublica" é para a internet: também restaura os dados e protege as contas dos botões.
/// </summary>
public class ModoDemonstracao(IConfiguration configuracao)
{
    public bool Publica { get; } = configuracao.GetValue<bool>("DemonstracaoPublica");
    public bool Ativa { get; } = configuracao.GetValue<bool>("Demonstracao") || configuracao.GetValue<bool>("DemonstracaoPublica");

    /// <summary>Contas que todos os visitantes usam: se um deles as mudasse, os outros não entrariam.</summary>
    public bool Protege(string email) => Publica && Demonstracao.Contas.Any(c => c.Email == email);
}

public class RestauradorDemonstracao(
    IServiceScopeFactory escopos, IPasswordHasher<Usuario> hasher, Relogio relogio, ModoDemonstracao modo,
    ILogger<RestauradorDemonstracao> log) : BackgroundService
{
    private const int HoraDaRestauracao = 4;

    // Das que apontam para as que são apontadas, por causa das chaves estrangeiras.
    private static readonly string[] Tabelas =
    [
        "MovimentoEstoque", "Compra", "OrdemServicoHistorico", "OrdemServicoItem", "OrdemServico",
        "Veiculo", "Cliente", "Peca", "Despesa", "Usuario",
        "MotorCarro", "VersaoCarro", "ModeloCarro"
    ];

    /// <summary>Apaga tudo e recria os dados fictícios. Recusa um banco que não seja de demonstração.</summary>
    public async Task RestaurarAsync(CancellationToken cancelar = default)
    {
        if (!modo.Publica)
            throw new InvalidOperationException("A restauração só existe na demonstração pública.");

        await using var escopo = escopos.CreateAsyncScope();
        var db = escopo.ServiceProvider.GetRequiredService<OficinaDb>();
        await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transacao = await db.Database.BeginTransactionAsync(cancelar);

            var conta = Demonstracao.Contas[0].Email;
            var temDados = await db.Usuarios.AnyAsync(cancelar) || await db.Clientes.AnyAsync(cancelar);
            if (temDados && !await db.Usuarios.AnyAsync(u => u.Email == conta, cancelar))
                throw new InvalidOperationException(
                    "Este banco não é de demonstração, então nada foi apagado. Desligue DemonstracaoPublica ou use outro banco.");

            foreach (var tabela in Tabelas)
            {
                // Os nomes vêm só da lista acima. A numeração volta ao 1 se a tabela já foi usada.
                var sql = $"""
                    DELETE FROM [{tabela}];
                    IF EXISTS (SELECT 1 FROM sys.identity_columns WHERE object_id = OBJECT_ID('{tabela}') AND last_value IS NOT NULL)
                        DBCC CHECKIDENT ('{tabela}', RESEED, 0) WITH NO_INFOMSGS;
                    """;
                await db.Database.ExecuteSqlRawAsync(sql, cancelar);
            }
            await Demonstracao.CriarAsync(db, hasher, relogio);
            await ListaDeCarros.CriarAsync(db);
            await transacao.CommitAsync(cancelar);
        });
        log.LogInformation("Demonstração restaurada.");
    }

    /// <summary>A partida do sistema já restaura. Aqui, repete todo dia de madrugada enquanto ele ficar ligado.</summary>
    protected override async Task ExecuteAsync(CancellationToken parar)
    {
        while (modo.Publica && !parar.IsCancellationRequested)
        {
            var agora = relogio.Agora;
            var proxima = agora.Date.AddHours(HoraDaRestauracao);
            if (proxima <= agora)
                proxima = proxima.AddDays(1);
            await Task.Delay(proxima - agora, parar);
            try
            {
                await RestaurarAsync(parar);
            }
            catch (Exception erro) when (erro is not OperationCanceledException)
            {
                log.LogError(erro, "Não foi possível restaurar a demonstração. Nova tentativa amanhã.");
            }
        }
    }
}
