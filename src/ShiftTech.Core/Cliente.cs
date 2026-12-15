namespace ShiftTech.Core;

public class Cliente
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public string Documento { get; set; } = "";
    public string Telefone { get; set; } = "";
    public string? Email { get; set; }
    public string? Cep { get; set; }
    public string? Endereco { get; set; }
    public string? Cidade { get; set; }
    public string? Uf { get; set; }
    public DateTime CriadoEm { get; set; }

    public List<Veiculo> Veiculos { get; } = [];
}
