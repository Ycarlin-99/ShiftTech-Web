using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShiftTech.Core;
using ShiftTech.Web.Dados;
using ShiftTech.Web.Infra;
using ShiftTech.Web.Models;

namespace ShiftTech.Web.Controllers;

public class ContaController(OficinaDb db, ServicoDeAcesso acesso, ModoDemonstracao modo) : OficinaController
{
    [AllowAnonymous]
    public IActionResult Entrar(string? voltar) =>
        User.Identity?.IsAuthenticated == true ? RedirectToAction("Index", "Painel") : View(new EntrarForm { Voltar = voltar });

    [HttpPost, AllowAnonymous]
    public async Task<IActionResult> Entrar(EntrarForm form)
    {
        if (!ModelState.IsValid)
            return View(form);

        var usuario = await acesso.AutenticarAsync(form.Email, form.Senha);
        if (usuario is null)
        {
            ModelState.AddModelError("", "E-mail ou senha incorretos. Depois de 5 erros, a conta fica bloqueada por 15 minutos.");
            return View(form);
        }

        await HttpContext.SignInAsync(ServicoDeAcesso.CriarIdentidade(usuario));
        return Url.IsLocalUrl(form.Voltar) ? Redirect(form.Voltar!) : RedirectToAction("Index", "Painel");
    }

    [HttpPost]
    public async Task<IActionResult> Sair()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction(nameof(Entrar));
    }

    public IActionResult Senha() => View(new TrocarSenhaForm());

    [HttpPost]
    public async Task<IActionResult> Senha(TrocarSenhaForm form)
    {
        var usuario = await db.Usuarios.FindAsync(User.IdDoUsuario());
        if (usuario is null)
            return NotFound();
        if (ModelState.IsValid && !acesso.SenhaConfere(usuario, form.Atual))
            ModelState.AddModelError(nameof(form.Atual), "A senha atual não confere.");
        if (modo.Protege(usuario.Email))
            ModelState.AddModelError("", "Esta conta é usada por todos os visitantes da demonstração, então a senha não muda.");
        if (!ModelState.IsValid)
            return View(form);

        usuario.SenhaHash = acesso.GerarHash(usuario, form.Nova);
        usuario.SeloSeguranca = Usuario.NovoSelo();
        await db.SaveChangesAsync();
        // Renova só esta sessão; as abertas em outros aparelhos caem.
        await HttpContext.SignInAsync(ServicoDeAcesso.CriarIdentidade(usuario));
        Avisar("Senha alterada.");
        return RedirectToAction("Index", "Painel");
    }

    public IActionResult SemAcesso()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }
}
