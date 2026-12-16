using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShiftTech.Web.Dados;
using ShiftTech.Web.Models;

namespace ShiftTech.Web.Controllers;

[AllowAnonymous]
public class PublicoController(OficinaDb db) : Controller
{
    [HttpGet("/acompanhar/{codigo:length(24)}")]
    public async Task<IActionResult> Acompanhar(string codigo)
    {
        var ordem = await db.Ordens.AsNoTracking().Include(o => o.Veiculo).Include(o => o.Historico)
            .SingleOrDefaultAsync(o => o.CodigoAcompanhamento == codigo);
        if (ordem is null)
            return NotFound();

        Response.Headers["X-Robots-Tag"] = "noindex";
        return View(new AcompanharTela(
            ordem.Id, ordem.Veiculo.Descricao, ordem.Veiculo.Placa[..3] + "····", ordem.Status, ordem.Previsao,
            ordem.Historico.Where(h => h.Descricao is null).OrderBy(h => h.Id).Select(h => (h.StatusNovo, h.Data)).ToList()));
    }

    [Route("/erro/{codigo:int}"), IgnoreAntiforgeryToken, ResponseCache(NoStore = true)]
    public IActionResult Erro(int codigo) => View(codigo);
}
