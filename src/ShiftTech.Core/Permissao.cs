namespace ShiftTech.Core;

/// <summary>
/// O que cada conta pode fazer com dinheiro. É marcado usuário por usuário,
/// além do perfil. O administrador sempre tem todas.
/// </summary>
[Flags]
public enum Permissao
{
    Nenhuma = 0,

    /// <summary>Ver preços de venda e totais, e lançar valores nas OS.</summary>
    VerValores = 1,

    /// <summary>Cadastrar peças e mudar o preço de venda.</summary>
    AlterarPrecos = 2,

    /// <summary>Ver custos, gastos e lucro, e lançar despesas.</summary>
    VerFinanceiro = 4,

    Todas = VerValores | AlterarPrecos | VerFinanceiro
}

public static class PermissaoRegras
{
    public static readonly Permissao[] Individuais = [Permissao.VerValores, Permissao.AlterarPrecos, Permissao.VerFinanceiro];

    /// <summary>Sugestão ao criar a conta. O administrador pode mudar.</summary>
    public static Permissao Padrao(this Perfil perfil) => perfil switch
    {
        Perfil.Administrador => Permissao.Todas,
        Perfil.Atendente => Permissao.VerValores,
        _ => Permissao.Nenhuma
    };

    /// <summary>Quem muda preços ou vê o lucro precisa, antes, ver os valores.</summary>
    public static Permissao Completar(this Permissao permissoes)
    {
        permissoes &= Permissao.Todas;
        return permissoes == Permissao.Nenhuma ? permissoes : permissoes | Permissao.VerValores;
    }
}
