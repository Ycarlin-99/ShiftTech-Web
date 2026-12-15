using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShiftTech.Core;
using ShiftTech.Web.Dados;
using ShiftTech.Web.Infra;
using ShiftTech.Web.Models;

namespace ShiftTech.Web.Controllers;

public class VeiculosController(OficinaDb db, Relogio relogio) : OficinaController
{
    public async Task<IActionResult> Index(string? busca, int pagina = 1)
    {
        var linhas = await db.Veiculos.Buscar(busca).OrderBy(v => v.Marca).ThenBy(v => v.Modelo).ThenBy(v => v.Id).ParaLinhas().PaginarAsync(pagina);
        return View(new ListaTela<LinhaVeiculo>(linhas, busca));
    }

    public async Task<IActionResult> Detalhes(int id)
    {
        var veiculo = await db.Veiculos.AsNoTracking().Include(v => v.Cliente).SingleOrDefaultAsync(v => v.Id == id);
        if (veiculo is null)
            return NotFound();
        var ordens = await db.Ordens.Where(o => o.VeiculoId == id).OrderByDescending(o => o.Id).ParaLinhas(relogio.Hoje).ToListAsync();
        return View(new VeiculoTela(veiculo, ordens));
    }

    [Authorize(Policy = Politicas.Atendimento)]
    public async Task<IActionResult> Novo(int clienteId = 0) => await FormularioAsync(new VeiculoForm { ClienteId = clienteId });

    [Authorize(Policy = Politicas.Atendimento)]
    public async Task<IActionResult> Editar(int id) =>
        await db.Veiculos.FindAsync(id) is { } veiculo ? await FormularioAsync(VeiculoForm.De(veiculo)) : NotFound();

    [HttpPost, Authorize(Policy = Politicas.Atendimento)]
    public async Task<IActionResult> Salvar(VeiculoForm form)
    {
        if (ModelState.IsValid && !await db.Clientes.AnyAsync(c => c.Id == form.ClienteId))
            ModelState.AddModelError(nameof(form.ClienteId), "Escolha o proprietário.");
        if (!ModelState.IsValid)
            return await FormularioAsync(form);

        var veiculo = form.Id == 0 ? new Veiculo() : await db.Veiculos.FindAsync(form.Id);
        if (veiculo is null)
            return NotFound();
        form.AplicarEm(veiculo);
        if (form.Id == 0)
            db.Veiculos.Add(veiculo);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException erro) when (erro.EhDuplicado())
        {
            ModelState.AddModelError(nameof(form.Placa), "Já existe um veículo com esta placa.");
            return await FormularioAsync(form);
        }

        Avisar(form.Id == 0 ? $"{veiculo.Descricao}: veículo cadastrado." : "Veículo atualizado.");
        return RedirectToAction(nameof(Detalhes), new { id = veiculo.Id });
    }

    [HttpPost, Authorize(Policy = Politicas.Atendimento)]
    public async Task<IActionResult> Excluir(int id)
    {
        var veiculo = await db.Veiculos.FindAsync(id);
        if (veiculo is null)
            return NotFound();
        db.Veiculos.Remove(veiculo);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException erro) when (erro.EhVinculo())
        {
            AvisarErro("Este veículo tem ordens de serviço e não pode ser excluído.");
            return RedirectToAction(nameof(Detalhes), new { id });
        }
        Avisar($"{veiculo.Descricao}: veículo excluído.");
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> FormularioAsync(VeiculoForm form)
    {
        ViewBag.Clientes = await db.Clientes.AsNoTracking().OrderBy(c => c.Nome).ToListAsync();
        return View("Formulario", form);
    }
}
