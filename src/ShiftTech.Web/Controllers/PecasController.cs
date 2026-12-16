using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShiftTech.Core;
using ShiftTech.Web.Dados;
using ShiftTech.Web.Infra;
using ShiftTech.Web.Models;

namespace ShiftTech.Web.Controllers;

public class PecasController(OficinaDb db, Relogio relogio) : OficinaController
{
    public async Task<IActionResult> Index(string? busca, FiltroEstoque mostrar = FiltroEstoque.Todas, int pagina = 1)
    {
        var consulta = db.Pecas.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(busca))
        {
            var texto = busca.Trim();
            consulta = consulta.Where(p => p.Nome.Contains(texto) || p.Codigo.Contains(texto));
        }
        consulta = mostrar switch
        {
            FiltroEstoque.Disponiveis => consulta.Where(p => p.Estoque > 0),
            FiltroEstoque.Repor => consulta.Where(p => p.Estoque <= p.EstoqueMinimo),
            _ => consulta
        };
        var pecas = await consulta.OrderBy(p => p.Nome).ThenBy(p => p.Id).PaginarAsync(pagina);
        return View(new PecasTela(pecas, busca, mostrar, await db.ACaminhoAsync()));
    }

    [Authorize(Policy = Politicas.Precos)]
    public IActionResult Nova() => View(new PecaForm());

    [HttpPost, Authorize(Policy = Politicas.Precos)]
    public async Task<IActionResult> Nova(PecaForm form, string? ciente)
    {
        if (!ModelState.IsValid)
            return View(form);
        var peca = new Peca();
        if (await RepetidaAsync(form, peca, ciente))
            return View(form);
        Aplicar(form, peca);
        if (form.EstoqueInicial > 0)
            peca.DarEntrada(form.EstoqueInicial, "Estoque inicial", relogio.Agora);
        db.Pecas.Add(peca);
        if (!await SalvarAsync())
            return View(form);
        Avisar($"{peca.Nome}: peça cadastrada.");
        return RedirectToAction(nameof(Detalhes), new { id = peca.Id });
    }

    public async Task<IActionResult> Detalhes(int id)
    {
        var peca = await db.Pecas.FindAsync(id);
        return peca is null ? NotFound() : await TelaAsync(peca, new PecaForm
        {
            Id = peca.Id,
            Codigo = peca.Codigo,
            Nome = peca.Nome,
            Preco = peca.Preco,
            Custo = peca.Custo,
            EstoqueMinimo = peca.EstoqueMinimo
        });
    }

    [HttpPost, Authorize(Policy = Politicas.Precos)]
    public async Task<IActionResult> Detalhes(int id, [Bind(Prefix = "Form")] PecaForm form, string? ciente)
    {
        var peca = await db.Pecas.FindAsync(id);
        if (peca is null)
            return NotFound();
        if (!ModelState.IsValid)
            return await TelaAsync(peca, form);
        if (await RepetidaAsync(form, peca, ciente, "Form."))
            return await TelaAsync(peca, form);
        Aplicar(form, peca);
        if (!await SalvarAsync("Form."))
            return await TelaAsync(peca, form);
        Avisar("Peça atualizada.");
        return RedirectToAction(nameof(Detalhes), new { id });
    }

    [HttpPost, Authorize(Policy = Politicas.Atendimento)]
    public async Task<IActionResult> Entrada(int id, int quantidade, string? motivo, decimal? custo)
    {
        var peca = await db.Pecas.FindAsync(id);
        if (peca is null)
            return NotFound();
        try
        {
            if (quantidade > 100_000)
                throw new RegraDeNegocioException("Confira a quantidade: o limite por entrada é 100.000.");
            if (!User.Pode(Permissao.VerFinanceiro))
                custo = null;
            if (custo > 999_999)
                throw new RegraDeNegocioException("Confira o custo: o limite é 999.999 por unidade.");
            motivo = string.IsNullOrWhiteSpace(motivo) ? "Compra" : motivo.Trim();
            peca.DarEntrada(quantidade, motivo.Length > 120 ? motivo[..120] : motivo, relogio.Agora, custo);
            await db.SaveChangesAsync();
            Avisar($"Entrada de {quantidade} registrada. Estoque atual: {peca.Estoque}.");
        }
        catch (RegraDeNegocioException erro)
        {
            AvisarErro(erro.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            AvisarErro("O estoque mudou enquanto você digitava. Tente de novo.");
        }
        return RedirectToAction(nameof(Detalhes), new { id });
    }

    /// <summary>O mesmo código ou o mesmo nome é recusado; nome parecido pede confirmação. Ao editar, só o que mudou é conferido.</summary>
    private async Task<bool> RepetidaAsync(PecaForm form, Peca atual, string? ciente, string prefixo = "")
    {
        var outras = await db.Pecas.Where(p => p.Id != atual.Id).OrderBy(p => p.Nome).ThenBy(p => p.Id).Select(p => new { p.Id, p.Codigo, p.Nome }).ToListAsync();
        if (!Semelhanca.MesmoCodigo(form.Codigo, atual.Codigo) && outras.FirstOrDefault(p => Semelhanca.MesmoCodigo(p.Codigo, form.Codigo)) is { } mesma)
        {
            ModelState.AddModelError(prefixo + nameof(form.Codigo), $"Já existe uma peça com este código: {mesma.Codigo}, {mesma.Nome}.");
            return true;
        }
        if (Semelhanca.Iguais(form.Nome, atual.Nome, frase: true))
            return false;
        if (outras.FirstOrDefault(p => Semelhanca.Iguais(p.Nome, form.Nome, frase: true)) is { } igual)
        {
            ModelState.AddModelError(prefixo + nameof(form.Nome), $"Esta peça já existe: {igual.Nome}, código {igual.Codigo}. Se for outra, ponha a marca ou o carro no nome.");
            return true;
        }
        return this.PrecisaConfirmar(outras.Where(p => Semelhanca.Parecidos(p.Nome, form.Nome, frase: true)).Take(5)
            .Select(p => new Parecido($"{p.Nome}, código {p.Codigo}", Url.Action(nameof(Detalhes), new { id = p.Id }))).ToList(), ciente);
    }

    private void Aplicar(PecaForm form, Peca peca)
    {
        peca.Codigo = form.Codigo.Trim().ToUpperInvariant();
        peca.Nome = form.Nome.Trim();
        peca.Preco = form.Preco;
        if (User.Pode(Permissao.VerFinanceiro))
            peca.Custo = form.Custo;
        peca.EstoqueMinimo = form.EstoqueMinimo;
    }

    private async Task<bool> SalvarAsync(string prefixo = "")
    {
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            ModelState.AddModelError("", "O estoque desta peça mudou enquanto você editava. Abra a página de novo.");
        }
        catch (DbUpdateException erro) when (erro.EhDuplicado())
        {
            ModelState.AddModelError(prefixo + nameof(PecaForm.Codigo), "Já existe uma peça com este código.");
        }
        return false;
    }

    private async Task<IActionResult> TelaAsync(Peca peca, PecaForm form)
    {
        var movimentos = await db.Set<MovimentoEstoque>().AsNoTracking()
            .Where(m => m.PecaId == peca.Id).OrderByDescending(m => m.Id).Take(30).ToListAsync();
        return View("Detalhes", new PecaTela(peca, form, movimentos, (await db.ACaminhoAsync()).GetValueOrDefault(peca.Id)));
    }
}
