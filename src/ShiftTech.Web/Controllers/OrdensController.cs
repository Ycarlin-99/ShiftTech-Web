using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShiftTech.Core;
using ShiftTech.Web.Dados;
using ShiftTech.Web.Infra;
using ShiftTech.Web.Models;

namespace ShiftTech.Web.Controllers;

public class OrdensController(OficinaDb db, Relogio relogio) : OficinaController
{
    public async Task<IActionResult> Index(string? busca, StatusOrdem? status, bool atrasadas = false, int pagina = 1)
    {
        IQueryable<OrdemServico> consulta = db.Ordens;
        if (status is not null)
            consulta = consulta.Where(o => o.Status == status);
        if (atrasadas)
            consulta = consulta.SoAtrasadas(relogio.Hoje);
        if (!string.IsNullOrWhiteSpace(busca))
        {
            var texto = busca.Trim();
            var placa = Placa.Normalizar(texto);
            var mercosul = Placa.ParaMercosul(placa);
            _ = int.TryParse(texto.TrimStart('#'), out var numero);
            consulta = consulta.Where(o => o.Id == numero || (placa != "" && (o.Veiculo.Placa.Contains(placa) || o.Veiculo.PlacaMercosul == mercosul))
                || o.Cliente.Nome.Contains(texto) || (o.Veiculo.Marca + " " + o.Veiculo.Modelo).Contains(texto));
        }

        var linhas = await consulta.OrderByDescending(o => o.Id).ParaLinhas(relogio.Hoje).PaginarAsync(pagina);
        return View(new ListaOrdensTela(linhas, busca, status, atrasadas));
    }

    [Authorize(Policy = Politicas.Atendimento)]
    public async Task<IActionResult> Nova(int? veiculoId, string? busca)
    {
        if (veiculoId is null)
        {
            var veiculos = await db.Veiculos.Buscar(busca).OrderByDescending(v => v.Id).Take(12).ParaLinhas().ToListAsync();
            return View("EscolherVeiculo", new EscolherVeiculoTela(busca, veiculos));
        }
        return await AberturaAsync(new AbrirOrdemForm { VeiculoId = veiculoId.Value, Previsao = relogio.Hoje.AddDays(3) });
    }

    [HttpPost, Authorize(Policy = Politicas.Atendimento)]
    public async Task<IActionResult> Nova([Bind(Prefix = "Form")] AbrirOrdemForm form, string? ciente)
    {
        if (!ModelState.IsValid)
            return await AberturaAsync(form);
        var veiculo = await db.Veiculos.Include(v => v.Cliente).SingleOrDefaultAsync(v => v.Id == form.VeiculoId);
        if (veiculo is null || !await ResponsavelValidoAsync(form.ResponsavelId))
            return NotFound();

        var abertas = await db.Ordens.Where(o => o.VeiculoId == form.VeiculoId && StatusOrdemRegras.NoPatio.Contains(o.Status))
            .OrderByDescending(o => o.Id).Take(5).Select(o => new { o.Id, o.Status, o.Problema }).ToListAsync();
        if (this.PrecisaConfirmar(abertas.Select(o => new Parecido(
            $"OS {o.Id} deste veículo ({o.Status.Nome().ToLowerInvariant()}): {(o.Problema.Length > 80 ? o.Problema[..80] + "..." : o.Problema).ReplaceLineEndings(" ")}",
            Url.Action(nameof(Detalhes), new { id = o.Id }))).ToList(), ciente))
            return await AberturaAsync(form);

        try
        {
            var ordem = new OrdemServico(veiculo, form.Problema, form.Previsao, form.ResponsavelId, User.NomeDoUsuario(), relogio.Agora);
            db.Ordens.Add(ordem);
            await db.SaveChangesAsync();
            Avisar($"OS {ordem.Id} aberta.");
            return RedirectToAction(nameof(Detalhes), new { id = ordem.Id });
        }
        catch (RegraDeNegocioException erro)
        {
            ModelState.AddModelError("", erro.Message);
            return await AberturaAsync(form);
        }
    }

