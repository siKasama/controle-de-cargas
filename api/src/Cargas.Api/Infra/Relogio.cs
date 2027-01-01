namespace Cargas.Api.Infra;

/// <summary>Hora atual em UTC e a data no horário de Brasília, que define o que é "hoje" para os prazos.</summary>
public class Relogio(TimeProvider tempo)
{
    private static readonly TimeZoneInfo Brasilia = TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");

    public DateTimeOffset Agora => tempo.GetUtcNow();
    public DateOnly Hoje => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(Agora, Brasilia).DateTime);
}
