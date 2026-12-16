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
        var motor = (await ModeloAsync(veiculo.Marca, veiculo.Modelo))?.Motor(veiculo.Motor);
        return View(new VeiculoTela(veiculo, ordens, motor?.Codigo == veiculo.CodigoMotor ? motor?.Tipo : null));
    }

    [Authorize(Policy = Politicas.Atendimento)]
    public async Task<IActionResult> Novo(int clienteId = 0) => await FormularioAsync(new VeiculoForm { ClienteId = clienteId });

    [Authorize(Policy = Politicas.Atendimento)]
    public async Task<IActionResult> Editar(int id) =>
        await db.Veiculos.FindAsync(id) is { } veiculo ? await FormularioAsync(VeiculoForm.De(veiculo)) : NotFound();

    /// <summary>Busca única do cadastro: "gol 1.6", "ea888", "hb20 turbo".</summary>
    [Authorize(Policy = Politicas.Atendimento)]
    public async Task<IActionResult> Procurar(string? texto)
    {
        var achados = BuscaDeCarros.Procurar(await db.ModelosComMotoresAsync(), texto is { Length: > 60 } ? texto[..60] : texto, 15);
        return Json(achados.Select(c => new
        {
            c.Modelo.Marca,
            Modelo = c.Modelo.Nome,
            Motor = c.Motor?.Nome,
            c.Motor?.Codigo,
            c.Motor?.Tipo,
            c.Motor?.Combustivel
        }));
    }

    [Authorize(Policy = Politicas.Atendimento)]
    public async Task<IActionResult> Modelos() => Json(await db.MarcasEModelosAsync());

    /// <summary>Versões e motores do modelo escolhido.</summary>
    [Authorize(Policy = Politicas.Atendimento)]
    public async Task<IActionResult> Opcoes(string? marca, string? modelo)
    {
        (marca, modelo) = CatalogoVeiculos.Ajustar(marca ?? "", modelo ?? "", await db.MarcasEModelosAsync());
        var carro = await ModeloAsync(marca, modelo);
        return Json(new
        {
            versoes = carro?.Versoes.Select(v => v.Nome).Order().ToList() ?? [],
            motores = (carro?.Motores ?? []).OrderBy(m => m.Nome).Select(m => new { m.Nome, m.Codigo, m.Tipo, m.Combustivel })
        });
    }

    [HttpPost, Authorize(Policy = Politicas.Atendimento)]
    public async Task<IActionResult> Salvar(VeiculoForm form, string? ciente)
    {
        if (ModelState.IsValid && !await db.Clientes.AnyAsync(c => c.Id == form.ClienteId))
            ModelState.AddModelError(nameof(form.ClienteId), "Escolha o proprietário.");
        if (!ModelState.IsValid)
            return await FormularioAsync(form);
        if (await RepetidoAsync(form) is { } repetido)
            return await FormularioAsync(form, repetido);

        // "vw" e "gol" viram "Volkswagen" e "Gol", para o mesmo modelo não aparecer com dois nomes.
        (form.Marca, form.Modelo) = CatalogoVeiculos.Ajustar(form.Marca, form.Modelo, await db.MarcasEModelosAsync());
        var daLista = await ModeloAsync(form.Marca, form.Modelo);
        form.Versao = daLista?.Versao(form.Versao)?.Nome ?? form.Versao;
        form.Motor = daLista?.Motor(form.Motor)?.Nome ?? form.Motor;
        if (string.IsNullOrWhiteSpace(form.CodigoMotor))
            form.CodigoMotor = daLista?.Motor(form.Motor)?.Codigo;

        var veiculo = form.Id == 0 ? new Veiculo() : await db.Veiculos.FindAsync(form.Id);
        if (veiculo is null)
            return NotFound();
        if (this.PrecisaConfirmar(await ParecidosAsync(form, veiculo, daLista), ciente))
            return await FormularioAsync(form);
        var antes = (veiculo.Marca, veiculo.Modelo, veiculo.Versao, veiculo.Motor, veiculo.CodigoMotor);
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

        // Só quando o carro mudou: editar a cor não traz de volta um motor que o administrador tirou da lista.
        if (antes != (veiculo.Marca, veiculo.Modelo, veiculo.Versao, veiculo.Motor, veiculo.CodigoMotor))
            await db.AprenderAsync(veiculo);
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

    /// <summary>Placa com um erro de digitação em um carro igual ou do mesmo dono, e nomes quase iguais aos da lista.</summary>
    private async Task<List<Parecido>> ParecidosAsync(VeiculoForm form, Veiculo atual, ModeloCarro? daLista)
    {
        var parecidos = new List<Parecido>();
        var placa = Placa.ParaMercosul(Placa.Normalizar(form.Placa));
        if (placa != Placa.ParaMercosul(atual.Placa))
        {
            var outros = await db.Veiculos.AsNoTracking().Include(v => v.Cliente).OrderBy(v => v.Id)
                .Where(v => v.Id != form.Id && (v.ClienteId == form.ClienteId || v.Marca == form.Marca && v.Modelo == form.Modelo)).ToListAsync();
            parecidos.AddRange(outros.Where(v => Semelhanca.PlacasParecidas(Placa.ParaMercosul(v.Placa), placa)).Take(5)
                .Select(v => new Parecido($"{v.Descricao}, placa {Placa.Formatar(v.Placa)}, de {v.Cliente.Nome}", Url.Action(nameof(Detalhes), new { id = v.Id }))));
        }

        var trocouModelo = (form.Marca, form.Modelo) != (atual.Marca, atual.Modelo);
        if (daLista is null)
        {
            if (trocouModelo)
                parecidos.AddRange((await db.MarcasEModelosAsync()).ParecidosCom(form.Marca, form.Modelo));
            return parecidos;
        }
        if ((trocouModelo || form.Versao != atual.Versao) && daLista.Versao(form.Versao) is null)
            parecidos.AddRange(daLista.Versoes.Where(v => Semelhanca.Parecidos(v.Nome, form.Versao)).Take(3).Select(v => new Parecido($"Na lista de carros existe a versão {v.Nome}")));
        if ((trocouModelo || form.Motor != atual.Motor) && daLista.Motor(form.Motor) is null)
            parecidos.AddRange(daLista.Motores.Where(m => Semelhanca.Parecidos(m.Nome, form.Motor)).Take(3).Select(m => new Parecido($"Na lista de carros existe o motor {m.Nome}")));
        return parecidos;
    }

    private Task<ModeloCarro?> ModeloAsync(string marca, string modelo)
    {
        var chave = $"{CatalogoVeiculos.Chave(marca)}|{CatalogoVeiculos.Chave(modelo)}";
        return db.Modelos.AsNoTracking().Include(m => m.Motores).Include(m => m.Versoes).AsSplitQuery().SingleOrDefaultAsync(m => m.Chave == chave);
    }

    private async Task<IActionResult> FormularioAsync(VeiculoForm form, Veiculo? repetido = null)
    {
        if (repetido is not null)
            ModelState.AddModelError(nameof(form.Placa), "Este carro já está cadastrado.");
        ViewBag.Repetido = repetido;
        ViewBag.Clientes = await db.Clientes.AsNoTracking().OrderBy(c => c.Nome).ToListAsync();
        return View("Formulario", form);
    }
}
