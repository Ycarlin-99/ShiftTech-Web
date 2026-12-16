using System.Security.Cryptography;

namespace ShiftTech.Core;

/// <summary>
/// Ordem de serviço. Itens, estoque e status só mudam pelos métodos daqui,
/// para que nenhuma tela consiga pular uma regra.
/// </summary>
public class OrdemServico
{
    private readonly List<ItemOrdem> _itens = [];
    private readonly List<HistoricoOrdem> _historico = [];

    private OrdemServico() { }

    public OrdemServico(Veiculo veiculo, string problema, DateOnly? previsao, int? responsavelId, string usuario, DateTime agora)
    {
        if (string.IsNullOrWhiteSpace(problema))
            throw new RegraDeNegocioException("Descreva o problema relatado pelo cliente.");
        ExigirPrevisaoValida(previsao, agora);

        Veiculo = veiculo;
        VeiculoId = veiculo.Id;
        // O cliente vem sempre do veículo. Fica gravado na OS para o histórico
        // continuar certo caso o carro seja vendido depois.
        ClienteId = veiculo.ClienteId;
        Cliente = veiculo.Cliente;
        Problema = problema.Trim();
        Previsao = previsao;
        ResponsavelId = responsavelId;
        AbertaEm = agora;
        CodigoAcompanhamento = RandomNumberGenerator.GetHexString(24, lowercase: true);
        _historico.Add(new HistoricoOrdem(null, StatusOrdem.Aberta, usuario, agora));
    }

    public int Id { get; private set; }
    public int ClienteId { get; private set; }
    public Cliente Cliente { get; private set; } = null!;
    public int VeiculoId { get; private set; }
    public Veiculo Veiculo { get; private set; } = null!;
    public int? ResponsavelId { get; private set; }
    public Usuario? Responsavel { get; private set; }

    public StatusOrdem Status { get; private set; } = StatusOrdem.Aberta;
    public DateTime AbertaEm { get; private set; }
    public DateOnly? Previsao { get; private set; }
    public DateTime? ConcluidaEm { get; private set; }
    public DateTime? EntregueEm { get; private set; }

    public string Problema { get; private set; } = "";
    public string? Diagnostico { get; private set; }
    public string? Observacoes { get; private set; }
    public decimal MaoDeObra { get; private set; }

    /// <summary>Código aleatório do link que o cliente usa para acompanhar o serviço.</summary>
    public string CodigoAcompanhamento { get; private set; } = "";

    /// <summary>Versão da linha no banco: avisa quando outra pessoa salvou a OS antes.</summary>
    public byte[] Versao { get; private set; } = [];

    public IReadOnlyCollection<ItemOrdem> Itens => _itens;
    public IReadOnlyCollection<HistoricoOrdem> Historico => _historico;

    public decimal Total => MaoDeObra + _itens.Sum(i => i.Subtotal);
    public decimal CustoPecas => _itens.Sum(i => i.Quantidade * (i.CustoUnitario ?? 0));
    public bool TemPecaSemCusto => _itens.Any(i => i.Tipo == TipoItem.Peca && i.CustoUnitario is null);

    public bool PodeEditar => Status is not (StatusOrdem.Concluida or StatusOrdem.Entregue or StatusOrdem.Cancelada);

    public bool EstaAtrasada(DateTime agora) =>
        PodeEditar && Previsao is { } previsao && previsao < DateOnly.FromDateTime(agora);

    public void AtualizarDetalhes(string? diagnostico, string? observacoes, decimal maoDeObra, DateOnly? previsao, int? responsavelId, DateTime agora)
    {
        ExigirEditavel();
        if (maoDeObra < 0)
            throw new RegraDeNegocioException("A mão de obra não pode ser negativa.");
        if (previsao != Previsao)
            ExigirPrevisaoValida(previsao, agora);

        Diagnostico = Limpar(diagnostico);
        Observacoes = Limpar(observacoes);
        MaoDeObra = maoDeObra;
        Previsao = previsao;
        ResponsavelId = responsavelId;
    }

