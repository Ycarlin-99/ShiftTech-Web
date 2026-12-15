using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShiftTech.Core;
using ShiftTech.Web.Dados;
using ShiftTech.Web.Infra;
using ShiftTech.Web.Models;

namespace ShiftTech.Web.Controllers;

/// <summary>Todos consultam e pedem peças. Comprar, receber e cancelar é com o atendimento.</summary>
public class ComprasController(OficinaDb db, Relogio relogio) : OficinaController
{
    public async Task<IActionResult> Index() => View(await db.ParaComprarAsync());

    public async Task<IActionResult> Compradas(int pagina = 1)
    {
        var compras = db.Compras.AsNoTracking().Include(c => c.Peca);
        var aCaminho = await compras.Where(c => c.Status == StatusCompra.Comprada).OrderBy(c => c.CompradaEm).ToListAsync();
        var recebidas = await compras.Where(c => c.Status == StatusCompra.Recebida).OrderByDescending(c => c.RecebidaEm).PaginarAsync(pagina);
        return View(new CompradasTela(aCaminho, recebidas));
    }

    [HttpPost]
    public Task<IActionResult> Pedir(int pecaId, int quantidade, string? observacao) => ExecutarAsync(nameof(Index), async () =>
    {
        var (peca, pedido) = await BuscarAsync(pecaId);
        if (pedido is null)
            db.Compras.Add(new Compra(peca, quantidade, observacao, User.NomeDoUsuario(), relogio.Agora));
        else
            pedido.Somar(quantidade, observacao);
        return $"{peca.Nome}: pedido de compra registrado.";
    });

    [HttpPost, Authorize(Policy = Politicas.Atendimento)]
    public Task<IActionResult> Comprar(int pecaId, int quantidade, string? fornecedor, decimal? custo) => ExecutarAsync(nameof(Index), async () =>
    {
        var (peca, compra) = await BuscarAsync(pecaId);
        if (compra is null)
        {
            compra = new Compra(peca, quantidade, null, User.NomeDoUsuario(), relogio.Agora);
            db.Compras.Add(compra);
        }
        compra.RegistrarCompra(quantidade, fornecedor, SoFinanceiro(custo), User.NomeDoUsuario(), relogio.Agora);
        return $"{peca.Nome}: compra registrada. Quando chegar, receba em Compradas.";
    });

    [HttpPost, Authorize(Policy = Politicas.Atendimento)]
    public Task<IActionResult> Receber(int id, decimal? custo) => ExecutarAsync(nameof(Compradas), async () =>
    {
        var compra = await CompraAsync(id);
        compra.Receber(SoFinanceiro(custo), User.NomeDoUsuario(), relogio.Agora);
        return $"{compra.Peca.Nome}: {compra.Quantidade} no estoque. Total disponível: {compra.Peca.Estoque}.";
    });

    [HttpPost, Authorize(Policy = Politicas.Atendimento)]
    public async Task<IActionResult> Cancelar(int id)
    {
        var voltar = await db.Compras.AnyAsync(c => c.Id == id && c.Status == StatusCompra.ParaComprar) ? nameof(Index) : nameof(Compradas);
        return await ExecutarAsync(voltar, async () =>
        {
            var compra = await CompraAsync(id);
            compra.Cancelar();
            return $"{compra.Peca.Nome}: compra cancelada.";
        });
    }

    private decimal? SoFinanceiro(decimal? custo) => User.Pode(Permissao.VerFinanceiro) ? custo : null;

    private async Task<(Peca Peca, Compra? Pedido)> BuscarAsync(int pecaId) => (
        await db.Pecas.FindAsync(pecaId) ?? throw new RegraDeNegocioException("Escolha uma peça."),
        await db.Compras.SingleOrDefaultAsync(c => c.PecaId == pecaId && c.Status == StatusCompra.ParaComprar));

    private async Task<Compra> CompraAsync(int id) =>
        await db.Compras.Include(c => c.Peca).SingleOrDefaultAsync(c => c.Id == id)
            ?? throw new RegraDeNegocioException("Compra não encontrada.");

    private async Task<IActionResult> ExecutarAsync(string voltar, Func<Task<string>> mudar)
    {
        try
        {
            // Um número ilegível não pode virar zero nem custo em branco sem aviso.
            if (!ModelState.IsValid)
                throw new RegraDeNegocioException("Confira a quantidade e o custo digitados.");
            var mensagem = await mudar();
            await db.SaveChangesAsync();
            Avisar(mensagem);
        }
        catch (RegraDeNegocioException erro)
        {
            AvisarErro(erro.Message);
        }
        catch (DbUpdateException erro) when (erro is DbUpdateConcurrencyException || erro.EhDuplicado())
        {
            AvisarErro("Outra pessoa mudou esta compra ao mesmo tempo. Confira a lista e tente de novo.");
        }
        return RedirectToAction(voltar, new { id = (int?)null });
    }
}
