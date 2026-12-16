namespace ShiftTech.Core;

/// <summary>Um modelo da lista usada no cadastro de veículos, com os motores e as versões em que saiu.</summary>
public class ModeloCarro
{
    private ModeloCarro() { }

    public ModeloCarro(string marca, string nome)
    {
        Marca = marca.Trim();
        Nome = nome.Trim();
        Chave = $"{CatalogoVeiculos.Chave(Marca)}|{CatalogoVeiculos.Chave(Nome)}";
        if (Chave.StartsWith('|') || Chave.EndsWith('|'))
            throw new RegraDeNegocioException("Informe a marca e o modelo.");
    }

    public int Id { get; private set; }
    public string Marca { get; private set; } = "";
    public string Nome { get; private set; } = "";

    /// <summary>Marca e modelo sem acento, espaço nem maiúscula. O banco não deixa repetir.</summary>
    public string Chave { get; private set; } = "";

    public List<MotorCarro> Motores { get; } = [];
    public List<VersaoCarro> Versoes { get; } = [];

    public string Descricao => $"{Marca} {Nome}";

    public MotorCarro? Motor(string? nome) =>
        Motores.FirstOrDefault(m => m.Chave == CatalogoVeiculos.Chave(nome ?? "")) ?? Motores.FirstOrDefault(m => Semelhanca.Iguais(m.Nome, nome));

    public VersaoCarro? Versao(string? nome) =>
        Versoes.FirstOrDefault(v => v.Chave == CatalogoVeiculos.Chave(nome ?? "")) ?? Versoes.FirstOrDefault(v => Semelhanca.Iguais(v.Nome, nome));

    /// <summary>Guarda o que foi digitado em um cadastro, para sugerir no próximo. Devolve se algo é novo.</summary>
    public bool Aprender(string? versao, string? motor, string? codigo, string? combustivel)
    {
        var novidade = false;
        if (CatalogoVeiculos.Chave(versao ?? "") != "" && Versao(versao) is null)
        {
            Versoes.Add(new VersaoCarro(versao!));
            novidade = true;
        }
        if (CatalogoVeiculos.Chave(motor ?? "") != "" && Motor(motor) is null)
        {
            Motores.Add(new MotorCarro(motor!, codigo, null, combustivel));
            novidade = true;
        }
        return novidade;
    }
}

public class MotorCarro
{
    private MotorCarro() { }

    public MotorCarro(string nome, string? codigo, string? tipo, string? combustivel) => Definir(nome, codigo, tipo, combustivel);

    public int Id { get; private set; }
    public int ModeloCarroId { get; private set; }
    public string Nome { get; private set; } = "";
    public string Chave { get; private set; } = "";

    /// <summary>Família do motor. O final do código varia por ano, então o exato é o gravado no bloco.</summary>
    public string? Codigo { get; private set; }
    public string? Tipo { get; private set; }

    /// <summary>Nulo quando o mesmo motor saiu com mais de um combustível.</summary>
    public string? Combustivel { get; private set; }

    public void Definir(string nome, string? codigo, string? tipo, string? combustivel)
    {
        Chave = CatalogoVeiculos.Chave(nome);
        if (Chave == "")
            throw new RegraDeNegocioException("Informe o motor, como 2.0 TSI.");
        Nome = nome.Trim();
        Codigo = Limpar(codigo);
        Tipo = Limpar(tipo);
        Combustivel = Limpar(combustivel);
    }

    private static string? Limpar(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
}

public class VersaoCarro
{
    private VersaoCarro() { }

    public VersaoCarro(string nome)
    {
        Nome = nome.Trim();
        Chave = CatalogoVeiculos.Chave(nome);
        if (Chave == "")
            throw new RegraDeNegocioException("Informe a versão.");
    }

    public int Id { get; private set; }
    public int ModeloCarroId { get; private set; }
    public string Nome { get; private set; } = "";
    public string Chave { get; private set; } = "";
}
