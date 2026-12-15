namespace ShiftTech.Core;

public class Peca
{
    private readonly List<MovimentoEstoque> _movimentos = [];

    public int Id { get; private set; }
    public string Codigo { get; set; } = "";
    public string Nome { get; set; } = "";
    public decimal Preco { get; set; }

    /// <summary>Quanto a oficina paga, em média, por unidade. Nulo enquanto ninguém informou.</summary>
    public decimal? Custo { get; set; }

    public int EstoqueMinimo { get; set; }
    public int Estoque { get; private set; }

    /// <summary>Versão da linha no banco: impede que duas pessoas baixem a mesma última peça.</summary>
    public byte[] Versao { get; private set; } = [];

    public IReadOnlyCollection<MovimentoEstoque> Movimentos => _movimentos;

    public bool EstoqueBaixo => Estoque <= EstoqueMinimo;

    /// <summary>Com o custo da compra, recalcula o custo médio. Sem ele, o custo atual continua valendo.</summary>
    public void DarEntrada(int quantidade, string motivo, DateTime agora, decimal? custoUnitario = null)
    {
        ExigirPositiva(quantidade);
        if (custoUnitario < 0)
            throw new RegraDeNegocioException("O custo não pode ser negativo.");
        if (custoUnitario is { } novo)
            Custo = Custo is { } atual
                ? Math.Round((Estoque * atual + quantidade * novo) / (Estoque + quantidade), 2, MidpointRounding.AwayFromZero)
                : novo;
        Movimentar(quantidade, motivo, agora, null);
    }

    internal void Retirar(int quantidade, OrdemServico ordem, DateTime agora)
    {
        ExigirPositiva(quantidade);
        if (quantidade > Estoque)
            throw new RegraDeNegocioException(
                $"Estoque insuficiente de {Nome}: pedido {quantidade}, disponível {Estoque}.");
        Movimentar(-quantidade, "Usada em ordem de serviço", agora, ordem);
    }

    internal void Devolver(int quantidade, OrdemServico ordem, string motivo, DateTime agora) =>
        Movimentar(quantidade, motivo, agora, ordem);

    private void Movimentar(int quantidade, string motivo, DateTime agora, OrdemServico? ordem)
    {
        Estoque += quantidade;
        _movimentos.Add(new MovimentoEstoque
        {
            Quantidade = quantidade,
            Motivo = motivo,
            Data = agora,
            OrdemServico = ordem
        });
    }

    private static void ExigirPositiva(int quantidade)
    {
        if (quantidade <= 0)
            throw new RegraDeNegocioException("A quantidade deve ser maior que zero.");
    }
}

/// <summary>Entrada (positiva) ou saída (negativa) de uma peça.</summary>
public class MovimentoEstoque
{
    public int Id { get; init; }
    public int PecaId { get; init; }
    public int Quantidade { get; init; }
    public string Motivo { get; init; } = "";
    public DateTime Data { get; init; }
    public int? OrdemServicoId { get; init; }
    public OrdemServico? OrdemServico { get; init; }
}
