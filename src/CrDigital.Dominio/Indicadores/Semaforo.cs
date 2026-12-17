namespace CrDigital.Dominio.Indicadores;

public static class Semaforo
{
    public const string Verde = "VERDE";
    public const string Amarelo = "AMARELO";
    public const string Vermelho = "VERMELHO";

    public static DirecaoIndicador Direcao(double limiteVerde, double limiteAmarelo) =>
        limiteVerde > limiteAmarelo ? DirecaoIndicador.MaiorMelhor : DirecaoIndicador.MenorMelhor;

    public static string Classificar(double valor, double limiteVerde, double limiteAmarelo)
    {
        if (Direcao(limiteVerde, limiteAmarelo) == DirecaoIndicador.MaiorMelhor)
        {
            if (valor >= limiteVerde)
            {
                return Verde;
            }

            return valor >= limiteAmarelo ? Amarelo : Vermelho;
        }

        if (valor <= limiteVerde)
        {
            return Verde;
        }

        return valor <= limiteAmarelo ? Amarelo : Vermelho;
    }

    public static string? Classificar(double? valor, double limiteVerde, double limiteAmarelo) =>
        valor.HasValue ? Classificar(valor.Value, limiteVerde, limiteAmarelo) : null;
}

public enum DirecaoIndicador
{
    MenorMelhor,
    MaiorMelhor,
}
