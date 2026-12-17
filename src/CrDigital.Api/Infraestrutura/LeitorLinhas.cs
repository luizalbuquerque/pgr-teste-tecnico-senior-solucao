using System.Data.Common;

namespace CrDigital.Api.Infraestrutura;

public static class LeitorLinhas
{
    public static string? TextoOuNulo(this DbDataReader leitor, string coluna)
    {
        var indice = leitor.GetOrdinal(coluna);
        return leitor.IsDBNull(indice) ? null : leitor.GetString(indice);
    }

    public static string Texto(this DbDataReader leitor, string coluna, string padrao = "") =>
        leitor.TextoOuNulo(coluna) ?? padrao;

    public static int Inteiro(this DbDataReader leitor, string coluna)
    {
        var indice = leitor.GetOrdinal(coluna);
        if (leitor.IsDBNull(indice))
        {
            return 0;
        }

        return leitor.GetFieldType(indice) switch
        {
            var tipo when tipo == typeof(short) => leitor.GetInt16(indice),
            var tipo when tipo == typeof(long) => checked((int)leitor.GetInt64(indice)),
            _ => leitor.GetInt32(indice),
        };
    }

    public static long Longo(this DbDataReader leitor, string coluna) =>
        leitor.LongoOuNulo(coluna) ?? 0;

    public static long? LongoOuNulo(this DbDataReader leitor, string coluna)
    {
        var indice = leitor.GetOrdinal(coluna);
        if (leitor.IsDBNull(indice))
        {
            return null;
        }

        return leitor.GetFieldType(indice) == typeof(int) ? leitor.GetInt32(indice) : leitor.GetInt64(indice);
    }

    public static double? DuploOuNulo(this DbDataReader leitor, string coluna)
    {
        var indice = leitor.GetOrdinal(coluna);
        return leitor.IsDBNull(indice) ? null : leitor.GetDouble(indice);
    }

    public static bool Booleano(this DbDataReader leitor, string coluna)
    {
        var indice = leitor.GetOrdinal(coluna);
        return !leitor.IsDBNull(indice) && leitor.GetBoolean(indice);
    }

    public static DateOnly? DataOuNulo(this DbDataReader leitor, string coluna)
    {
        var indice = leitor.GetOrdinal(coluna);
        return leitor.IsDBNull(indice) ? null : leitor.GetFieldValue<DateOnly>(indice);
    }

    public static DateTime? DataHoraOuNulo(this DbDataReader leitor, string coluna)
    {
        var indice = leitor.GetOrdinal(coluna);
        return leitor.IsDBNull(indice) ? null : leitor.GetDateTime(indice);
    }
}
