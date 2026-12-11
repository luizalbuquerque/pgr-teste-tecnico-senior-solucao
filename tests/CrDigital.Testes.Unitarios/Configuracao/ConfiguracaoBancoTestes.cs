using CrDigital.Api.Configuracao;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace CrDigital.Testes.Unitarios.Configuracao;

public class ConfiguracaoBancoTestes
{
    [Fact]
    public void SemVariaveis_UsaPadroesDoAmbienteDeReferencia()
    {
        var configuracao = ConfiguracaoBanco.De(Montar());

        Assert.Equal("localhost", configuracao.Host);
        Assert.Equal(55432, configuracao.Porta);
        Assert.Equal("pgr_teste", configuracao.Banco);
        Assert.Equal("pgr_dev", configuracao.Usuario);
        Assert.Equal("pgr_dev_password", configuracao.Senha);
    }

    [Fact]
    public void ComVariaveis_UsaValoresInformados()
    {
        var configuracao = ConfiguracaoBanco.De(Montar(
            (ConfiguracaoBanco.ChaveHost, " db.interno "),
            (ConfiguracaoBanco.ChavePorta, "6543"),
            (ConfiguracaoBanco.ChaveBanco, "outro_banco"),
            (ConfiguracaoBanco.ChaveUsuario, "leitor"),
            (ConfiguracaoBanco.ChaveSenha, "segredo")));

        Assert.Equal("db.interno", configuracao.Host);
        Assert.Equal(6543, configuracao.Porta);
        Assert.Equal("outro_banco", configuracao.Banco);
        Assert.Equal("leitor", configuracao.Usuario);
        Assert.Equal("segredo", configuracao.Senha);
    }

    [Fact]
    public void ValorEmBranco_UsaPadrao()
    {
        var configuracao = ConfiguracaoBanco.De(Montar(
            (ConfiguracaoBanco.ChaveHost, "   "),
            (ConfiguracaoBanco.ChavePorta, "")));

        Assert.Equal("localhost", configuracao.Host);
        Assert.Equal(55432, configuracao.Porta);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("70000")]
    public void PortaInvalida_LancaErroComNomeDaVariavel(string porta)
    {
        var erro = Assert.Throws<InvalidOperationException>(
            () => ConfiguracaoBanco.De(Montar((ConfiguracaoBanco.ChavePorta, porta))));

        Assert.Contains(ConfiguracaoBanco.ChavePorta, erro.Message);
    }

    [Fact]
    public void ConnectionString_UsaPoolDeConexoesEDadosInformados()
    {
        var configuracao = ConfiguracaoBanco.De(Montar(
            (ConfiguracaoBanco.ChaveHost, "db.interno"),
            (ConfiguracaoBanco.ChavePorta, "6543")));

        var construtor = new NpgsqlConnectionStringBuilder(configuracao.MontarConnectionString());

        Assert.True(construtor.Pooling);
        Assert.True(construtor.MaxPoolSize > 1);
        Assert.Equal("db.interno", construtor.Host);
        Assert.Equal(6543, construtor.Port);
        Assert.Equal("pgr_teste", construtor.Database);
    }

    [Fact]
    public void ToString_NaoExpoeSenha()
    {
        var configuracao = ConfiguracaoBanco.De(Montar((ConfiguracaoBanco.ChaveSenha, "segredo")));

        Assert.DoesNotContain("segredo", configuracao.ToString());
    }

    [Fact]
    public void ConfiguracaoNula_LancaArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => ConfiguracaoBanco.De(null!));
    }

    private static IConfiguration Montar(params (string Chave, string? Valor)[] valores) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(valores.Select(v => new KeyValuePair<string, string?>(v.Chave, v.Valor)))
            .Build();
}
