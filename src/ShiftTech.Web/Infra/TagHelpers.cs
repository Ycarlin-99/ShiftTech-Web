using Microsoft.AspNetCore.Razor.TagHelpers;
using ShiftTech.Core;

namespace ShiftTech.Web.Infra;

/// <summary>Desenha a placa do veículo: &lt;placa numero="ABC1D23" /&gt;</summary>
[HtmlTargetElement("placa", TagStructure = TagStructure.WithoutEndTag)]
public class PlacaTagHelper : TagHelper
{
    public string Numero { get; set; } = "";

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "span";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", Placa.EhMercosul(Numero) ? "placa" : "placa placa-antiga");
        output.Content.SetContent(Placa.Formatar(Numero));
    }
}

/// <summary>Etiqueta de status: &lt;status valor="ordem.Status" /&gt;</summary>
[HtmlTargetElement("status", TagStructure = TagStructure.WithoutEndTag)]
public class StatusTagHelper : TagHelper
{
    public StatusOrdem Valor { get; set; }

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "span";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", $"status status-{Valor.ToString().ToLowerInvariant()}");
        output.Content.SetContent(Valor.Nome());
    }
}
