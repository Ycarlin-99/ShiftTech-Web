using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShiftTech.Core;
using ShiftTech.Web.Dados;
using ShiftTech.Web.Infra;
using ShiftTech.Web.Models;

namespace ShiftTech.Web.Controllers;

[Authorize(Policy = Politicas.Administracao)]
public class UsuariosController(OficinaDb db, ServicoDeAcesso acesso, ModoDemonstracao modo) : OficinaController
{
    public async Task<IActionResult> Index() =>
        View(await db.Usuarios.AsNoTracking().OrderByDescending(u => u.Ativo).ThenBy(u => u.Nome).ToListAsync());

    public IActionResult Novo() => View("Formulario", new UsuarioForm { Permissoes = Separar(Perfil.Atendente.Padrao()) });

    public async Task<IActionResult> Editar(int id) =>
        await db.Usuarios.FindAsync(id) is { } u
            ? View("Formulario", new UsuarioForm { Id = u.Id, Nome = u.Nome, Email = u.Email, Perfil = u.Perfil, Permissoes = Separar(u.Permissoes), Ativo = u.Ativo })
            : NotFound();

    [HttpPost]
    public async Task<IActionResult> Salvar(UsuarioForm form)
    {
        var novo = form.Id == 0;
        if (novo && string.IsNullOrEmpty(form.Senha))
            ModelState.AddModelError(nameof(form.Senha), "Defina uma senha para a nova conta.");
        // Impede que o administrador se tranque para fora do sistema.
        if (form.Id == User.IdDoUsuario() && (!form.Ativo || form.Perfil != Perfil.Administrador))
            ModelState.AddModelError("", "Você não pode desativar nem rebaixar a própria conta.");
        if (!ModelState.IsValid)
            return View("Formulario", form);

        var usuario = novo ? new Usuario() : await db.Usuarios.FindAsync(form.Id);
        if (usuario is null)
            return NotFound();
        if (!novo && modo.Protege(usuario.Email))
        {
            ModelState.AddModelError("", "Esta conta é usada por todos os visitantes da demonstração e não muda. Para testar as permissões, crie outra conta.");
            return View("Formulario", form);
        }

        // O administrador já pode tudo: nada fica marcado, para não sobrar acesso se ele mudar de perfil.
        var permissoes = form.Perfil == Perfil.Administrador
            ? Permissao.Nenhuma
            : form.Permissoes.Aggregate(Permissao.Nenhuma, (soma, p) => soma | p).Completar();

        if (usuario.Perfil != form.Perfil || usuario.Ativo != form.Ativo || usuario.Permissoes != permissoes)
            usuario.SeloSeguranca = Usuario.NovoSelo();
        usuario.Nome = form.Nome.Trim();
        usuario.Email = form.Email.Trim().ToLowerInvariant();
        usuario.Perfil = form.Perfil;
        usuario.Permissoes = permissoes;
        usuario.Ativo = form.Ativo;
        if (!string.IsNullOrEmpty(form.Senha))
        {
            usuario.SenhaHash = acesso.GerarHash(usuario, form.Senha);
            usuario.SeloSeguranca = Usuario.NovoSelo();
            usuario.BloqueadoAte = null;
        }
        if (novo)
            db.Usuarios.Add(usuario);

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException erro) when (erro.EhDuplicado())
        {
            ModelState.AddModelError(nameof(form.Email), "Já existe uma conta com este e-mail.");
            return View("Formulario", form);
        }
        Avisar(novo ? $"Conta de {usuario.Nome} criada." : "Conta atualizada.");
        return RedirectToAction(nameof(Index));
    }

    private static List<Permissao> Separar(Permissao permissoes) =>
        [.. PermissaoRegras.Individuais.Where(p => permissoes.HasFlag(p))];
}