    public async Task<IActionResult> Detalhes(int id)
    {
        var ordem = await CarregarAsync(id);
        if (ordem is null)
            return NotFound();
        return await TelaAsync(ordem, new DetalhesOrdemForm
        {
            Versao = ordem.Versao,
            Diagnostico = ordem.Diagnostico,
            Observacoes = ordem.Observacoes,
            MaoDeObra = ordem.MaoDeObra,
            Previsao = ordem.Previsao,
            ResponsavelId = ordem.ResponsavelId
        });
    }

    [HttpPost]
    public async Task<IActionResult> Detalhes(int id, [Bind(Prefix = "Form")] DetalhesOrdemForm form)
    {
        var ordem = await CarregarAsync(id);
        if (ordem is null || !await ResponsavelValidoAsync(form.ResponsavelId, ordem.ResponsavelId))
            return NotFound();
        if (!ModelState.IsValid)
            return await TelaAsync(ordem, form);
        if (form.Versao is null || !form.Versao.SequenceEqual(ordem.Versao))
            return await ConflitoAsync(ordem, form);

        try
        {
            // Quem não vê valores não recebe o campo e, se enviar à mão, ele é ignorado.
            var maoDeObra = User.Pode(Permissao.VerValores) ? form.MaoDeObra : ordem.MaoDeObra;
            ordem.AtualizarDetalhes(form.Diagnostico, form.Observacoes, maoDeObra, form.Previsao, form.ResponsavelId, relogio.Agora);
            await db.SaveChangesAsync();
        }
        catch (RegraDeNegocioException erro)
        {
            ModelState.AddModelError("", erro.Message);
            return await TelaAsync(ordem, form);
        }
        catch (DbUpdateConcurrencyException)
        {
            db.ChangeTracker.Clear();
            return await ConflitoAsync((await CarregarAsync(id))!, form);
        }
        Avisar("Alterações salvas.");
        return RedirectToAction(nameof(Detalhes), new { id });
    }

    [HttpPost]
    public Task<IActionResult> AdicionarPeca(int id, int pecaId, int quantidade) => AlterarAsync(id, async ordem =>
    {
        var peca = await db.Pecas.FindAsync(pecaId) ?? throw new RegraDeNegocioException("Escolha uma peça.");
        ordem.AdicionarPeca(peca, quantidade, relogio.Agora);
        return $"{peca.Nome}: peça adicionada.";
    });

    [HttpPost]
    public Task<IActionResult> AdicionarServico(int id, string? descricao, decimal? valor) => AlterarAsync(id, ordem =>
    {
        if (!User.Pode(Permissao.VerValores))
            valor = null;
        else if (valor is null)
            throw new RegraDeNegocioException("Informe o valor do serviço, como 89,90.");
        ordem.AdicionarServico(descricao is { Length: > 200 } ? descricao[..200] : descricao ?? "", valor);
        return Task.FromResult(valor is null ? "Serviço adicionado. O atendimento define o valor." : "Serviço adicionado.");
    });

    [HttpPost, Authorize(Policy = Politicas.Valores)]
    public Task<IActionResult> DefinirValor(int id, int itemId, decimal? valor) => AlterarAsync(id, ordem =>
    {
        ordem.DefinirValorDoServico(itemId, valor ?? throw new RegraDeNegocioException("Informe o valor do serviço, como 89,90."));
        return Task.FromResult("Valor definido.");
    });

    [HttpPost]
    public Task<IActionResult> RemoverItem(int id, int itemId) => AlterarAsync(id, ordem =>
    {
        ordem.RemoverItem(itemId, User.Pode(Permissao.VerValores), User.NomeDoUsuario(), relogio.Agora);
        return Task.FromResult("Item removido.");
    });

