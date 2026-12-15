namespace ShiftTech.Core;

public class Veiculo
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    public Cliente Cliente { get; set; } = null!;
    public string Placa { get; set; } = "";
    public string Marca { get; set; } = "";
    public string Modelo { get; set; } = "";
    public int Ano { get; set; }
    public string? Cor { get; set; }
    public string? Motor { get; set; }
    public string? Combustivel { get; set; }

    public List<OrdemServico> Ordens { get; } = [];

    public string Descricao => $"{Marca} {Modelo}";
}
