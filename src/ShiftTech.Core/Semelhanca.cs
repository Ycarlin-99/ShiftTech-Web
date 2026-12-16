using System.Text.RegularExpressions;

namespace ShiftTech.Core;

/// <summary>
/// Diz se dois cadastros são a mesma coisa escrita de outro jeito, ou só parecidos.
/// O igual é recusado. O parecido vira uma pergunta, porque pode mesmo ser outro.
/// </summary>
public static partial class Semelhanca
{
    private static readonly HashSet<string> Ligacao = ["de", "da", "do", "das", "dos", "d", "e", "para", "com", "o", "a"];

    /// <param name="frase">Em nomes de pessoas e peças, "de" e o plural não contam. Em modelos contam: "A 200" não é "200".</param>
    public static bool Iguais(string? a, string? b, bool frase = false)
    {
        var chave = CatalogoVeiculos.Chave(a ?? "");
        if (chave == "" || CatalogoVeiculos.Chave(b ?? "") == "")
            return false;
        if (chave == CatalogoVeiculos.Chave(b!))
            return true;
        var partes = Partes(a!, frase);
        return partes.Count > 0 && partes.Order().SequenceEqual(Partes(b!, frase).Order());
    }

    /// <summary>"FRE-010", "fre 010" e "FRE010" são o mesmo código. "1-10" e "11-0" não são.</summary>
    public static bool MesmoCodigo(string a, string b)
    {
        var partes = Partes(a, false);
        return partes.Count > 0 && partes.SequenceEqual(Partes(b, false));
    }

    /// <summary>Os mesmos números e palavras quase iguais, ou um nome inteiro dentro do outro.</summary>
    public static bool Parecidos(string? a, string? b, bool frase = false)
    {
        if (Iguais(a, b, frase))
            return true;
        var menor = Partes(a ?? "", frase);
        var maior = Partes(b ?? "", frase);
        if (menor.Count > maior.Count)
            (menor, maior) = (maior, menor);
        // Uma palavra só dentro de um nome maior não diz nada: "Onix" e "Onix Plus" são carros diferentes.
        if (menor.Count == 0 || menor.Count < maior.Count && menor.Count < 2)
            return false;

        var sobram = maior.ToList();
        return menor.All(parte =>
        {
            var par = sobram.FindIndex(p => p == parte);
            if (par < 0)
                par = sobram.FindIndex(p => QuaseIguais(p, parte));
            if (par < 0)
                return false;
            sobram.RemoveAt(par);
            return true;
        });
    }

    /// <summary>Uma letra ou número trocado, ou dois vizinhos invertidos: o erro comum ao digitar uma placa.</summary>
    public static bool PlacasParecidas(string a, string b)
    {
        if (a.Length != b.Length || a == b)
            return false;
        var diferentes = Enumerable.Range(0, a.Length).Where(i => a[i] != b[i]).ToList();
        return diferentes.Count == 1
            || diferentes.Count == 2 && diferentes[1] == diferentes[0] + 1 && a[diferentes[0]] == b[diferentes[1]] && a[diferentes[1]] == b[diferentes[0]];
    }

    /// <summary>Só os números, sem o zero da operadora nem o 55 do Brasil.</summary>
    public static string Telefone(string? texto)
    {
        var numeros = new string((texto ?? "").Where(char.IsAsciiDigit).ToArray()).TrimStart('0');
        return numeros.Length > 11 && numeros.StartsWith("55") ? numeros[2..] : numeros;
    }

    /// <summary>Erro de digitação entre duas palavras. Curtas e números não têm margem: "LT" e "LTZ" são versões diferentes.</summary>
    internal static bool QuaseIguais(string a, string b)
    {
        var tamanho = Math.Min(a.Length, b.Length);
        if (tamanho < 4 || a.Any(char.IsAsciiDigit) || b.Any(char.IsAsciiDigit))
            return false;
        return Distancia(a, b) <= (tamanho < 7 ? 1 : 2);
    }

    /// <summary>Separa palavras e números: "2.0TSI" vira "2.0" e "tsi", e "HB20" vira "hb" e "20".</summary>
    private static List<string> Partes(string texto, bool frase)
    {
        var partes = Pedacos().Matches(CatalogoVeiculos.SemAcento(texto)).Select(m => m.Value.Replace(',', '.'));
        if (frase)
            partes = partes.Where(p => !Ligacao.Contains(p)).Select(p => p.Length > 3 && p.EndsWith('s') ? p[..^1] : p);
        return partes.ToList();
    }

    /// <summary>Quantas letras trocar, pôr ou tirar para uma palavra virar a outra.</summary>
    private static int Distancia(string a, string b)
    {
        var linha = Enumerable.Range(0, b.Length + 1).ToArray();
        for (var i = 1; i <= a.Length; i++)
        {
            var diagonal = linha[0];
            linha[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var acima = linha[j];
                linha[j] = Math.Min(Math.Min(linha[j] + 1, linha[j - 1] + 1), diagonal + (a[i - 1] == b[j - 1] ? 0 : 1));
                diagonal = acima;
            }
        }
        return linha[b.Length];
    }

    [GeneratedRegex(@"\d+(?:[.,]\d+)?|[a-z]+")]
    private static partial Regex Pedacos();
}