    [HttpPost, Authorize(Policy = Politicas.Valores)]
    public Task<IActionResult> DefinirMaoDeObra(int id, decimal? valor) => AlterarAsync(id, ordem =>
    {
        ordem.DefinirMaoDeObra(valor ?? throw new RegraDeNegocioException("Informe a mão de obra, como 150,00."), User.NomeDoUsuario(), relogio.Agora);
        return Task.FromResult("Mão de obra salva.");
    });

    [HttpPost]
    public async Task<IActionResult> AlterarStatus(int id, StatusOrdem status)
    {
        // Entregar e cancelar envolvem o cliente e o pagamento: só o atendimento pode.
        if (status is StatusOrdem.Entregue or StatusOrdem.Cancelada && !User.FazAtendimento())
            return Forbid();

        return await AlterarAsync(id, ordem =>
        {
            ordem.AlterarStatus(status, User.NomeDoUsuario(), relogio.Agora);
            return Task.FromResult($"OS {id}: {status.Nome().ToLower()}.");
        });
    }

    [Authorize(Policy = Politicas.Valores)]
    public async Task<IActionResult> Imprimir(int id) => await CarregarAsync(id) is { } ordem ? View(ordem) : NotFound();

    /// <summary>Executa uma mudança na OS e traduz regras e conflitos em mensagens para a tela.</summary>
    private async Task<IActionResult> AlterarAsync(int id, Func<OrdemServico, Task<string>> mudar)
    {
        var ordem = await CarregarAsync(id);
        if (ordem is null)
            return NotFound();
        try
        {
            var mensagem = await mudar(ordem);
            await db.SaveChangesAsync();
            Avisar(mensagem);
        }
        catch (RegraDeNegocioException erro)
        {
            AvisarErro(erro.Message);
        }
        catch (DbUpdateConcurrencyException)
        {
            AvisarErro("Outra pessoa mudou estes dados ao mesmo tempo. Confira e tente de novo.");
        }
        return RedirectToAction(nameof(Detalhes), new { id });
    }

    private Task<OrdemServico?> CarregarAsync(int id) =>
        db.Ordens
            .Include(o => o.Cliente).Include(o => o.Veiculo).Include(o => o.Responsavel)
            .Include(o => o.Itens).ThenInclude(i => i.Peca).Include(o => o.Historico)
            .AsSplitQuery().SingleOrDefaultAsync(o => o.Id == id);

    private async Task<bool> ResponsavelValidoAsync(int? responsavelId, int? atual = null) =>
        responsavelId is null || (await db.MecanicosAsync(atual)).Any(u => u.Id == responsavelId);

    /// <summary>
    /// Outra pessoa salvou primeiro. Nada é gravado: a página mostra o que ela salvou e mantém
    /// o que este usuário digitou. Salvar de novo, já sabendo disso, vale.
    /// </summary>
    private Task<IActionResult> ConflitoAsync(OrdemServico ordem, DetalhesOrdemForm form)
    {
        form.Versao = ordem.Versao;
        ModelState.Remove($"{nameof(OrdemTela.Form)}.{nameof(form.Versao)}");
        return TelaAsync(ordem, form, conflito: true);
    }

    private async Task<IActionResult> TelaAsync(OrdemServico ordem, DetalhesOrdemForm form, bool conflito = false)
    {
        var pecas = ordem.PodeEditar ? await db.Pecas.AsNoTracking().OrderBy(p => p.Nome).ToListAsync() : [];
        return View("Detalhes", new OrdemTela(ordem, form, pecas, await db.MecanicosAsync(ordem.ResponsavelId), ordem.EstaAtrasada(relogio.Agora), conflito));
    }

    private async Task<IActionResult> AberturaAsync(AbrirOrdemForm form)
    {
        var veiculo = await db.Veiculos.AsNoTracking().Include(v => v.Cliente).SingleOrDefaultAsync(v => v.Id == form.VeiculoId);
        return veiculo is null ? NotFound() : View("Nova", new AbrirOrdemTela(veiculo, form, await db.MecanicosAsync()));
    }
}
