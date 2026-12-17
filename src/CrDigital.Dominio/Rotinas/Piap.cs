namespace CrDigital.Dominio.Rotinas;

public static class Piap
{
    private static readonly string[] StatusEncerrados = ["CONCLUIDO", "FECHADO", "RESOLVIDO"];

    public static bool EstaAberto(string? status)
    {
        var normalizado = (status ?? string.Empty).Trim().ToUpperInvariant();
        return !StatusEncerrados.Contains(normalizado);
    }

    public static bool StatusValidoParaFiltro(string? status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return false;
        }

        return status.Trim().All(c => char.IsAsciiLetterOrDigit(c) || c == '_');
    }
}
