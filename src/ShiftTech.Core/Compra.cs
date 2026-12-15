namespace ShiftTech.Core;

public enum StatusCompra
{
    ParaComprar,
    Comprada,
    Recebida,
    Cancelada
}

/// <summary>
/// Caminho de uma peça até a prateleira: alguém pede, o atendimento compra e,
/// quando ela chega, entra no estoque.
/// </summary>
public class Compra
{
    public const int QuantidadeMaxima = 100_000;

    private Compra() { }

    public Compra(Peca peca, int quantidade, string? observacao, string usuario, DateTime agora)
    {
        ExigirQuantidade(quantidade);
        Peca = peca;
        PecaId = peca.Id;
        Quantidade = quantidade;
        Observacao = Limpar(observacao);
        PedidaPor = usuario;
        PedidaEm = agora;
    }

    public int Id { get; private set; }
    public int PecaId { get; private set; }
    public Peca Peca { get; private set; } = null!;
    public int Quantidade { get; private set; }
    public StatusCompra Status { get; private set; } = StatusCompra.ParaComprar;
    public string? Observacao { get; private set; }
    public string? Fornecedor { get; private set; }
    public decimal? CustoUnitario { get; private set; }

    public string PedidaPor { get; private set; } = "";
    public DateTime PedidaEm { get; private set; }
    public string? CompradaPor { get; private set; }
    public DateTime? CompradaEm { get; private set; }
    public string? RecebidaPor { get; private set; }
    public DateTime? RecebidaEm { get; private set; }

    /// <summary>Outra pessoa pediu a mesma peça antes da compra: vira um pedido só.</summary>
    public void Somar(int quantidade, string? observacao)
    {
        Exigir(StatusCompra.ParaComprar);
        ExigirQuantidade(quantidade);
        ExigirQuantidade(Quantidade + quantidade);
        Quantidade += quantidade;
        Observacao = Limpar(observacao) ?? Observacao;
    }

    public void RegistrarCompra(int quantidade, string? fornecedor, decimal? custoUnitario, string usuario, DateTime agora)
    {
        Exigir(StatusCompra.ParaComprar);
        ExigirQuantidade(quantidade);
        ExigirCusto(custoUnitario);
        Quantidade = quantidade;
        Fornecedor = Limpar(fornecedor);
        CustoUnitario = custoUnitario;
        CompradaPor = usuario;
        CompradaEm = agora;
        Status = StatusCompra.Comprada;
    }

    /// <summary>A peça chegou: entra no estoque e atualiza o custo médio.</summary>
    public void Receber(decimal? custoUnitario, string usuario, DateTime agora)
    {
        Exigir(StatusCompra.Comprada);
        ExigirCusto(custoUnitario);
        CustoUnitario ??= custoUnitario;
        Peca.DarEntrada(Quantidade, Fornecedor is null ? "Compra recebida" : $"Compra recebida, {Fornecedor}", agora, CustoUnitario);
        RecebidaPor = usuario;
        RecebidaEm = agora;
        Status = StatusCompra.Recebida;
    }

    public void Cancelar()
    {
        if (Status is not (StatusCompra.ParaComprar or StatusCompra.Comprada))
            throw new RegraDeNegocioException("Esta compra já foi encerrada.");
        Status = StatusCompra.Cancelada;
    }

    private void Exigir(StatusCompra esperado)
    {
        if (Status != esperado)
            throw new RegraDeNegocioException("Esta compra já mudou de etapa. Confira a lista.");
    }

    private static void ExigirQuantidade(int quantidade)
    {
        if (quantidade is <= 0 or > QuantidadeMaxima)
            throw new RegraDeNegocioException("A quantidade deve ficar entre 1 e 100.000.");
    }

    private static void ExigirCusto(decimal? custo)
    {
        if (custo is < 0 or > 999_999)
            throw new RegraDeNegocioException("O custo deve ficar entre 0 e 999.999 por unidade.");
    }

    private static string? Limpar(string? texto)
    {
        texto = texto?.Trim();
        return string.IsNullOrEmpty(texto) ? null : texto.Length > 95 ? texto[..95] : texto;
    }
}