    public void AdicionarPeca(Peca peca, int quantidade, DateTime agora)
    {
        ExigirEditavel();
        peca.Retirar(quantidade, this, agora);

        // Preço e custo são copiados: reajustar o catálogo não muda orçamentos nem lucros já apurados.
        var igual = _itens.FirstOrDefault(i => i.Tipo == TipoItem.Peca && i.PecaId == peca.Id && i.Peca == peca
            && i.ValorUnitario == peca.Preco && i.CustoUnitario == peca.Custo);
        if (igual is not null)
            igual.Somar(quantidade);
        else
            _itens.Add(ItemOrdem.DePeca(peca, quantidade));
    }

    /// <summary>Sem valor, o serviço fica pendente até alguém com acesso aos preços definir quanto custa.</summary>
    public void AdicionarServico(string descricao, decimal? valor)
    {
        ExigirEditavel();
        if (string.IsNullOrWhiteSpace(descricao))
            throw new RegraDeNegocioException("Descreva o serviço.");
        if (valor < 0)
            throw new RegraDeNegocioException("O valor do serviço não pode ser negativo.");
        _itens.Add(ItemOrdem.DeServico(descricao.Trim(), valor));
    }

    public void DefinirValorDoServico(int itemId, decimal valor)
    {
        ExigirPrecoAberto();
        if (valor < 0)
            throw new RegraDeNegocioException("O valor do serviço não pode ser negativo.");
        var item = _itens.FirstOrDefault(i => i.Id == itemId && i.ValorPendente)
            ?? throw new RegraDeNegocioException("Este serviço não está mais esperando um valor.");
        item.DefinirValor(valor);
    }

    /// <summary>Muda só a mão de obra. Na OS já concluída, a mudança fica no histórico.</summary>
    public void DefinirMaoDeObra(decimal valor, string usuario, DateTime agora)
    {
        ExigirPrecoAberto();
        if (valor < 0)
            throw new RegraDeNegocioException("A mão de obra não pode ser negativa.");
        if (valor == MaoDeObra)
            return;
        MaoDeObra = valor;
        if (Status == StatusOrdem.Concluida)
            _historico.Add(new HistoricoOrdem(Status, Status, usuario, agora, "Mudou a mão de obra", valor));
    }

    /// <summary>Quem não vê valores não tira da conta um serviço que já tem preço.</summary>
    public void RemoverItem(int itemId, bool veValores, string usuario, DateTime agora)
    {
        ExigirEditavel();
        var item = _itens.FirstOrDefault(i => i.Id == itemId)
            ?? throw new RegraDeNegocioException("Este item não está mais na ordem de serviço.");
        if (!veValores && !item.PodeRemoverSemVerValores)
            throw new RegraDeNegocioException("Este serviço já tem preço. Peça ao atendimento para remover.");
        DevolverAoEstoque(item, "Retirada da ordem de serviço", agora);
        _itens.Remove(item);
        var quantidade = item.Quantidade > 1 ? $"{item.Quantidade} x " : "";
        _historico.Add(new HistoricoOrdem(Status, Status, usuario, agora,
            $"Removeu {quantidade}{item.Descricao}", item.ValorPendente ? null : item.Subtotal));
    }

    public void AlterarStatus(StatusOrdem novo, string usuario, DateTime agora)
    {
        if (!Status.ProximosPassos().Contains(novo))
            throw new RegraDeNegocioException($"Uma OS {Status.Nome().ToLower()} não pode passar para {novo.Nome().ToLower()}.");

        if (novo == StatusOrdem.Concluida && string.IsNullOrWhiteSpace(Diagnostico))
            throw new RegraDeNegocioException("Preencha o diagnóstico antes de concluir a OS.");

        if (novo == StatusOrdem.Entregue && _itens.Any(i => i.ValorPendente))
            throw new RegraDeNegocioException("Há serviço sem valor definido. Informe o valor antes de entregar o veículo.");

        if (novo == StatusOrdem.Cancelada)
            foreach (var item in _itens)
                DevolverAoEstoque(item, "Ordem de serviço cancelada", agora);

        ConcluidaEm = novo switch
        {
            StatusOrdem.Concluida => agora,
            StatusOrdem.Entregue => ConcluidaEm,
            _ => null
        };
        if (novo == StatusOrdem.Entregue)
            EntregueEm = agora;

        _historico.Add(new HistoricoOrdem(Status, novo, usuario, agora));
        Status = novo;
    }

