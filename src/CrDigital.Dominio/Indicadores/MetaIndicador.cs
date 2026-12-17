namespace CrDigital.Dominio.Indicadores;

public static class MetaIndicador
{
    public const string TipoPeriodoPadrao = "DIA";

    public static double? Resolver(string? valorMetaPeriodo, double? metaPadraoIndicador) =>
        NumeroTexto.ConverterOuNulo(valorMetaPeriodo) ?? metaPadraoIndicador;

    public static string TipoPeriodo(string? tipoPeriodo) =>
        string.IsNullOrWhiteSpace(tipoPeriodo) ? TipoPeriodoPadrao : tipoPeriodo.Trim().ToUpperInvariant();
}
