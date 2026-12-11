using Npgsql;

namespace CrDigital.Api.Configuracao;

public sealed class ConfiguracaoBanco
{
    public const string ChaveHost = "PGR_DB_HOST";
    public const string ChavePorta = "PGR_DB_PORT";
    public const string ChaveBanco = "PGR_DB_NAME";
    public const string ChaveUsuario = "PGR_DB_USER";
    public const string ChaveSenha = "PGR_DB_PASSWORD";

    public string Host { get; }
    public int Porta { get; }
    public string Banco { get; }
    public string Usuario { get; }
    public string Senha { get; }

    private ConfiguracaoBanco(string host, int porta, string banco, string usuario, string senha)
    {
        Host = host;
        Porta = porta;
        Banco = banco;
        Usuario = usuario;
        Senha = senha;
    }

    public static ConfiguracaoBanco De(IConfiguration configuracao)
    {
        ArgumentNullException.ThrowIfNull(configuracao);

        return new ConfiguracaoBanco(
            LerTexto(configuracao, ChaveHost, "localhost"),
            LerPorta(configuracao),
            LerTexto(configuracao, ChaveBanco, "pgr_teste"),
            LerTexto(configuracao, ChaveUsuario, "pgr_dev"),
            LerTexto(configuracao, ChaveSenha, "pgr_dev_password"));
    }

    public string MontarConnectionString()
    {
        var construtor = new NpgsqlConnectionStringBuilder
        {
            Host = Host,
            Port = Porta,
            Database = Banco,
            Username = Usuario,
            Password = Senha,
            ApplicationName = "cr-digital-api",
            Pooling = true,
            MinPoolSize = 2,
            MaxPoolSize = 50,
            Timeout = 5,
            CommandTimeout = 15,
        };

        return construtor.ConnectionString;
    }

    public override string ToString() => $"{Usuario}@{Host}:{Porta}/{Banco}";

    private static string LerTexto(IConfiguration configuracao, string chave, string padrao)
    {
        var valor = configuracao[chave];
        return string.IsNullOrWhiteSpace(valor) ? padrao : valor.Trim();
    }

    private static int LerPorta(IConfiguration configuracao)
    {
        var valor = configuracao[ChavePorta];
        if (string.IsNullOrWhiteSpace(valor))
        {
            return 55432;
        }

        if (int.TryParse(valor.Trim(), out var porta) && porta is > 0 and <= 65535)
        {
            return porta;
        }

        throw new InvalidOperationException($"{ChavePorta} inválida: '{valor}'.");
    }
}
