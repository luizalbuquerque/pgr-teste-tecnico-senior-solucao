namespace CrDigital.Api.Configuracao;

public static class ConfiguracaoServidor
{
    public const string ChavePorta = "PORT";
    public const int PortaPadrao = 3300;

    public static string? ResolverUrl(IConfiguration configuracao)
    {
        ArgumentNullException.ThrowIfNull(configuracao);

        if (!string.IsNullOrWhiteSpace(configuracao["urls"]))
        {
            return null;
        }

        var valor = configuracao[ChavePorta];
        if (string.IsNullOrWhiteSpace(valor))
        {
            return MontarUrl(PortaPadrao);
        }

        if (int.TryParse(valor.Trim(), out var porta) && porta is > 0 and <= 65535)
        {
            return MontarUrl(porta);
        }

        throw new InvalidOperationException($"{ChavePorta} inválida: '{valor}'.");
    }

    private static string MontarUrl(int porta) => $"http://*:{porta}";
}
