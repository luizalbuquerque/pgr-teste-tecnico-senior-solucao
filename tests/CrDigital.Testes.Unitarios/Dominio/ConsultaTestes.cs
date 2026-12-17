using CrDigital.Dominio.Consulta;

namespace CrDigital.Testes.Unitarios.Dominio;

public class ConsultaTestes
{
    [Fact]
    public void Paginacao_SemParametros_UsaPrimeiraPaginaETamanhoPadrao()
    {
        Assert.True(Paginacao.TentarCriar(null, null, 12, out var paginacao, out var erro));

        Assert.Equal(1, paginacao.Pagina);
        Assert.Equal(12, paginacao.Tamanho);
        Assert.Equal(0, paginacao.Deslocamento);
        Assert.Equal(string.Empty, erro);
    }

    [Fact]
    public void Paginacao_ComParametros_CalculaDeslocamento()
    {
        Assert.True(Paginacao.TentarCriar(" 3 ", "5", 12, out var paginacao, out _));

        Assert.Equal(3, paginacao.Pagina);
        Assert.Equal(5, paginacao.Tamanho);
        Assert.Equal(10, paginacao.Deslocamento);
    }

    [Theory]
    [InlineData("0", null)]
    [InlineData("-1", null)]
    [InlineData("abc", null)]
    [InlineData(null, "0")]
    [InlineData(null, "101")]
    [InlineData(null, "x")]
    public void Paginacao_Invalida_RetornaErroDescritivo(string? pagina, string? tamanho)
    {
        Assert.False(Paginacao.TentarCriar(pagina, tamanho, 12, out _, out var erro));
        Assert.Contains("inválid", erro);
    }

    [Theory]
    [InlineData("1", 1)]
    [InlineData(" 42 ", 42)]
    [InlineData("9999999999", 9999999999)]
    public void Identificador_Valido(string texto, long esperado)
    {
        Assert.True(Identificador.TentarInterpretar(texto, out var valor));
        Assert.Equal(esperado, valor);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("abc")]
    [InlineData("1.5")]
    [InlineData("1 OR 1=1")]
    public void Identificador_Invalido(string? texto)
    {
        Assert.False(Identificador.TentarInterpretar(texto, out var valor));
        Assert.Equal(0, valor);
    }

    [Fact]
    public void Identificador_Inteiro_RejeitaAcimaDoLimite()
    {
        Assert.False(Identificador.TentarInterpretarInteiro("2147483648", out _));
        Assert.True(Identificador.TentarInterpretarInteiro("2147483647", out var valor));
        Assert.Equal(int.MaxValue, valor);
    }

    [Theory]
    [InlineData(null, 10)]
    [InlineData("", 10)]
    [InlineData("1", 1)]
    [InlineData("30", 30)]
    public void Janela_ValidaOuPadrao(string? texto, int esperado)
    {
        Assert.True(Identificador.TentarInterpretarJanela(texto, 10, 1, 30, out var valor));
        Assert.Equal(esperado, valor);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("31")]
    [InlineData("x")]
    public void Janela_ForaDaFaixa_Falha(string texto)
    {
        Assert.False(Identificador.TentarInterpretarJanela(texto, 10, 1, 30, out _));
    }
}
