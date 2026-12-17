using CrDigital.Dominio.Hierarquia;

namespace CrDigital.Testes.Unitarios.Dominio;

public class NivelTestes
{
    [Theory]
    [InlineData("N1", "N1")]
    [InlineData(" n3 ", "N3")]
    [InlineData("n5", "N5")]
    public void TentarNormalizar_AceitaN1aN5SemDistinguirCaixa(string entrada, string esperado)
    {
        Assert.True(Nivel.TentarNormalizar(entrada, out var nivel));
        Assert.Equal(esperado, nivel);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("N0")]
    [InlineData("N6")]
    [InlineData("N10")]
    [InlineData("X1")]
    public void TentarNormalizar_RejeitaForaDaFaixa(string? entrada)
    {
        Assert.False(Nivel.TentarNormalizar(entrada, out var nivel));
        Assert.Equal(string.Empty, nivel);
    }

    [Theory]
    [InlineData("N1", 1)]
    [InlineData("N5", 5)]
    [InlineData("N9", 0)]
    [InlineData(null, 0)]
    public void Ordem_ConverteParaInteiroOuZero(string? nivel, int esperado)
    {
        Assert.Equal(esperado, Nivel.Ordem(nivel));
    }

    [Theory]
    [InlineData("N1", "N2", TipoMovimento.Direto)]
    [InlineData("N4", "N5", TipoMovimento.Direto)]
    [InlineData("N1", "N3", TipoMovimento.Acelerado)]
    [InlineData("N1", "N4", TipoMovimento.Emergencial)]
    [InlineData("N1", "N5", TipoMovimento.Emergencial)]
    [InlineData("N3", "N3", TipoMovimento.ReaberturaMesmoNivel)]
    [InlineData("N4", "N2", TipoMovimento.DevolucaoNivelInferior)]
    [InlineData("N9", "N2", TipoMovimento.Indefinido)]
    [InlineData(null, "N2", TipoMovimento.Indefinido)]
    public void ClassificarSalto_CobreTodosOsMovimentos(string? origem, string destino, string esperado)
    {
        Assert.Equal(esperado, Nivel.ClassificarSalto(origem, destino));
    }
}
