using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace ShiftTech.Web.Infra;

/// <summary>
/// Lê valores digitados como "1.500,50", "1500,5", "1500.50" ou "R$ 80".
/// Sem isso, "89.90" viraria 8990 na cultura pt-BR.
/// </summary>
public partial class DecimalBrasileiro : IModelBinder
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    public Task BindModelAsync(ModelBindingContext contexto)
    {
        var valor = contexto.ValueProvider.GetValue(contexto.ModelName);
        if (valor == ValueProviderResult.None)
            return Task.CompletedTask;

        contexto.ModelState.SetModelValue(contexto.ModelName, valor);
        if (string.IsNullOrWhiteSpace(valor.FirstValue))
        {
            if (Nullable.GetUnderlyingType(contexto.ModelType) is null)
                contexto.ModelState.TryAddModelError(contexto.ModelName, "Informe um valor.");
            else
                contexto.Result = ModelBindingResult.Success(null);
            return Task.CompletedTask;
        }

        if (TentarLer(valor.FirstValue, out var numero))
            contexto.Result = ModelBindingResult.Success(numero);
        else
            contexto.ModelState.TryAddModelError(contexto.ModelName, "Informe um valor válido, como 89,90.");
        return Task.CompletedTask;
    }

    public static bool TentarLer(string texto, out decimal numero)
    {
        texto = texto.Replace("R$", "").Replace(" ", "").Replace(" ", "");
        var brasileiro = texto.Contains(',') || Milhares().IsMatch(texto);
        const NumberStyles Estilo = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowThousands;
        return decimal.TryParse(texto, brasileiro ? Estilo : Estilo & ~NumberStyles.AllowThousands,
                   brasileiro ? PtBr : CultureInfo.InvariantCulture, out numero)
               && Math.Abs(numero) < 10_000_000;
    }

    [GeneratedRegex(@"^\d{1,3}(\.\d{3})+$")]
    private static partial Regex Milhares();

    public class Provedor : IModelBinderProvider
    {
        public IModelBinder? GetBinder(ModelBinderProviderContext contexto) =>
            contexto.Metadata.UnderlyingOrModelType == typeof(decimal) ? new DecimalBrasileiro() : null;
    }
}
