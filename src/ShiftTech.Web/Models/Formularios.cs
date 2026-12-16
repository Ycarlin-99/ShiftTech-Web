using System.ComponentModel.DataAnnotations;
using ShiftTech.Core;
using ShiftTech.Web.Infra;

namespace ShiftTech.Web.Models;

// Cada formulário expõe só os campos que a tela pode alterar,
// para que ninguém mude outros dados enviando campos extras.

public class ClienteForm
{
    public int Id { get; set; }

    [Display(Name = "Nome ou razão social"), Required(ErrorMessage = "Informe o nome."), StringLength(150, ErrorMessage = "Use até {1} caracteres.")]
    public string Nome { get; set; } = "";

    [Display(Name = "CPF ou CNPJ"), Required(ErrorMessage = "Informe o CPF ou CNPJ."), DocumentoValido]
    public string Documento { get; set; } = "";

    [Display(Name = "Telefone"), Required(ErrorMessage = "Informe o telefone."), RegularExpression(@"^[\d\s()+\-]{8,20}$", ErrorMessage = "Informe um telefone com DDD, como (17) 99123-4567.")]
    public string Telefone { get; set; } = "";

    [Display(Name = "E-mail"), EmailAddress(ErrorMessage = "Informe um e-mail válido."), StringLength(150, ErrorMessage = "Use até {1} caracteres.")]
    public string? Email { get; set; }

    [Display(Name = "CEP"), RegularExpression(@"^\d{5}-?\d{3}$", ErrorMessage = "O CEP tem 8 números, como 14700-000.")]
    public string? Cep { get; set; }

    [Display(Name = "Endereço"), StringLength(200, ErrorMessage = "Use até {1} caracteres.")]
    public string? Endereco { get; set; }

    [Display(Name = "Cidade"), StringLength(100, ErrorMessage = "Use até {1} caracteres.")]
    public string? Cidade { get; set; }

    [Display(Name = "UF"), RegularExpression("^[A-Za-z]{2}$", ErrorMessage = "Use a sigla, como SP.")]
    public string? Uf { get; set; }

    public static ClienteForm De(Cliente c) => new()
    {
        Id = c.Id,
        Nome = c.Nome,
        Documento = Core.Documento.Formatar(c.Documento),
        Telefone = c.Telefone,
        Email = c.Email,
        Cep = c.Cep is { Length: 8 } cep ? $"{cep[..5]}-{cep[5..]}" : c.Cep,
        Endereco = c.Endereco,
        Cidade = c.Cidade,
        Uf = c.Uf
    };

    public void AplicarEm(Cliente c)
    {
        c.Nome = Nome.Trim();
        c.Documento = Core.Documento.Normalizar(Documento);
        c.Telefone = Telefone.Trim();
        c.Email = Email?.Trim();
        c.Cep = Cep?.Replace("-", "");
        c.Endereco = Endereco?.Trim();
        c.Cidade = Cidade?.Trim();
        c.Uf = Uf?.ToUpperInvariant();
    }
}

public class MotorForm
{
    public int Id { get; set; }

    [Display(Name = "Motor"), Required(ErrorMessage = "Informe o motor."), StringLength(30, ErrorMessage = "Use até {1} caracteres.")]
    public string Nome { get; set; } = "";

    [Display(Name = "Código"), StringLength(20, ErrorMessage = "Use até {1} caracteres.")]
    public string? Codigo { get; set; }

    [Display(Name = "Tipo"), StringLength(60, ErrorMessage = "Use até {1} caracteres.")]
    public string? Tipo { get; set; }

    [Display(Name = "Combustível"), StringLength(20, ErrorMessage = "Use até {1} caracteres.")]
    public string? Combustivel { get; set; }
}

public class VeiculoForm
{
    public static readonly string[] Combustiveis = ["Flex", "Gasolina", "Etanol", "Diesel", "Híbrido", "Elétrico", "GNV"];

    public int Id { get; set; }

    [Display(Name = "Proprietário"), Range(1, int.MaxValue, ErrorMessage = "Escolha o proprietário.")]
    public int ClienteId { get; set; }

