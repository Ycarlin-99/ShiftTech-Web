namespace ShiftTech.Web.Infra;

/// <summary>Hora oficial da oficina (Brasília), qualquer que seja o fuso do servidor.</summary>
public class Relogio(TimeProvider tempo)
{
    private static readonly TimeZoneInfo Brasilia = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    public DateTime Agora => TimeZoneInfo.ConvertTime(tempo.GetUtcNow(), Brasilia).DateTime;
    public DateOnly Hoje => DateOnly.FromDateTime(Agora);
}
