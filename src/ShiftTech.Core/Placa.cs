using System.Text.RegularExpressions;

namespace ShiftTech.Core;

/// <summary>Placa brasileira, no padrão antigo (ABC1234) ou Mercosul (ABC1D23).</summary>
public static partial class Placa
{
    public static string Normalizar(string? texto) =>
        new((texto ?? "").Where(char.IsAsciiLetterOrDigit).Select(char.ToUpperInvariant).ToArray());

    public static bool EhValida(string? texto) => Padrao().IsMatch(Normalizar(texto));

    public static bool EhMercosul(string placa) => placa.Length == 7 && char.IsAsciiLetter(placa[4]);

    public static string Formatar(string placa) =>
        placa.Length == 7 && !EhMercosul(placa) ? $"{placa[..3]}-{placa[3..]}" : placa;

    [GeneratedRegex("^[A-Z]{3}[0-9][A-Z0-9][0-9]{2}$")]
    private static partial Regex Padrao();
}
