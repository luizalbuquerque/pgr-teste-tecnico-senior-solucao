namespace CrDigital.Dominio.Hierarquia;

public static class Nivel
{
    public static readonly IReadOnlyList<string> Validos = ["N1", "N2", "N3", "N4", "N5"];

    public static bool TentarNormalizar(string? texto, out string nivel)
    {
        nivel = string.Empty;
        if (string.IsNullOrWhiteSpace(texto))
        {
            return false;
        }

        var limpo = texto.Trim().ToUpperInvariant();
        if (!Validos.Contains(limpo))
        {
            return false;
        }

        nivel = limpo;
        return true;
    }

    public static int Ordem(string? nivel) =>
        TentarNormalizar(nivel, out var normalizado) ? normalizado[1] - '0' : 0;

    public static string ClassificarSalto(string? origem, string? destino)
    {
        var ordemOrigem = Ordem(origem);
        var ordemDestino = Ordem(destino);

        if (ordemOrigem == 0 || ordemDestino == 0)
        {
            return TipoMovimento.Indefinido;
        }

        var salto = ordemDestino - ordemOrigem;
        return salto switch
        {
            1 => TipoMovimento.Direto,
            2 => TipoMovimento.Acelerado,
            > 2 => TipoMovimento.Emergencial,
            0 => TipoMovimento.ReaberturaMesmoNivel,
            _ => TipoMovimento.DevolucaoNivelInferior,
        };
    }
}

public static class TipoMovimento
{
    public const string Direto = "ESCALONAMENTO_DIRETO";
    public const string Acelerado = "ESCALONAMENTO_ACELERADO";
    public const string Emergencial = "ESCALONAMENTO_EMERGENCIAL";
    public const string ReaberturaMesmoNivel = "REABERTURA_MESMO_NIVEL";
    public const string DevolucaoNivelInferior = "DEVOLUCAO_NIVEL_INFERIOR";
    public const string Indefinido = "INDEFINIDO";
}
