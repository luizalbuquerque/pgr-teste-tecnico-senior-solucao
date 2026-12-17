using CrDigital.Dominio.Indicadores;

namespace CrDigital.Testes.Unitarios.Dominio;

public class NumeroTextoTestes
{
    [Theory]
    [InlineData("8", 8)]
    [InlineData("2.5", 2.5)]
    [InlineData("2,5", 2.5)]
    [InlineData("-1.25", -1.25)]
    [InlineData("1e2", 100)]
    public void TentarConverter_TextosValidos(string texto, double esperado)
    {
        Assert.True(NumeroTexto.TentarConverter(texto, out var valor));
        Assert.Equal(esperado, valor);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("abc")]
    [InlineData("1.000,50")]
    [InlineData("NaN")]
    public void TentarConverter_TextosInvalidos_RetornaFalsoEZero(string? texto)
    {
        Assert.False(NumeroTexto.TentarConverter(texto, out var valor));
        Assert.Equal(0, valor);
    }

    [Fact]
    public void ConverterOuNulo_RetornaNuloQuandoInvalido()
    {
        Assert.Null(NumeroTexto.ConverterOuNulo("x"));
        Assert.Equal(4.2, NumeroTexto.ConverterOuNulo("4.2"));
    }
}
