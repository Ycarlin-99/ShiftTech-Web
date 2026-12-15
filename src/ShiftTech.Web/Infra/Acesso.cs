using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ShiftTech.Core;
using ShiftTech.Web.Dados;

namespace ShiftTech.Web.Infra;

public static class Politicas
{
    /// <summary>Cadastros, abertura e entrega: administrador e atendente.</summary>
    public const string Atendimento = nameof(Atendimento);

    /// <summary>Contas de usuário: só administrador.</summary>
    public const string Administracao = nameof(Administracao);

    // As três abaixo são marcadas usuário por usuário, no cadastro da conta.
    public const string Valores = nameof(Permissao.VerValores);
    public const string Precos = nameof(Permissao.AlterarPrecos);
    public const string Financeiro = nameof(Permissao.VerFinanceiro);
}

/// <summary>Login, senha e bloqueio por tentativas.</summary>
public class ServicoDeAcesso(OficinaDb db, IPasswordHasher<Usuario> hasher, Relogio relogio, ModoDemonstracao modo)
{
    private const int MaximoDeFalhas = 5;
    private static readonly TimeSpan TempoDeBloqueio = TimeSpan.FromMinutes(15);
    private const string SeloClaim = "selo";

    public string GerarHash(Usuario usuario, string senha) => hasher.HashPassword(usuario, senha);

    public bool SenhaConfere(Usuario usuario, string senha) =>
        hasher.VerifyHashedPassword(usuario, usuario.SenhaHash, senha) != PasswordVerificationResult.Failed;

    /// <summary>Devolve o usuário, ou nulo em qualquer falha. Quem chama não deve revelar o motivo.</summary>
    public async Task<Usuario?> AutenticarAsync(string email, string senha)
    {
        email = email.Trim().ToLowerInvariant();
        var usuario = await db.Usuarios.SingleOrDefaultAsync(u => u.Email == email);

        if (usuario is null)
        {
            // Gasta o mesmo tempo de uma verificação real, para não revelar quais e-mails existem.
            hasher.HashPassword(new Usuario(), senha);
            return null;
        }

        var agora = relogio.Agora;
        if (usuario.BloqueadoAte > agora)
        {
            hasher.HashPassword(usuario, senha);
            return null;
        }

        if (!SenhaConfere(usuario, senha))
        {
            if (modo.Protege(usuario.Email))
                return null;
            usuario.FalhasDeLogin++;
            if (usuario.FalhasDeLogin >= MaximoDeFalhas)
            {
                usuario.BloqueadoAte = agora + TempoDeBloqueio;
                usuario.FalhasDeLogin = 0;
            }
            await db.SaveChangesAsync();
            return null;
        }

        if (!usuario.Ativo)
            return null;

        usuario.FalhasDeLogin = 0;
        usuario.BloqueadoAte = null;
        await db.SaveChangesAsync();
        return usuario;
    }

    public static ClaimsPrincipal CriarIdentidade(Usuario usuario) => new(new ClaimsIdentity(
    [
        .. PermissaoRegras.Individuais.Where(usuario.Pode).Select(p => new Claim(UsuarioExtensoes.PermissaoClaim, p.ToString())),
        new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
        new Claim(ClaimTypes.Name, usuario.Nome),
        new Claim(ClaimTypes.Role, usuario.Perfil.ToString()),
        new Claim(SeloClaim, usuario.SeloSeguranca)
    ], CookieAuthenticationDefaults.AuthenticationScheme));

    /// <summary>Encerra a sessão de quem foi desativado ou trocou de senha ou de perfil.</summary>
    public static async Task ValidarSessaoAsync(CookieValidatePrincipalContext contexto)
    {
        var db = contexto.HttpContext.RequestServices.GetRequiredService<OficinaDb>();
        var id = contexto.Principal!.IdDoUsuario();
        var selo = contexto.Principal!.FindFirstValue(SeloClaim);

        if (!await db.Usuarios.AnyAsync(u => u.Id == id && u.Ativo && u.SeloSeguranca == selo))
        {
            contexto.RejectPrincipal();
            await contexto.HttpContext.SignOutAsync();
        }
    }
}

public static class UsuarioExtensoes
{
    public const string PermissaoClaim = "permissao";

    public static int IdDoUsuario(this ClaimsPrincipal usuario) =>
        int.TryParse(usuario.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    public static string NomeDoUsuario(this ClaimsPrincipal usuario) => usuario.Identity?.Name ?? "Sistema";

    public static bool FazAtendimento(this ClaimsPrincipal usuario) =>
        usuario.IsInRole(nameof(Perfil.Administrador)) || usuario.IsInRole(nameof(Perfil.Atendente));

    public static bool Pode(this ClaimsPrincipal usuario, Permissao permissao) =>
        usuario.HasClaim(PermissaoClaim, permissao.ToString());

    public static string Nome(this Permissao permissao) => permissao switch
    {
        Permissao.VerValores => "Ver valores",
        Permissao.AlterarPrecos => "Alterar preços",
        Permissao.VerFinanceiro => "Ver financeiro",
        _ => permissao.ToString()
    };

    public static string Explicacao(this Permissao permissao) => permissao switch
    {
        Permissao.VerValores => "Preços de venda, mão de obra e total das OS.",
        Permissao.AlterarPrecos => "Cadastrar peças e mudar o preço de venda.",
        Permissao.VerFinanceiro => "Custos, despesas, total de gastos e lucro.",
        _ => ""
    };

    public static string Nome(this CategoriaDespesa categoria) => categoria switch
    {
        CategoriaDespesa.Salarios => "Salários",
        CategoriaDespesa.Contas => "Água, luz e internet",
        _ => categoria.ToString()
    };

    public static string Nome(this Perfil perfil) => perfil == Perfil.Mecanico ? "Mecânico" : perfil.ToString();
}
