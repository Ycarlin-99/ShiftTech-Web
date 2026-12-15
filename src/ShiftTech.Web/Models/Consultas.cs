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

    public static Task<List<Usuario>> MecanicosAsync(this OficinaDb db, int? incluir = null) =>
        db.Usuarios.AsNoTracking()
            .Where(u => (u.Ativo && u.Perfil == Perfil.Mecanico) || u.Id == incluir)
            .OrderBy(u => u.Nome).ToListAsync();
}
