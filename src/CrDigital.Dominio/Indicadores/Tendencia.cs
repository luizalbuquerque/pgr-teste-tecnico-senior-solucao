using System.Text.Json;

namespace CrDigital.Dominio.Indicadores;

public static class Tendencia
{
    public const string Estavel = "ESTAVEL";
    public const string Melhora = "MELHORA";
    public const string Queda = "QUEDA";
    public const double VariacaoMinima = 0.35;

    public static string? DoJson(string? kpiJson)
    {
        if (string.IsNullOrWhiteSpace(kpiJson))
        {
            return null;
        }

        try
        {
            using var documento = JsonDocument.Parse(kpiJson);
            if (documento.RootElement.ValueKind != JsonValueKind.Object)
            {
                return null;
            }

            foreach (var chave in new[] { "tendencia", "trend" })
            {
                if (documento.RootElement.TryGetProperty(chave, out var propriedade)
                    && propriedade.ValueKind == JsonValueKind.String)
                {
                    var valor = propriedade.GetString();
                    if (!string.IsNullOrWhiteSpace(valor))
                    {
                        return valor.Trim().ToUpperInvariant();
                    }
                }
            }
        }
        catch (JsonException)
        {
            return null;
        }

        return null;
    }

    public static string Comparar(double atual, double? anterior, DirecaoIndicador direcao)
    {
        if (!anterior.HasValue)
        {
            return Estavel;
        }

        var diferenca = atual - anterior.Value;
        if (Math.Abs(diferenca) < VariacaoMinima)
        {
            return Estavel;
        }

        var melhorou = direcao == DirecaoIndicador.MaiorMelhor ? diferenca > 0 : diferenca < 0;
        return melhorou ? Melhora : Queda;
    }

    public static string Resolver(string? kpiJson, double oeeAtual, double? oeeAnterior) =>
        DoJson(kpiJson) ?? Comparar(oeeAtual, oeeAnterior, DirecaoIndicador.MaiorMelhor);
}
