using CrDigital.Api.Configuracao;
using Microsoft.Extensions.Configuration;

namespace CrDigital.Testes.Unitarios.Configuracao;

public class ConfiguracaoServidorTestes
{
    [Fact]
    public void SemPort_UsaPortaPadraoDoAmbienteDeReferencia()
    {
        Assert.Equal("http://*:3300", ConfiguracaoServidor.ResolverUrl(Montar()));
    }

    [Fact]
    public void ComPort_UsaPortaInformada()
    {
        Assert.Equal("http://*:3301", ConfiguracaoServidor.ResolverUrl(Montar(("PORT", " 3301 "))));
    }

    [Fact]
    public void ComUrlsDefinida_NaoSobrescreve()
    {
        Assert.Null(ConfiguracaoServidor.ResolverUrl(Montar(("urls", "http://localhost:9000"), ("PORT", "3301"))));
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("0")]
    [InlineData("65536")]
    public void PortInvalida_LancaErro(string porta)
    {
        var erro = Assert.Throws<InvalidOperationException>(
            () => ConfiguracaoServidor.ResolverUrl(Montar(("PORT", porta))));

        Assert.Contains("PORT", erro.Message);
    }

    private static IConfiguration Montar(params (string Chave, string? Valor)[] valores) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(valores.Select(v => new KeyValuePair<string, string?>(v.Chave, v.Valor)))
            .Build();
}
