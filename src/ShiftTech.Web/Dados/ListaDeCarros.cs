using Microsoft.EntityFrameworkCore;
using ShiftTech.Core;
using ShiftTech.Web.Infra;

namespace ShiftTech.Web.Dados;

/// <summary>A lista de modelos, motores e versões que ajuda no cadastro de veículos.</summary>
public static class ListaDeCarros
{
    /// <summary>Preenche a lista uma única vez. Depois, o que o administrador mudar é o que vale.</summary>
    public static async Task CriarAsync(OficinaDb db)
    {
        if (await db.Modelos.AnyAsync())
            return;

        var modelos = CatalogoVeiculos.Todos.Select(c =>
        {
            var modelo = new ModeloCarro(c.Marca, c.Modelo);
            modelo.Motores.AddRange(CatalogoMotores.De(c.Marca, c.Modelo).Select(m => new MotorCarro(m.Nome, m.Codigo, m.Tipo, m.Combustivel)));
            modelo.Versoes.AddRange(CatalogoVersoes.De(c.Marca, c.Modelo).Select(v => new VersaoCarro(v)));
            return modelo;
        }).ToDictionary(m => m.Chave);

        // Os carros que a oficina já tinha também entram.
        foreach (var v in await db.Veiculos.AsNoTracking().ToListAsync())
        {
            if (CatalogoVeiculos.Chave(v.Marca) == "" || CatalogoVeiculos.Chave(v.Modelo) == "")
                continue;
            var modelo = new ModeloCarro(v.Marca, v.Modelo);
            if (!modelos.TryAdd(modelo.Chave, modelo))
                modelo = modelos[modelo.Chave];
            modelo.Aprender(v.Versao, v.CodigoMotor is null ? null : v.Motor, v.CodigoMotor, v.Combustivel);
        }
        db.Modelos.AddRange(modelos.Values);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
    }

    public static Task<List<ModeloCarro>> ModelosComMotoresAsync(this OficinaDb db) =>
        db.Modelos.AsNoTracking().Include(m => m.Motores).OrderBy(m => m.Marca).ThenBy(m => m.Nome).ToListAsync();

    public static async Task<IReadOnlyList<MarcaModelo>> MarcasEModelosAsync(this OficinaDb db) =>
        await db.Modelos.OrderBy(m => m.Marca).ThenBy(m => m.Nome).Select(m => new MarcaModelo(m.Marca, m.Nome)).ToListAsync();

    /// <summary>Modelos da lista com nome quase igual: "Corola" para "Corolla".</summary>
    public static List<Parecido> ParecidosCom(this IEnumerable<MarcaModelo> lista, string marca, string modelo) =>
        lista.Where(c => Semelhanca.Parecidos(c.Marca, marca) && Semelhanca.Parecidos(c.Modelo, modelo)).Take(5)
            .Select(c => new Parecido($"Na lista de carros existe {c.Marca} {c.Modelo}")).ToList();

    /// <summary>Guarda na lista o carro que acabou de ser cadastrado, para sugerir no próximo.</summary>
    public static async Task AprenderAsync(this OficinaDb db, Veiculo veiculo)
    {
        if (CatalogoVeiculos.Chave(veiculo.Marca) == "" || CatalogoVeiculos.Chave(veiculo.Modelo) == "")
            return;
        var modelo = new ModeloCarro(veiculo.Marca, veiculo.Modelo);
        var existente = await db.Modelos.Include(m => m.Motores).Include(m => m.Versoes).AsSplitQuery().SingleOrDefaultAsync(m => m.Chave == modelo.Chave);
        if (existente is null)
            db.Modelos.Add(modelo);

        if (!(existente ?? modelo).Aprender(veiculo.Versao, veiculo.Motor, veiculo.CodigoMotor, veiculo.Combustivel) && existente is not null)
            return;
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException erro) when (erro.EhDuplicado())
        {
            // Outra pessoa cadastrou o mesmo modelo agora. O veículo já está salvo; a lista é só uma ajuda.
            db.ChangeTracker.Clear();
        }
    }
}