    [Display(Name = "Placa"), Required(ErrorMessage = "Informe a placa."), PlacaValida]
    public string Placa { get; set; } = "";

    [Display(Name = "Marca"), Required(ErrorMessage = "Informe a marca."), StringLength(60, ErrorMessage = "Use até {1} caracteres.")]
    public string Marca { get; set; } = "";

    [Display(Name = "Modelo"), Required(ErrorMessage = "Informe o modelo."), StringLength(80, ErrorMessage = "Use até {1} caracteres.")]
    public string Modelo { get; set; } = "";

    [Display(Name = "Versão"), StringLength(60, ErrorMessage = "Use até {1} caracteres.")]
    public string? Versao { get; set; }

    [Display(Name = "Ano"), Required(ErrorMessage = "Informe o ano."), AnoDeVeiculo]
    public int? Ano { get; set; }

    [Display(Name = "Cor"), StringLength(30, ErrorMessage = "Use até {1} caracteres.")]
    public string? Cor { get; set; }

    [Display(Name = "Motor"), StringLength(30, ErrorMessage = "Use até {1} caracteres.")]
    public string? Motor { get; set; }

    [Display(Name = "Código do motor"), StringLength(20, ErrorMessage = "Use até {1} caracteres.")]
    public string? CodigoMotor { get; set; }

    [Display(Name = "Combustível"), StringLength(20, ErrorMessage = "Use até {1} caracteres.")]
    public string? Combustivel { get; set; }

    public static VeiculoForm De(Veiculo v) => new()
    {
        Id = v.Id,
        ClienteId = v.ClienteId,
        Placa = Core.Placa.Formatar(v.Placa),
        Marca = v.Marca,
        Modelo = v.Modelo,
        Ano = v.Ano,
        Cor = v.Cor,
        Versao = v.Versao,
        Motor = v.Motor,
        CodigoMotor = v.CodigoMotor,
        Combustivel = v.Combustivel
    };

    public void AplicarEm(Veiculo v)
    {
        v.ClienteId = ClienteId;
        v.Placa = Core.Placa.Normalizar(Placa);
        v.Marca = Marca.Trim();
        v.Modelo = Modelo.Trim();
        v.Ano = Ano!.Value;
        v.Cor = Cor?.Trim();
        v.Versao = Versao?.Trim();
        v.Motor = Motor?.Trim();
        v.CodigoMotor = CodigoMotor?.Trim();
        v.Combustivel = Combustivel;
    }
}

public class PecaForm
{
    public int Id { get; set; }

    [Display(Name = "Código"), Required(ErrorMessage = "Informe o código."), StringLength(30, ErrorMessage = "Use até {1} caracteres.")]
    public string Codigo { get; set; } = "";

    [Display(Name = "Nome"), Required(ErrorMessage = "Informe o nome da peça."), StringLength(120, ErrorMessage = "Use até {1} caracteres.")]
    public string Nome { get; set; } = "";

    [Display(Name = "Preço de venda (R$)"), Range(typeof(decimal), "0", "999999", ParseLimitsInInvariantCulture = true, ErrorMessage = "Informe um preço entre 0 e 999.999.")]
    public decimal Preco { get; set; }

    [Display(Name = "Custo por unidade (R$)"), Range(typeof(decimal), "0", "999999", ParseLimitsInInvariantCulture = true, ErrorMessage = "Informe um custo entre 0 e 999.999.")]
    public decimal? Custo { get; set; }

    [Display(Name = "Estoque mínimo"), Range(0, 100000, ErrorMessage = "Informe um número entre {1} e {2}.")]
    public int EstoqueMinimo { get; set; }

    [Display(Name = "Estoque inicial"), Range(0, 100000, ErrorMessage = "Informe um número entre {1} e {2}.")]
    public int EstoqueInicial { get; set; }
}

public class AbrirOrdemForm
{
    public int VeiculoId { get; set; }

    [Display(Name = "O que o cliente relatou"), Required(ErrorMessage = "Descreva o problema relatado."), StringLength(1000, ErrorMessage = "Use até {1} caracteres.")]
    public string Problema { get; set; } = "";