    private void DevolverAoEstoque(ItemOrdem item, string motivo, DateTime agora)
    {
        if (item.Tipo != TipoItem.Peca)
            return;
        var peca = item.Peca ?? throw new InvalidOperationException("Carregue as peças dos itens antes de alterar a OS.");
        peca.Devolver(item.Quantidade, this, motivo, agora);
    }

    private void ExigirEditavel()
    {
        if (!PodeEditar)
            throw new RegraDeNegocioException($"A OS está {Status.Nome().ToLower()} e não pode ser alterada.");
    }

    /// <summary>O preço fecha só na entrega: o mecânico conclui e o atendimento acerta os valores.</summary>
    private void ExigirPrecoAberto()
    {
        if (Status != StatusOrdem.Concluida)
            ExigirEditavel();
    }

    private static void ExigirPrevisaoValida(DateOnly? previsao, DateTime agora)
    {
        if (previsao < DateOnly.FromDateTime(agora))
            throw new RegraDeNegocioException("A previsão de entrega não pode estar no passado.");
    }

    private static string? Limpar(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
}

public enum TipoItem
{
    Peca,
    Servico
}

public class ItemOrdem
{
    private ItemOrdem() { }

    public int Id { get; private set; }
    public int OrdemServicoId { get; private set; }
    public TipoItem Tipo { get; private set; }
    public int? PecaId { get; private set; }
    public Peca? Peca { get; private set; }
    public string Descricao { get; private set; } = "";
    public int Quantidade { get; private set; }
    public decimal ValorUnitario { get; private set; }

    /// <summary>Serviço lançado por quem não vê preços, à espera do valor.</summary>
    public bool ValorPendente { get; private set; }

    /// <summary>Custo da peça no momento do uso. Nulo em serviços e em peças sem custo informado.</summary>
    public decimal? CustoUnitario { get; private set; }

    public decimal Subtotal => Quantidade * ValorUnitario;

    /// <summary>Peças voltam ao estoque e deixam rastro lá. Serviço com preço já é parte da conta.</summary>
    public bool PodeRemoverSemVerValores => Tipo == TipoItem.Peca || ValorPendente;

    internal static ItemOrdem DePeca(Peca peca, int quantidade) => new()
    {
        Tipo = TipoItem.Peca,
        PecaId = peca.Id,
        Peca = peca,
        Descricao = peca.Nome,
        Quantidade = quantidade,
        ValorUnitario = peca.Preco,
        CustoUnitario = peca.Custo
    };

    internal static ItemOrdem DeServico(string descricao, decimal? valor) => new()
    {
        Tipo = TipoItem.Servico,
        Descricao = descricao,
        Quantidade = 1,
        ValorUnitario = valor ?? 0,
        ValorPendente = valor is null
    };

    internal void Somar(int quantidade) => Quantidade += quantidade;

    internal void DefinirValor(decimal valor)
    {
        ValorUnitario = valor;
        ValorPendente = false;
    }
}

public class HistoricoOrdem
{
    private HistoricoOrdem() { }

    internal HistoricoOrdem(StatusOrdem? anterior, StatusOrdem novo, string usuario, DateTime data, string? descricao = null, decimal? valor = null)
    {
        Descricao = descricao;
        Valor = valor;
        StatusAnterior = anterior;
        StatusNovo = novo;
        Usuario = usuario;
        Data = data;
    }

    public int Id { get; private set; }
    public int OrdemServicoId { get; private set; }
    public StatusOrdem? StatusAnterior { get; private set; }
    public StatusOrdem StatusNovo { get; private set; }

    /// <summary>Preenchida quando a etapa não mudou, como na remoção de um item. É interna: o cliente não vê.</summary>
    public string? Descricao { get; private set; }
    public decimal? Valor { get; private set; }
    public string Usuario { get; private set; } = "";
    public DateTime Data { get; private set; }
}
