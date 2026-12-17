using CrDigital.Api.Configuracao;
using CrDigital.Api.Infraestrutura.Leitura;
using Npgsql;

namespace CrDigital.Api.Infraestrutura;

public static class ExtensoesBanco
{
    public static IServiceCollection AdicionarBanco(this IServiceCollection servicos)
    {
        servicos.AddSingleton(provedor =>
        {
            var configuracao = ConfiguracaoBanco.De(provedor.GetRequiredService<IConfiguration>());
            var construtor = new NpgsqlDataSourceBuilder(configuracao.MontarConnectionString());
            construtor.UseLoggerFactory(provedor.GetRequiredService<ILoggerFactory>());
            return construtor.Build();
        });

        servicos.AddSingleton<RepositorioReunioes>();
        servicos.AddSingleton<RepositorioDashboard>();
        servicos.AddSingleton<RepositorioPiaps>();
        servicos.AddSingleton<RepositorioEscalonamentos>();

        return servicos;
    }
}
