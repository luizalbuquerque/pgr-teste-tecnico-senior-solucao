using CrDigital.Dominio.Indicadores;

namespace CrDigital.Testes.Unitarios.Dominio;

public class MetaIndicadorTestes
{
    [Fact]
    public void Resolver_ComMetaDoPeriodo_PrevaleceSobreAPadrao()
    {
        Assert.Equal(7.5, MetaIndicador.Resolver("7.5", 8));
    }

    [Fact]
    public void Resolver_SemMetaDoPeriodo_UsaPadraoDoIndicador()
    {
        Assert.Equal(8, MetaIndicador.Resolver(null, 8));
        Assert.Equal(8, MetaIndicador.Resolver("texto", 8));
    }

    [Fact]
    public void Resolver_SemNenhumaMeta_RetornaNulo()
    {
        Assert.Null(MetaIndicador.Resolver(null, null));
    }

    [Theory]
    [InlineData(null, "DIA")]
    [InlineData("", "DIA")]
    [InlineData(" mes ", "MES")]
    [InlineData("TRIMESTRE", "TRIMESTRE")]
    public void TipoPeriodo_NormalizaOuUsaPadrao(string? entrada, string esperado)
    {
        Assert.Equal(esperado, MetaIndicador.TipoPeriodo(entrada));
    }
}
