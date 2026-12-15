using Microsoft.EntityFrameworkCore;
using ShiftTech.Core;
using ShiftTech.Web.Dados;

namespace ShiftTech.Web.Models;

public static class Consultas
{
    public static IQueryable<LinhaOrdem> ParaLinhas(this IQueryable<OrdemServico> ordens, DateOnly hoje) =>
        ordens.Select(o => new LinhaOrdem(
            o.Id, o.Veiculo.Placa, o.Veiculo.Marca + " " + o.Veiculo.Modelo, o.Cliente.Nome, o.Status, o.AbertaEm, o.Previsao,
            o.Previsao < hoje && o.Status != StatusOrdem.Concluida && o.Status != StatusOrdem.Entregue && o.Status != StatusOrdem.Cancelada,
            o.MaoDeObra + o.Itens.Sum(i => i.Quantidade * i.ValorUnitario)));

    public static IQueryable<OrdemServico> SoAtrasadas(this IQueryable<OrdemServico> ordens, DateOnly hoje) =>
        ordens.Where(o => o.Previsao < hoje && o.Status != StatusOrdem.Concluida && o.Status != StatusOrdem.Entregue && o.Status != StatusOrdem.Cancelada);

    public static IQueryable<LinhaVeiculo> ParaLinhas(this IQueryable<Veiculo> veiculos) =>
        veiculos.Select(v => new LinhaVeiculo(v.Id, v.Placa, v.Marca + " " + v.Modelo, v.Ano, v.Cor, v.ClienteId, v.Cliente.Nome));

    public static IQueryable<Veiculo> Buscar(this IQueryable<Veiculo> veiculos, string? busca)
    {
        if (string.IsNullOrWhiteSpace(busca))
            return veiculos;
        var texto = busca.Trim();
        var placa = Placa.Normalizar(texto);
        return veiculos.Where(v =>
            (placa != "" && v.Placa.Contains(placa)) || (v.Marca + " " + v.Modelo).Contains(texto) || v.Cliente.Nome.Contains(texto));
    }

    /// <summary>Faturamento e gastos, mês a mês, do primeiro ao último mês pedido (cada um pelo seu dia 1).</summary>
    public static async Task<(List<LinhaResultado> Ordens, List<Despesa> Despesas, List<MesResultado> Meses)> ResultadosAsync(
        this OficinaDb db, DateOnly primeiroMes, DateOnly ultimoMes)
    {
        var fim = ultimoMes.AddMonths(1);
        var (inicioHora, fimHora) = (primeiroMes.ToDateTime(TimeOnly.MinValue), fim.ToDateTime(TimeOnly.MinValue));

        var ordens = await db.Ordens
            .Where(o => o.Status == StatusOrdem.Entregue && o.EntregueEm >= inicioHora && o.EntregueEm < fimHora)
            .OrderByDescending(o => o.EntregueEm)
            .Select(o => new LinhaResultado(
                o.Id, o.Veiculo.Placa, o.Veiculo.Marca + " " + o.Veiculo.Modelo, o.EntregueEm!.Value,
                o.MaoDeObra + o.Itens.Sum(i => i.Quantidade * i.ValorUnitario),
                o.Itens.Sum(i => i.Quantidade * (i.CustoUnitario ?? 0)),
                o.Itens.Any(i => i.Tipo == TipoItem.Peca && i.CustoUnitario == null)))
            .ToListAsync();
        var despesas = await db.Despesas.AsNoTracking()
            .Where(d => d.Data >= primeiroMes && d.Data < fim)
            .OrderByDescending(d => d.Data).ThenByDescending(d => d.Id).ToListAsync();

        var meses = new List<MesResultado>();
        for (var mes = ultimoMes; mes >= primeiroMes; mes = mes.AddMonths(-1))
        {
            var doMes = ordens.Where(o => DateOnly.FromDateTime(o.EntregueEm).MesmoMes(mes)).ToList();
            meses.Add(new MesResultado(mes, new Resultado(
                doMes.Sum(o => o.Total), doMes.Sum(o => o.CustoPecas), despesas.Where(d => d.Data.MesmoMes(mes)).Sum(d => d.Valor))));
        }
        return (ordens, despesas, meses);
    }

    public static bool MesmoMes(this DateOnly a, DateOnly b) => a.Year == b.Year && a.Month == b.Month;

    public static Task<List<Usuario>> MecanicosAsync(this OficinaDb db, int? incluir = null) =>
        db.Usuarios.AsNoTracking()
            .Where(u => (u.Ativo && u.Perfil == Perfil.Mecanico) || u.Id == incluir)
            .OrderBy(u => u.Nome).ToListAsync();
}
