using ShiftTech.Core;
using ShiftTech.Web.Infra;

namespace ShiftTech.Web.Models;

public record CartaoPatio(int Id, string Placa, string Veiculo, string Cliente, string? Responsavel, StatusOrdem Status, DateOnly? Previsao, bool Atrasada);

public record PainelTela(IReadOnlyList<CartaoPatio> Cartoes, Resultado? Mes, int PecasParaComprar, DateOnly Hoje)
{
    public int Atrasadas => Cartoes.Count(c => c.Atrasada);
}

public record LinhaCliente(int Id, string Nome, string Documento, string Telefone, string? Cidade, int Veiculos);

public record ListaTela<T>(Pagina<T> Pagina, string? Busca);

public record LinhaVeiculo(int Id, string Placa, string Descricao, int Ano, string? Cor, int ClienteId, string Cliente);

public record LinhaOrdem(int Id, string Placa, string Veiculo, string Cliente, StatusOrdem Status, DateTime AbertaEm, DateOnly? Previsao, bool Atrasada, decimal Total);

public record ListaOrdensTela(Pagina<LinhaOrdem> Pagina, string? Busca, StatusOrdem? Status, bool Atrasadas);

public record ClienteTela(Cliente Cliente, IReadOnlyList<LinhaOrdem> Ordens);

public record VeiculoTela(Veiculo Veiculo, IReadOnlyList<LinhaOrdem> Ordens, string? TipoDoMotor);

public record ModeloTela(ModeloCarro Modelo, MotorForm Form);

public record EscolherVeiculoTela(string? Busca, IReadOnlyList<LinhaVeiculo> Veiculos);

public record AbrirOrdemTela(Veiculo Veiculo, AbrirOrdemForm Form, IReadOnlyList<Usuario> Mecanicos);

public record OrdemTela(OrdemServico Ordem, DetalhesOrdemForm Form, IReadOnlyList<Peca> Pecas, IReadOnlyList<Usuario> Mecanicos, bool Atrasada, bool Conflito);

public record PecaTela(Peca Peca, PecaForm Form, IReadOnlyList<MovimentoEstoque> Movimentos, int ACaminho);

public enum FiltroEstoque
{
    Todas,
    Disponiveis,
    Repor
}

public record PecasTela(Pagina<Peca> Pagina, string? Busca, FiltroEstoque Mostrar, IReadOnlyDictionary<int, int> ACaminho);

/// <summary>Peça a comprar. Sem CompraId, entrou sozinha na lista por estar no estoque mínimo.</summary>
public record ItemParaComprar(
    int? CompraId, int PecaId, string Nome, int Estoque, int Minimo, int ACaminho,
    int Quantidade, string? PedidaPor, string? Observacao);

public record CompradasTela(IReadOnlyList<Compra> ACaminho, Pagina<Compra> Recebidas);

public record LinhaResultado(int Id, string Placa, string Veiculo, DateTime EntregueEm, decimal Total, decimal CustoPecas, bool SemCusto)
{
    public decimal Lucro => Total - CustoPecas;
}

public record MesResultado(DateOnly Mes, Resultado Resultado);

public record FinanceiroTela(
    DateOnly Mes, DateOnly Hoje, IReadOnlyList<LinhaResultado> Ordens, IReadOnlyList<Despesa> Despesas,
    IReadOnlyList<MesResultado> Meses, DespesaForm Form)
{
    public Resultado Resultado => Meses.Single(m => m.Mes == Mes).Resultado;
    public Resultado Acumulado => Meses.Aggregate(new Resultado(0, 0, 0), (soma, m) => soma + m.Resultado);
}

/// <summary>O que a página pública mostra. Sem nome, telefone, documento ou placa completa.</summary>
public record AcompanharTela(int Numero, string Veiculo, string PlacaParcial, StatusOrdem Status, DateOnly? Previsao, IReadOnlyList<(StatusOrdem Status, DateTime Data)> Etapas);
