using CrDigital.Dominio.Indicadores;

namespace CrDigital.Testes.Unitarios.Dominio;

public class MedicaoTestes
{
    [Fact]
    public void SemOverride_EfetivoEhOReal()
    {
        var medicao = Medicao.Resolver(7.64, null);

        Assert.Equal(7.64, medicao.Real);
        Assert.Null(medicao.Override);
        Assert.Equal(7.64, medicao.Efetivo);
        Assert.False(medicao.TemOverride);
    }

    [Theory]
    [InlineData("5.31", 5.31)]
    [InlineData("5,31", 5.31)]
    [InlineData(" 10 ", 10)]
    public void ComOverrideNumerico_EfetivoEhOOverrideEPreservaOReal(string texto, double esperado)
    {
        var medicao = Medicao.Resolver(7.05, texto);

        Assert.Equal(7.05, medicao.Real);
        Assert.Equal(esperado, medicao.Override);
        Assert.Equal(esperado, medicao.Efetivo);
        Assert.True(medicao.TemOverride);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    public void ComOverrideInvalido_IgnoraOverride(string texto)
    {
        var medicao = Medicao.Resolver(7.05, texto);

        Assert.Null(medicao.Override);
        Assert.Equal(7.05, medicao.Efetivo);
    }

    [Fact]
    public void SemRealESemOverride_EfetivoEhNulo()
    {
        Assert.Null(Medicao.Resolver(null, null).Efetivo);
    }

    [Fact]
    public void SemRealComOverride_EfetivoEhOOverride()
    {
        Assert.Equal(3.2, Medicao.Resolver(null, "3.2").Efetivo);
    }
}
