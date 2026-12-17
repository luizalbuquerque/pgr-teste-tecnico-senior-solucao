using System.Globalization;

namespace CrDigital.Dominio.Indicadores;

public static class NumeroTexto
{
    public static bool TentarConverter(string? texto, out double valor)
    {
        valor = 0;
        if (string.IsNullOrWhiteSpace(texto))
        {
            return false;
        }

        var limpo = texto.Trim();
        if (limpo.Contains(',') && !limpo.Contains('.'))
        {
            limpo = limpo.Replace(',', '.');
        }

        if (double.TryParse(limpo, NumberStyles.Float, CultureInfo.InvariantCulture, out var convertido) && double.IsFinite(convertido))
        {
            valor = convertido;
            return true;
        }

        return false;
    }

    public static double? ConverterOuNulo(string? texto) =>
        TentarConverter(texto, out var valor) ? valor : null;
}
