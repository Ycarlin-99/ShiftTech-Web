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

    /// <summary>Versões e motores do modelo escolhido, mais os que a oficina já cadastrou nele.</summary>
    [Authorize(Policy = Politicas.Atendimento)]
    public async Task<IActionResult> Opcoes(string? marca, string? modelo)
    {
        (marca, modelo) = CatalogoVeiculos.Ajustar(marca ?? "", modelo ?? "", await OpcoesAsync());
        var cadastrados = await db.Veiculos.Where(v => v.Marca == marca && v.Modelo == modelo)
            .Select(v => new { v.Versao, v.Motor, v.CodigoMotor }).Distinct().ToListAsync();

        var versoes = CatalogoVersoes.De(marca, modelo)
            .Concat(cadastrados.Where(c => c.Versao is not null).Select(c => c.Versao!))
            .DistinctBy(CatalogoVeiculos.Chave).Order();
        var motores = CatalogoMotores.De(marca, modelo)
            .Concat(cadastrados.Where(c => c.Motor is not null && c.CodigoMotor is not null).Select(c => new Motor(c.Motor!, c.CodigoMotor!, "", null)))
            .DistinctBy(m => CatalogoVeiculos.Chave(m.Nome)).OrderBy(m => m.Nome);
        return Json(new { versoes, motores });
    }

    [HttpPost, Authorize(Policy = Politicas.Atendimento)]
    public async Task<IActionResult> Salvar(VeiculoForm form)
    {
        if (ModelState.IsValid && !await db.Clientes.AnyAsync(c => c.Id == form.ClienteId))
            ModelState.AddModelError(nameof(form.ClienteId), "Escolha o proprietário.");
        if (!ModelState.IsValid)
            return await FormularioAsync(form);
        if (await RepetidoAsync(form) is { } repetido)
            return await FormularioAsync(form, repetido);

        // "vw" e "gol" viram "Volkswagen" e "Gol", para o mesmo modelo não aparecer com dois nomes.
        (form.Marca, form.Modelo) = CatalogoVeiculos.Ajustar(form.Marca, form.Modelo, await OpcoesAsync());
        if (string.IsNullOrWhiteSpace(form.CodigoMotor))
            form.CodigoMotor = CatalogoMotores.Procurar(form.Marca, form.Modelo, form.Motor)?.Codigo;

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
            // Outra pessoa cadastrou o mesmo carro neste instante: quem impede é o índice único do banco.
            db.ChangeTracker.Clear();
            return await FormularioAsync(form, await RepetidoAsync(form));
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

    private Task<Veiculo?> RepetidoAsync(VeiculoForm form)
    {
        var placa = Placa.ParaMercosul(Placa.Normalizar(form.Placa));
        return db.Veiculos.AsNoTracking().Include(v => v.Cliente).SingleOrDefaultAsync(v => v.PlacaMercosul == placa && v.Id != form.Id);
    }

    private async Task<IReadOnlyList<MarcaModelo>> OpcoesAsync() =>
        CatalogoVeiculos.Com(await db.Veiculos.Select(v => new MarcaModelo(v.Marca, v.Modelo)).Distinct().ToListAsync());

    private async Task<IActionResult> FormularioAsync(VeiculoForm form, Veiculo? repetido = null)
    {
        if (repetido is not null)
            ModelState.AddModelError(nameof(form.Placa), "Este carro já está cadastrado.");
        ViewBag.Repetido = repetido;
        ViewBag.Opcoes = await OpcoesAsync();
        ViewBag.Clientes = await db.Clientes.AsNoTracking().OrderBy(c => c.Nome).ToListAsync();
        return View("Formulario", form);
    }
}