    [Display(Name = "Previsão de entrega")]
    public DateOnly? Previsao { get; set; }

    [Display(Name = "Mecânico responsável")]
    public int? ResponsavelId { get; set; }
}

public class DetalhesOrdemForm
{
    /// <summary>Versão da OS quando a página foi aberta.</summary>
    public byte[]? Versao { get; set; }

    [Display(Name = "Diagnóstico"), StringLength(1000, ErrorMessage = "Use até {1} caracteres.")]
    public string? Diagnostico { get; set; }

    [Display(Name = "Observações internas"), StringLength(1000, ErrorMessage = "Use até {1} caracteres.")]
    public string? Observacoes { get; set; }

    [Display(Name = "Mão de obra (R$)")]
    public decimal MaoDeObra { get; set; }

    [Display(Name = "Previsão de entrega")]
    public DateOnly? Previsao { get; set; }

    [Display(Name = "Mecânico responsável")]
    public int? ResponsavelId { get; set; }
}

public class DespesaForm
{
    [Display(Name = "Descrição"), Required(ErrorMessage = "Descreva a despesa."), StringLength(150, ErrorMessage = "Use até {1} caracteres.")]
    public string Descricao { get; set; } = "";

    [Display(Name = "Categoria"), EnumDataType(typeof(CategoriaDespesa), ErrorMessage = "Escolha uma categoria.")]
    public CategoriaDespesa Categoria { get; set; } = CategoriaDespesa.Contas;

    [Display(Name = "Valor (R$)"), Required(ErrorMessage = "Informe o valor."), Range(typeof(decimal), "0.01", "999999", ParseLimitsInInvariantCulture = true, ErrorMessage = "Informe um valor entre 0,01 e 999.999.")]
    public decimal? Valor { get; set; }

    [Display(Name = "Data"), Required(ErrorMessage = "Informe a data.")]
    public DateOnly? Data { get; set; }
}

public class UsuarioForm
{
    public int Id { get; set; }

    [Display(Name = "Nome"), Required(ErrorMessage = "Informe o nome."), StringLength(120, ErrorMessage = "Use até {1} caracteres.")]
    public string Nome { get; set; } = "";

    [Display(Name = "E-mail"), Required(ErrorMessage = "Informe o e-mail."), EmailAddress(ErrorMessage = "Informe um e-mail válido."), StringLength(150, ErrorMessage = "Use até {1} caracteres.")]
    public string Email { get; set; } = "";

    [Display(Name = "Perfil")]
    public Perfil Perfil { get; set; } = Perfil.Atendente;

    public List<Permissao> Permissoes { get; set; } = [];

    [Display(Name = "Conta ativa")]
    public bool Ativo { get; set; } = true;

    [Display(Name = "Senha"), DataType(DataType.Password), StringLength(100, MinimumLength = 10, ErrorMessage = "A senha deve ter pelo menos {2} caracteres.")]
    public string? Senha { get; set; }
}

public class EntrarForm
{
    [Display(Name = "E-mail"), Required(ErrorMessage = "Informe o e-mail.")]
    public string Email { get; set; } = "";

    [Display(Name = "Senha"), DataType(DataType.Password), Required(ErrorMessage = "Informe a senha.")]
    public string Senha { get; set; } = "";

    public string? Voltar { get; set; }
}

public class TrocarSenhaForm
{
    [Display(Name = "Senha atual"), DataType(DataType.Password), Required(ErrorMessage = "Informe a senha atual.")]
    public string Atual { get; set; } = "";

    [Display(Name = "Nova senha"), DataType(DataType.Password), Required(ErrorMessage = "Informe a nova senha."), StringLength(100, MinimumLength = 10, ErrorMessage = "A senha deve ter pelo menos {2} caracteres.")]
    public string Nova { get; set; } = "";

    [Display(Name = "Repita a nova senha"), DataType(DataType.Password), Compare(nameof(Nova), ErrorMessage = "As senhas não são iguais.")]
    public string Confirmacao { get; set; } = "";
}
