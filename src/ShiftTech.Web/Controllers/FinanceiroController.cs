using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShiftTech.Core;
using ShiftTech.Web.Dados;
using ShiftTech.Web.Infra;
using ShiftTech.Web.Models;

namespace ShiftTech.Web.Controllers;

[Authorize(Policy = Politicas.Financeiro)]
public class FinanceiroController(OficinaDb db, Relogio relogio) : OficinaController
{
    private const string FormatoMes = "yyyy-MM";

    public Task<IActionResult> Index(string? mes) => TelaAsync(LerMes(mes), new DespesaForm { Data = relogio.Hoje });

    [HttpPost]
    public async Task<IActionResult> Despesa(string? mes, [Bind(Prefix = "Form")] DespesaForm form, string? ciente)
    {
        if (!ModelState.IsValid)
            return await TelaAsync(LerMes(mes), form);
        try
        {
            var despesa = new Despesa(form.Descricao, form.Categoria, form.Valor!.Value, form.Data!.Value, User.NomeDoUsuario(), relogio.Hoje);
            var iguais = (await db.Despesas.AsNoTracking().Where(d => d.Valor == despesa.Valor && d.Data == despesa.Data).OrderBy(d => d.Id).ToListAsync())
                .Where(d => Semelhanca.Parecidos(d.Descricao, despesa.Descricao, frase: true)).Take(5)
                .Select(d => new Parecido($"{d.Descricao}, {d.Valor:C}, em {d.Data:dd/MM/yyyy}")).ToList();
            if (this.PrecisaConfirmar(iguais, ciente))
                return await TelaAsync(LerMes(mes), form);
            db.Despesas.Add(despesa);
            await db.SaveChangesAsync();
            Avisar($"{despesa.Descricao}: despesa lançada.");
            return RedirectToAction(nameof(Index), new { mes = despesa.Data.ToString(FormatoMes) });
        }
        catch (RegraDeNegocioException erro)
        {
            ModelState.AddModelError("", erro.Message);
            return await TelaAsync(LerMes(mes), form);
        }
    }

    [HttpPost]
    public async Task<IActionResult> ExcluirDespesa(int id)
    {
        var despesa = await db.Despesas.FindAsync(id);
        if (despesa is null)
            return NotFound();
        db.Despesas.Remove(despesa);
        await db.SaveChangesAsync();
        Avisar($"{despesa.Descricao}: despesa excluída.");
        return RedirectToAction(nameof(Index), new { mes = despesa.Data.ToString(FormatoMes) });
    }

    /// <summary>Aceita "2026-12". Mês inválido ou futuro vira o mês atual.</summary>
    private DateOnly LerMes(string? texto)
    {
        var atual = new DateOnly(relogio.Hoje.Year, relogio.Hoje.Month, 1);
        return DateOnly.TryParseExact(texto, FormatoMes, CultureInfo.InvariantCulture, DateTimeStyles.None, out var mes)
            && mes.Year >= 2000 && mes <= atual ? mes : atual;
    }

    private async Task<IActionResult> TelaAsync(DateOnly mes, DespesaForm form)
    {
        var (ordens, despesas, meses) = await db.ResultadosAsync(mes.AddMonths(-11), mes);
        return View("Index", new FinanceiroTela(
            mes, relogio.Hoje,
            ordens.Where(o => DateOnly.FromDateTime(o.EntregueEm).MesmoMes(mes)).ToList(),
            despesas.Where(d => d.Data.MesmoMes(mes)).ToList(),
            meses, form));
    }
}
