namespace Cargas.Dominio;

public static class DiasUteis
{
    /// <summary>Soma dias úteis a uma data. Considera fins de semana, mas não feriados.</summary>
    public static DateOnly Somar(DateOnly data, int dias)
    {
        while (dias > 0)
        {
            data = data.AddDays(1);
            if (data.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)) dias--;
        }
        return data;
    }
}
