using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShiftTech.Core;
using ShiftTech.Web.Dados;
using ShiftTech.Web.Infra;
using ShiftTech.Web.Models;

namespace ShiftTech.Web.Controllers;

public class PainelController(OficinaDb db, Relogio relogio) : OficinaController
{
    public async Task<IActionResult> Index()
    {
        var hoje = relogio.Hoje;
        var inicioDoMes = new DateTime(hoje.Year, hoje.Month, 1);

        var cartoes = await db.Ordens
            .Where(o => StatusOrdemRegras.NoPatio.Contains(o.Status))
            .OrderBy(o => o.Previsao == null).ThenBy(o => o.Previsao).ThenBy(o => o.Id)
            .Select(o => new CartaoPatio(
                o.Id, o.Veiculo.Placa, o.Veiculo.Marca + " " + o.Veiculo.Modelo, o.Cliente.Nome,
                o.Responsavel == null ? null : o.Responsavel.Nome, o.Status, o.Previsao,
                o.Previsao < hoje && o.Status != StatusOrdem.Concluida))
            .ToListAsync();

        var totais = await db.Ordens
            .Where(o => o.Status == StatusOrdem.Entregue && o.EntregueEm >= inicioDoMes)
            .Select(o => o.MaoDeObra + o.Itens.Sum(i => i.Quantidade * i.ValorUnitario))
            .ToListAsync();
        var pecasBaixas = await db.Pecas.CountAsync(p => p.Estoque <= p.EstoqueMinimo);

        return View(new PainelTela(cartoes, totais.Sum(), totais.Count, pecasBaixas, hoje));
    }
}
