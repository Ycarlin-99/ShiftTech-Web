using Microsoft.AspNetCore.Mvc;

namespace ShiftTech.Web.Infra;

/// <summary>Um cadastro que já existe e parece ser o mesmo que está sendo salvo.</summary>
public record Parecido(string Texto, string? Endereco = null)
{
    /// <summary>
    /// O que a pessoa confirmou. Se ela mudar o formulário e aparecer outro parecido,
    /// a confirmação antiga não vale mais.
    /// </summary>
    public static string Assinatura(IEnumerable<Parecido> parecidos) => string.Join(" | ", parecidos.Select(p => p.Texto));
}

public static class ParecidoExtensoes
{
    /// <summary>Guarda os parecidos para a página mostrar. Devolve falso se não há nenhum ou se a pessoa já confirmou.</summary>
    public static bool PrecisaConfirmar(this Controller controller, IReadOnlyList<Parecido> parecidos, string? ciente, string nome = "Parecidos")
    {
        if (parecidos.Count == 0 || ciente == Parecido.Assinatura(parecidos))
            return false;
        controller.ViewData[nome] = parecidos;
        return true;
    }
}
