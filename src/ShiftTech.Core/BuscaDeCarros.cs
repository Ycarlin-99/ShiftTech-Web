namespace ShiftTech.Core;

/// <param name="Motor">Nulo quando a busca achou o modelo, sem escolher motor.</param>
public record CarroEncontrado(ModeloCarro Modelo, MotorCarro? Motor);

/// <summary>
/// Procura por pedaços de marca, modelo e motor, em qualquer ordem: "gol 1.6", "ea888 golf", "hb20 turbo".
/// Aceita nomes separados ("hr v") e, se nada bate, pequenos erros de digitação ("corola").
/// </summary>
public static class BuscaDeCarros
{
    private sealed record Termo(string Chave, bool EhCilindrada);

    public static IReadOnlyList<CarroEncontrado> Procurar(IReadOnlyCollection<ModeloCarro> modelos, string? texto, int limite)
    {
        var termos = (texto ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(p => new Termo(CatalogoVeiculos.ChaveDaMarca(p), EhCilindrada(p))).Where(t => t.Chave != "").ToList();
        if (termos.Count == 0)
            return [];

        // "hr v" e "ea 888" são um nome só. Se juntar duas palavras vizinhas acha algo, é isso que a pessoa quis.
        var achados = Juntando(termos).Select(juntos => PorPalavras(modelos, juntos, Combina)).FirstOrDefault(a => a.Count > 0)
            ?? PorPalavras(modelos, termos, Combina);
        if (achados.Count == 0)
            achados = PorPalavras(modelos, termos, (palavra, termo) => Combina(palavra, termo) || Semelhanca.QuaseIguais(palavra, termo.Chave));
        return achados.Take(limite).ToList();
    }

    private static List<CarroEncontrado> PorPalavras(IReadOnlyCollection<ModeloCarro> modelos, List<Termo> termos, Func<string, Termo, bool> combina)
    {
        var achados = new List<(CarroEncontrado Carro, int Pontos)>();
        foreach (var modelo in modelos)
        {
            var nome = Palavras(modelo.Nome);
            var marca = Palavras(modelo.Marca);

            // 3: nome exato, como "gol" para o Gol; 2: começo do nome, como no Golf; 1: marca; 0: não é do modelo.
            int Pontos(Termo t) => t.EhCilindrada ? 0 : nome.Contains(t.Chave) ? 3 : nome.Any(p => combina(p, t)) ? 2 : marca.Any(p => combina(p, t)) ? 1 : 0;
            var pontos = termos.Select(Pontos).ToList();
            var total = pontos.Sum();

            if (pontos.All(p => p > 0))
            {
                // O modelo vem antes dos motores dele, para "gol" mostrar também o Golf logo no começo.
                achados.Add((new CarroEncontrado(modelo, null), 100 + total));
                achados.AddRange(modelo.Motores.Select(m => (new CarroEncontrado(modelo, m), total)));
                continue;
            }
            foreach (var motor in modelo.Motores)
            {
                var palavras = Palavras($"{motor.Nome} {motor.Codigo} {motor.Tipo} {motor.Combustivel}");
                if (termos.Zip(pontos).All(t => t.Second > 0 || palavras.Any(p => t.First.EhCilindrada ? p == t.First.Chave : combina(p, t.First))))
                    achados.Add((new CarroEncontrado(modelo, motor), total));
            }
        }
        return Ordenar(achados);
    }

    private static IEnumerable<List<Termo>> Juntando(List<Termo> termos)
    {
        for (var i = 0; i + 1 < termos.Count; i++)
            if (!termos[i].EhCilindrada && !termos[i + 1].EhCilindrada)
                yield return [.. termos[..i], new Termo(termos[i].Chave + termos[i + 1].Chave, false), .. termos[(i + 2)..]];
    }

    private static List<CarroEncontrado> Ordenar(IEnumerable<(CarroEncontrado Carro, int Pontos)> achados) =>
        achados.OrderByDescending(a => a.Pontos).ThenBy(a => a.Carro.Modelo.Marca).ThenBy(a => a.Carro.Modelo.Nome)
            .ThenBy(a => a.Carro.Motor?.Nome, StringComparer.Ordinal).Select(a => a.Carro).ToList();

    private static HashSet<string> Palavras(string texto) =>
        texto.Split([' ', ','], StringSplitOptions.RemoveEmptyEntries).Select(CatalogoVeiculos.Chave).Append(CatalogoVeiculos.Chave(texto)).Where(p => p != "").ToHashSet();

    private static bool Combina(string palavra, Termo termo) => palavra.StartsWith(termo.Chave, StringComparison.Ordinal);

    /// <summary>"1.0" só vale para motor: sem isso, "2.0" acharia o Peugeot 206 e o 208.</summary>
    private static bool EhCilindrada(string texto) =>
        texto.Length == 3 && char.IsAsciiDigit(texto[0]) && texto[1] is ('.' or ',') && char.IsAsciiDigit(texto[2]);
}
