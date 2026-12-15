namespace ShiftTech.Core;

public enum StatusOrdem
{
    Aberta,
    AguardandoAprovacao,
    EmAndamento,
    AguardandoPecas,
    Concluida,
    Entregue,
    Cancelada
}

public static class StatusOrdemRegras
{
    private static readonly Dictionary<StatusOrdem, StatusOrdem[]> Proximos = new()
    {
        [StatusOrdem.Aberta] = [StatusOrdem.AguardandoAprovacao, StatusOrdem.EmAndamento, StatusOrdem.Cancelada],
        [StatusOrdem.AguardandoAprovacao] = [StatusOrdem.EmAndamento, StatusOrdem.AguardandoPecas, StatusOrdem.Cancelada],
        [StatusOrdem.EmAndamento] = [StatusOrdem.Concluida, StatusOrdem.AguardandoPecas, StatusOrdem.AguardandoAprovacao, StatusOrdem.Cancelada],
        [StatusOrdem.AguardandoPecas] = [StatusOrdem.EmAndamento, StatusOrdem.Cancelada],
        [StatusOrdem.Concluida] = [StatusOrdem.Entregue, StatusOrdem.EmAndamento],
        [StatusOrdem.Entregue] = [],
        [StatusOrdem.Cancelada] = []
    };

    /// <summary>Etapas em que o veículo ainda está na oficina, na ordem do atendimento.</summary>
    public static readonly StatusOrdem[] NoPatio =
    [
        StatusOrdem.Aberta, StatusOrdem.AguardandoAprovacao, StatusOrdem.EmAndamento,
        StatusOrdem.AguardandoPecas, StatusOrdem.Concluida
    ];

    public static IReadOnlyList<StatusOrdem> ProximosPassos(this StatusOrdem status) => Proximos[status];

    public static string Nome(this StatusOrdem status) => status switch
    {
        StatusOrdem.Aberta => "Aberta",
        StatusOrdem.AguardandoAprovacao => "Aguardando aprovação",
        StatusOrdem.EmAndamento => "Em andamento",
        StatusOrdem.AguardandoPecas => "Aguardando peças",
        StatusOrdem.Concluida => "Concluída",
        StatusOrdem.Entregue => "Entregue",
        StatusOrdem.Cancelada => "Cancelada",
        _ => status.ToString()
    };
}
