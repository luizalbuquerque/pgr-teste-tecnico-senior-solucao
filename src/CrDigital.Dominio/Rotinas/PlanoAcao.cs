namespace CrDigital.Dominio.Rotinas;

public static class PlanoAcao
{
    public const string Concluido = "CONCLUIDO";
    public const string Cancelado = "CANCELADO";

    public static bool EstaAberto(bool concluido, string? status)
    {
        if (concluido)
        {
            return false;
        }

        var normalizado = (status ?? string.Empty).Trim().ToUpperInvariant();
        return normalizado != Concluido && normalizado != Cancelado;
    }
}
