namespace ShiftTech.Core;

public enum CategoriaDespesa
{
    Aluguel,
    Salarios,
    Contas,
    Ferramentas,
    Impostos,
    Outros
}

/// <summary>Gasto da oficina que não é peça: aluguel, salário, energia.</summary>
public class Despesa
{
    private Despesa() { }

    public Despesa(string descricao, CategoriaDespesa categoria, decimal valor, DateOnly data, string usuario, DateOnly hoje)
    {
        if (string.IsNullOrWhiteSpace(descricao))
            throw new RegraDeNegocioException("Descreva a despesa.");
        if (valor <= 0)
            throw new RegraDeNegocioException("O valor da despesa deve ser maior que zero.");
        if (data > hoje)
            throw new RegraDeNegocioException("A data da despesa não pode estar no futuro.");

        Descricao = descricao.Trim();
        Categoria = categoria;
        Valor = valor;
        Data = data;
        Usuario = usuario;
    }

    public int Id { get; private set; }
    public string Descricao { get; private set; } = "";
    public CategoriaDespesa Categoria { get; private set; }
    public decimal Valor { get; private set; }
    public DateOnly Data { get; private set; }
    public string Usuario { get; private set; } = "";
}

/// <summary>
/// Resultado de um período. A peça vira gasto quando é usada em uma OS entregue,
/// e não quando é comprada: assim o estoque parado não aparece como prejuízo.
/// </summary>
public record Resultado(decimal Faturamento, decimal CustoPecas, decimal Despesas)
{
    public decimal Gastos => CustoPecas + Despesas;
    public decimal Lucro => Faturamento - Gastos;

    /// <summary>Parte do faturamento que sobra, de 0 a 1. Nula quando nada foi faturado.</summary>
    public decimal? Margem => Faturamento == 0 ? null : Lucro / Faturamento;

    public static Resultado operator +(Resultado a, Resultado b) =>
        new(a.Faturamento + b.Faturamento, a.CustoPecas + b.CustoPecas, a.Despesas + b.Despesas);
}
