namespace CrDigital.Dominio.Consulta;

public static class Identificador
{
    public static bool TentarInterpretar(string? texto, out long valor)
    {
        valor = 0;
        if (string.IsNullOrWhiteSpace(texto))
        {
            return false;
        }

        var limpo = texto.Trim();
        return limpo.All(char.IsAsciiDigit) && long.TryParse(limpo, out valor) && valor > 0;
    }

    public static bool TentarInterpretarInteiro(string? texto, out int valor)
    {
        valor = 0;
        if (!TentarInterpretar(texto, out var longo) || longo > int.MaxValue)
        {
            return false;
        }

        valor = (int)longo;
        return true;
    }

    public static bool TentarInterpretarJanela(string? texto, int padrao, int minimo, int maximo, out int valor)
    {
        valor = padrao;
        if (string.IsNullOrWhiteSpace(texto))
        {
            return true;
        }

        if (!int.TryParse(texto.Trim(), out var informado) || informado < minimo || informado > maximo)
        {
            return false;
        }

        valor = informado;
        return true;
    }
}
