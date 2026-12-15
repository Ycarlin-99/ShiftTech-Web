using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ShiftTech.Web.Infra;

public abstract class OficinaController : Controller
{
    protected void Avisar(string mensagem) => TempData["Sucesso"] = mensagem;

    protected void AvisarErro(string mensagem) => TempData["Erro"] = mensagem;
}

public static class ErrosDeBanco
{
    private const int ChaveEstrangeira = 547;
    private const int IndiceUnico = 2601;
    private const int RestricaoUnica = 2627;

    public static bool EhDuplicado(this DbUpdateException erro) =>
        erro.InnerException is SqlException { Number: IndiceUnico or RestricaoUnica };

    public static bool EhVinculo(this DbUpdateException erro) =>
        erro.InnerException is SqlException { Number: ChaveEstrangeira };
}
