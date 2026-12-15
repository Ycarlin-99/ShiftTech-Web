namespace ShiftTech.Core;

/// <summary>
/// CPF e CNPJ, guardados sem pontuação. Aceita também o CNPJ alfanumérico,
/// em que cada caractere vale o código ASCII menos 48 (assim '0' = 0 e 'A' = 17).
/// </summary>
public static class Documento
{
    private static readonly int[] PesosCnpj = [6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2];

    public static string Normalizar(string? texto) =>
        new((texto ?? "").Where(char.IsAsciiLetterOrDigit).Select(char.ToUpperInvariant).ToArray());

    public static bool EhValido(string? texto)
    {
        var documento = Normalizar(texto);
        return documento.Length switch
        {
            11 => CpfValido(documento),
            14 => CnpjValido(documento),
            _ => false
        };
    }

    public static string Formatar(string documento) => documento.Length switch
    {
        11 => $"{documento[..3]}.{documento[3..6]}.{documento[6..9]}-{documento[9..]}",
        14 => $"{documento[..2]}.{documento[2..5]}.{documento[5..8]}/{documento[8..12]}-{documento[12..]}",
        _ => documento
    };

    private static bool CpfValido(string cpf)
    {
        if (!cpf.All(char.IsAsciiDigit) || cpf.Distinct().Count() == 1)
            return false;

        int Digito(int tamanho)
        {
            var soma = 0;
            for (var i = 0; i < tamanho; i++)
                soma += (cpf[i] - '0') * (tamanho + 1 - i);
            return DigitoModulo11(soma);
        }

        return cpf[9] - '0' == Digito(9) && cpf[10] - '0' == Digito(10);
    }

    private static bool CnpjValido(string cnpj)
    {
        if (!cnpj[12..].All(char.IsAsciiDigit) || cnpj.Distinct().Count() == 1)
            return false;

        int Digito(int tamanho)
        {
            var pesos = PesosCnpj[^tamanho..];
            var soma = 0;
            for (var i = 0; i < tamanho; i++)
                soma += (cnpj[i] - '0') * pesos[i];
            return DigitoModulo11(soma);
        }

        return cnpj[12] - '0' == Digito(12) && cnpj[13] - '0' == Digito(13);
    }

    private static int DigitoModulo11(int soma)
    {
        var resto = soma % 11;
        return resto < 2 ? 0 : 11 - resto;
    }
}
