using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShiftTech.Core;
using ShiftTech.Web.Dados;
using ShiftTech.Web.Infra;
using ShiftTech.Web.Models;

namespace ShiftTech.Web.Controllers;

[Authorize(Policy = Politicas.Atendimento)]
public class ClientesController(OficinaDb db, Relogio relogio) : OficinaController
{
    public async Task<IActionResult> Index(string? busca, int pagina = 1)
    {
        var consulta = db.Clientes.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(busca))
        {
            var texto = busca.Trim();
            var documento = Documento.Normalizar(texto);
            consulta = consulta.Where(c => c.Nome.Contains(texto) || c.Telefone.Contains(texto) || (documento != "" && c.Documento.Contains(documento)));
        }

        var linhas = await consulta.OrderBy(c => c.Nome).ThenBy(c => c.Id)
            .Select(c => new LinhaCliente(c.Id, c.Nome, c.Documento, c.Telefone, c.Cidade, c.Veiculos.Count))
            .PaginarAsync(pagina);
        return View(new ListaTela<LinhaCliente>(linhas, busca));
    }

    public async Task<IActionResult> Detalhes(int id)
    {
        var cliente = await db.Clientes.AsNoTracking().Include(c => c.Veiculos).SingleOrDefaultAsync(c => c.Id == id);
        if (cliente is null)
            return NotFound();
        var ordens = await db.Ordens.Where(o => o.ClienteId == id).OrderByDescending(o => o.Id).Take(20).ParaLinhas(relogio.Hoje).ToListAsync();
        return View(new ClienteTela(cliente, ordens));
    }

    public IActionResult Novo() => View("Formulario", new ClienteForm());

    public async Task<IActionResult> Editar(int id) =>
        await db.Clientes.FindAsync(id) is { } cliente ? View("Formulario", ClienteForm.De(cliente)) : NotFound();

    [HttpPost]
    public async Task<IActionResult> Salvar(ClienteForm form, string? ciente)
    {
        if (!ModelState.IsValid)
            return View("Formulario", form);

        var cliente = form.Id == 0 ? new Cliente { CriadoEm = relogio.Agora } : await db.Clientes.FindAsync(form.Id);
        if (cliente is null)
            return NotFound();
        // O CPF igual é recusado pelo banco, mais abaixo. Aqui é a mesma pessoa com outro CPF ou com o nome escrito diferente.
        if (!await db.Clientes.AnyAsync(c => c.Documento == Documento.Normalizar(form.Documento) && c.Id != form.Id)
            && this.PrecisaConfirmar(await ParecidosAsync(form, cliente), ciente))
            return View("Formulario", form);
        form.AplicarEm(cliente);
        if (form.Id == 0)
            db.Clientes.Add(cliente);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException erro) when (erro.EhDuplicado())
        {
            ModelState.AddModelError(nameof(form.Documento), "Já existe um cliente com este CPF ou CNPJ.");
            return View("Formulario", form);
        }

        Avisar(form.Id == 0 ? $"{cliente.Nome}: cadastro criado." : "Cliente atualizado.");
        return RedirectToAction(nameof(Detalhes), new { id = cliente.Id });
    }

    private async Task<List<Parecido>> ParecidosAsync(ClienteForm form, Cliente atual)
    {
        // Ao editar, só o que mudou é conferido: corrigir o endereço não repete a pergunta.
        var telefone = Semelhanca.Telefone(form.Telefone);
        if (telefone == Semelhanca.Telefone(atual.Telefone))
            telefone = "";
        var email = (form.Email ?? "").Trim();
        if (email.Equals(atual.Email, StringComparison.OrdinalIgnoreCase))
            email = "";
        var nome = Semelhanca.Iguais(form.Nome, atual.Nome, frase: true) ? "" : form.Nome;

        var parecidos = new List<Parecido>();
        foreach (var c in await db.Clientes.Where(c => c.Id != form.Id).OrderBy(c => c.Id).Select(c => new { c.Id, c.Nome, c.Telefone, c.Email }).ToListAsync())
        {
            var motivo = telefone != "" && Semelhanca.Telefone(c.Telefone) == telefone ? "mesmo telefone"
                : email != "" && email.Equals(c.Email, StringComparison.OrdinalIgnoreCase) ? "mesmo e-mail"
                : Semelhanca.Iguais(c.Nome, nome, frase: true) ? "mesmo nome"
                : Semelhanca.Parecidos(c.Nome, nome, frase: true) ? "nome parecido" : null;
            if (motivo is not null)
                parecidos.Add(new Parecido($"{c.Nome}, {c.Telefone} ({motivo})", Url.Action(nameof(Detalhes), new { id = c.Id })));
        }
        return parecidos.Take(5).ToList();
    }

    [HttpPost]
    public async Task<IActionResult> Excluir(int id)
    {
        var cliente = await db.Clientes.FindAsync(id);
        if (cliente is null)
            return NotFound();
        db.Clientes.Remove(cliente);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException erro) when (erro.EhVinculo())
        {
            AvisarErro("Este cliente tem veículos ou ordens de serviço e não pode ser excluído.");
            return RedirectToAction(nameof(Detalhes), new { id });
        }
        Avisar($"{cliente.Nome}: cadastro excluído.");
        return RedirectToAction(nameof(Index));
    }
}
