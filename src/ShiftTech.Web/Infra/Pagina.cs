using Microsoft.EntityFrameworkCore;

namespace ShiftTech.Web.Infra;

public interface IPagina
{
    int Numero { get; }
    int TotalPaginas { get; }
    int TotalItens { get; }
}

public record Pagina<T>(IReadOnlyList<T> Itens, int Numero, int TotalItens, int Tamanho) : IPagina
{
    public int TotalPaginas => Math.Max(1, (int)Math.Ceiling(TotalItens / (double)Tamanho));
}

public static class PaginaExtensoes
{
    public const int TamanhoPadrao = 15;

    public static async Task<Pagina<T>> PaginarAsync<T>(this IQueryable<T> consulta, int numero, int tamanho = TamanhoPadrao)
    {
        var total = await consulta.CountAsync();
        var ultima = Math.Max(1, (int)Math.Ceiling(total / (double)tamanho));
        numero = Math.Clamp(numero, 1, ultima);
        var itens = await consulta.Skip((numero - 1) * tamanho).Take(tamanho).ToListAsync();
        return new Pagina<T>(itens, numero, total, tamanho);
    }

    /// <summary>Para uma lista que já está na memória.</summary>
    public static Pagina<T> Paginar<T>(this IReadOnlyCollection<T> lista, int numero, int tamanho = TamanhoPadrao)
    {
        numero = Math.Clamp(numero, 1, Math.Max(1, (int)Math.Ceiling(lista.Count / (double)tamanho)));
        return new Pagina<T>(lista.Skip((numero - 1) * tamanho).Take(tamanho).ToList(), numero, lista.Count, tamanho);
    }
}
