using CrDigital.Dominio.Indicadores;

namespace CrDigital.Testes.Unitarios.Dominio;

public class TendenciaTestes
{
    [Theory]
    [InlineData("{\"oee\": 84.2, \"tendencia\": \"MELHORA\"}", "MELHORA")]
    [InlineData("{\"trend\": \"queda\"}", "QUEDA")]
    [InlineData("{\"tendencia\": \" estavel \"}", "ESTAVEL")]
    public void DoJson_LeChaveTendenciaOuTrend(string json, string esperado)
    {
        Assert.Equal(esperado, Tendencia.DoJson(json));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("{}")]
    [InlineData("{\"tendencia\": \"\"}")]
    [InlineData("{\"tendencia\": 5}")]
    [InlineData("[1,2]")]
    [InlineData("{json quebrado")]
    public void DoJson_SemTendenciaOuJsonInvalido_RetornaNulo(string? json)
    {
        Assert.Null(Tendencia.DoJson(json));
    }

    [Theory]
    [InlineData(80, 79.9, Tendencia.Estavel)]
    [InlineData(80, 79, Tendencia.Melhora)]
    [InlineData(78, 79, Tendencia.Queda)]
    public void Comparar_MaiorMelhor(double atual, double anterior, string esperado)
    {
        Assert.Equal(esperado, Tendencia.Comparar(atual, anterior, DirecaoIndicador.MaiorMelhor));
    }

    [Theory]
    [InlineData(5, 6, Tendencia.Melhora)]
    [InlineData(6, 5, Tendencia.Queda)]
    public void Comparar_MenorMelhor(double atual, double anterior, string esperado)
    {
        Assert.Equal(esperado, Tendencia.Comparar(atual, anterior, DirecaoIndicador.MenorMelhor));
    }

    [Fact]
    public void Comparar_SemAnterior_EhEstavel()
    {
        Assert.Equal(Tendencia.Estavel, Tendencia.Comparar(80, null, DirecaoIndicador.MaiorMelhor));
    }

    [Fact]
    public void Resolver_PrefereJsonEUsaSerieComoReserva()
    {
        Assert.Equal("QUEDA", Tendencia.Resolver("{\"tendencia\":\"QUEDA\"}", 90, 80));
        Assert.Equal(Tendencia.Melhora, Tendencia.Resolver(null, 90, 80));
    }
}
