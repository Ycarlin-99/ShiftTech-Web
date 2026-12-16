namespace ShiftTech.Core;

public class Veiculo
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    public Cliente Cliente { get; set; } = null!;
    public string Placa { get; set; } = "";

    /// <summary>A placa no padrão Mercosul, calculada pelo banco. É ela que não pode se repetir.</summary>
    public string PlacaMercosul { get; private set; } = "";
    public string Marca { get; set; } = "";
    public string Modelo { get; set; } = "";
    public string? Versao { get; set; }
    public int Ano { get; set; }
    public string? Cor { get; set; }
    public string? Motor { get; set; }

    /// <summary>Família do motor, como EA888 ou Firefly.</summary>
    public string? CodigoMotor { get; set; }
    public string? Combustivel { get; set; }

    public List<OrdemServico> Ordens { get; } = [];

    public string Descricao => $"{Marca} {Modelo}";

    public string? MotorCompleto =>
        Motor is null ? CodigoMotor
        : CodigoMotor is null || Motor.Contains(CodigoMotor, StringComparison.OrdinalIgnoreCase) ? Motor
        : $"{Motor} ({CodigoMotor})";
}
