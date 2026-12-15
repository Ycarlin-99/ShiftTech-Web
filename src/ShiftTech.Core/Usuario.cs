namespace ShiftTech.Core;

public enum Perfil
{
    Administrador,
    Atendente,
    Mecanico
}

public class Usuario
{
    public int Id { get; set; }
    public string Nome { get; set; } = "";
    public string Email { get; set; } = "";
    public string SenhaHash { get; set; } = "";
    public Perfil Perfil { get; set; }
    public bool Ativo { get; set; } = true;

    /// <summary>O que foi marcado nesta conta. Para conferir um acesso, use <see cref="Pode"/>.</summary>
    public Permissao Permissoes { get; set; }

    public bool Pode(Permissao permissao) => Perfil == Perfil.Administrador || Permissoes.HasFlag(permissao);

    /// <summary>Muda quando a senha ou o acesso muda, o que encerra as sessões abertas.</summary>
    public string SeloSeguranca { get; set; } = NovoSelo();

    public int FalhasDeLogin { get; set; }
    public DateTime? BloqueadoAte { get; set; }

    public static string NovoSelo() => Guid.NewGuid().ToString("N");
}
