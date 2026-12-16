using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShiftTech.Core;
using ShiftTech.Web.Dados;
using ShiftTech.Web.Infra;
using ShiftTech.Web.Models;

namespace ShiftTech.Web.Controllers;

/// <summary>Onde o administrador corrige a lista de modelos, motores e versões. Os veículos já cadastrados não mudam.</summary>
[Authorize(Policy = Politicas.Administracao)]
public class CatalogoController(OficinaDb db) : OficinaController
{
    public async Task<IActionResult> Index(string? busca, int pagina = 1) => View(await ListaAsync(busca, pagina));

    private async Task<ListaTela<ModeloCarro>> ListaAsync(string? busca, int pagina)
    {
        var todos = await db.Modelos.AsNoTracking().Include(m => m.Motores).Include(m => m.Versoes).AsSplitQuery()
            .OrderBy(m => m.Marca).ThenBy(m => m.Nome).ToListAsync();
        var achados = string.IsNullOrWhiteSpace(busca)
            ? todos
            : BuscaDeCarros.Procurar(todos, busca, int.MaxValue).Select(c => c.Modelo).Distinct().ToList();
        return new ListaTela<ModeloCarro>(achados.Paginar(pagina), busca);
    }

    [HttpPost]
    public async Task<IActionResult> Novo(string? marca, string? modelo, string? ciente)
    {
        try
        {
            if (marca is { Length: > 60 } || modelo is { Length: > 80 })
                throw new RegraDeNegocioException("O nome da marca ou do modelo é grande demais.");
            var lista = await db.MarcasEModelosAsync();
            var certo = CatalogoVeiculos.Ajustar(marca ?? "", modelo ?? "", lista);
            var novo = new ModeloCarro(certo.Marca, certo.Modelo);
            if (await db.Modelos.AsNoTracking().SingleOrDefaultAsync(m => m.Chave == novo.Chave) is { } existente)
            {
                AvisarErro($"{existente.Descricao} já está na lista.");
                return RedirectToAction(nameof(Detalhes), new { id = existente.Id });
            }
            if (this.PrecisaConfirmar(lista.ParecidosCom(novo.Marca, novo.Nome), ciente))
            {
                (ViewBag.Marca, ViewBag.Modelo) = (novo.Marca, novo.Nome);
                return View("Index", await ListaAsync(null, 1));
            }
            db.Modelos.Add(novo);
            await db.SaveChangesAsync();
            Avisar($"{novo.Descricao}: modelo adicionado. Agora informe os motores e as versões.");
            return RedirectToAction(nameof(Detalhes), new { id = novo.Id });
        }
        catch (RegraDeNegocioException erro)
        {
            AvisarErro(erro.Message);
        }
        catch (DbUpdateException erro) when (erro.EhDuplicado())
        {
            AvisarErro("Este modelo já está na lista.");
        }
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Detalhes(int id, int? motor)
    {
        var modelo = await CarregarAsync(id);
        if (modelo is null)
            return NotFound();
        var form = modelo.Motores.FirstOrDefault(m => m.Id == motor) is { } m
            ? new MotorForm { Id = m.Id, Nome = m.Nome, Codigo = m.Codigo, Tipo = m.Tipo, Combustivel = m.Combustivel }
            : new MotorForm();
        return View(new ModeloTela(modelo, form));
    }

    [HttpPost]
    public async Task<IActionResult> SalvarMotor(int id, [Bind(Prefix = "Form")] MotorForm form, string? ciente)
    {
        var modelo = await CarregarAsync(id);
        var motor = modelo?.Motores.FirstOrDefault(m => m.Id == form.Id);
        if (modelo is null || motor is null && form.Id != 0)
            return NotFound();
        if (!ModelState.IsValid)
            return View("Detalhes", new ModeloTela(modelo, form));

        // Ao editar, só pergunta se o nome mudou.
        var outros = motor is not null && Semelhanca.Iguais(motor.Nome, form.Nome) ? [] : modelo.Motores.Where(m => m != motor).ToList();
        if (outros.FirstOrDefault(m => Semelhanca.Iguais(m.Nome, form.Nome)) is { } igual)
        {
            ModelState.AddModelError("Form.Nome", $"Este modelo já tem um motor igual: {igual.Nome}.");
            return View("Detalhes", new ModeloTela(modelo, form));
        }
        if (this.PrecisaConfirmar(outros.Where(m => Semelhanca.Parecidos(m.Nome, form.Nome)).Select(m => new Parecido($"Motor {m.Nome}")).ToList(), ciente, "MotoresParecidos"))
            return View("Detalhes", new ModeloTela(modelo, form));

        string problema;
        try
        {
            if (motor is null)
                modelo.Motores.Add(new MotorCarro(form.Nome, form.Codigo, form.Tipo, form.Combustivel));
            else
                motor.Definir(form.Nome, form.Codigo, form.Tipo, form.Combustivel);
            await db.SaveChangesAsync();
            Avisar("Motor salvo.");
            return RedirectToAction(nameof(Detalhes), new { id });
        }
        catch (RegraDeNegocioException erro)
        {
            problema = erro.Message;
        }
        catch (DbUpdateException erro) when (erro.EhDuplicado())
        {
            problema = "Este modelo já tem um motor com este nome.";
        }
        ModelState.AddModelError("Form.Nome", problema);
        db.ChangeTracker.Clear();
        return View("Detalhes", new ModeloTela((await CarregarAsync(id))!, form));
    }

    [HttpPost]
    public Task<IActionResult> RemoverMotor(int id, int motorId) =>
        MudarAsync(id, m => m.Motores.RemoveAll(x => x.Id == motorId), "Motor removido da lista.");

    [HttpPost]
    public async Task<IActionResult> AdicionarVersao(int id, string? versao, string? ciente)
    {
        if (await CarregarAsync(id) is { } modelo && modelo.Versao(versao) is null
            && this.PrecisaConfirmar(modelo.Versoes.Where(v => Semelhanca.Parecidos(v.Nome, versao)).Select(v => new Parecido($"Versão {v.Nome}")).ToList(), ciente, "VersoesParecidas"))
        {
            ViewBag.Versao = versao;
            return View("Detalhes", new ModeloTela(modelo, new MotorForm()));
        }
        return await MudarAsync(id, m =>
        {
            if (versao is { Length: > 60 })
                throw new RegraDeNegocioException("Use até 60 caracteres na versão.");
            if (m.Versao(versao) is { } igual)
                throw new RegraDeNegocioException($"{igual.Nome} já está na lista deste modelo.");
            m.Versoes.Add(new VersaoCarro(versao ?? ""));
        }, "Versão adicionada.");
    }

    [HttpPost]
    public Task<IActionResult> RemoverVersao(int id, int versaoId) =>
        MudarAsync(id, m => m.Versoes.RemoveAll(v => v.Id == versaoId), "Versão removida da lista.");

    [HttpPost]
    public async Task<IActionResult> Excluir(int id)
    {
        if (await db.Modelos.FindAsync(id) is not { } modelo)
            return NotFound();
        db.Modelos.Remove(modelo);
        await db.SaveChangesAsync();
        Avisar($"{modelo.Descricao}: modelo removido da lista.");
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> MudarAsync(int id, Action<ModeloCarro> mudar, string mensagem)
    {
        var modelo = await CarregarAsync(id);
        if (modelo is null)
            return NotFound();
        try
        {
            mudar(modelo);
            await db.SaveChangesAsync();
            Avisar(mensagem);
        }
        catch (RegraDeNegocioException erro)
        {
            AvisarErro(erro.Message);
        }
        catch (DbUpdateException erro) when (erro is DbUpdateConcurrencyException || erro.EhDuplicado())
        {
            AvisarErro("Outra pessoa mudou esta lista agora. Confira e tente de novo.");
        }
        return RedirectToAction(nameof(Detalhes), new { id });
    }

    private Task<ModeloCarro?> CarregarAsync(int id) =>
        db.Modelos.Include(m => m.Motores).Include(m => m.Versoes).AsSplitQuery().SingleOrDefaultAsync(m => m.Id == id);
}
