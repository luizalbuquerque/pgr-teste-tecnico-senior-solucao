using CrDigital.Dominio.Indicadores;

namespace CrDigital.Testes.Unitarios.Dominio;

public class SemaforoTestes
{
    private const double OeeVerde = 85;
    private const double OeeAmarelo = 75;
    private const double DelayVerde = 4;
    private const double DelayAmarelo = 8;

    [Fact]
    public void Direcao_LimiteVerdeMaiorQueAmarelo_EhMaiorMelhor()
    {
        Assert.Equal(DirecaoIndicador.MaiorMelhor, Semaforo.Direcao(OeeVerde, OeeAmarelo));
    }

    [Fact]
    public void Direcao_LimiteVerdeMenorOuIgualAoAmarelo_EhMenorMelhor()
    {
        Assert.Equal(DirecaoIndicador.MenorMelhor, Semaforo.Direcao(DelayVerde, DelayAmarelo));
        Assert.Equal(DirecaoIndicador.MenorMelhor, Semaforo.Direcao(5, 5));
    }

    [Theory]
    [InlineData(90, Semaforo.Verde)]
    [InlineData(85, Semaforo.Verde)]
    [InlineData(84.99, Semaforo.Amarelo)]
    [InlineData(80, Semaforo.Amarelo)]
    [InlineData(75, Semaforo.Amarelo)]
    [InlineData(74.99, Semaforo.Vermelho)]
    [InlineData(0, Semaforo.Vermelho)]
    public void Classificar_IndicadorMaiorMelhor_RespeitaFaixas(double valor, string esperado)
    {
        Assert.Equal(esperado, Semaforo.Classificar(valor, OeeVerde, OeeAmarelo));
    }

    [Theory]
    [InlineData(0, Semaforo.Verde)]
    [InlineData(4, Semaforo.Verde)]
    [InlineData(4.01, Semaforo.Amarelo)]
    [InlineData(7.64, Semaforo.Amarelo)]
    [InlineData(8, Semaforo.Amarelo)]
    [InlineData(8.01, Semaforo.Vermelho)]
    [InlineData(13.05, Semaforo.Vermelho)]
    public void Classificar_IndicadorMenorMelhor_RespeitaFaixas(double valor, string esperado)
    {
        Assert.Equal(esperado, Semaforo.Classificar(valor, DelayVerde, DelayAmarelo));
    }

    [Fact]
    public void Classificar_SemValor_RetornaNulo()
    {
        Assert.Null(Semaforo.Classificar(null, DelayVerde, DelayAmarelo));
    }

    [Fact]
    public void Classificar_ComValor_UsaMesmaRegraDaSobrecargaNaoNula()
    {
        Assert.Equal(Semaforo.Amarelo, Semaforo.Classificar((double?)80, OeeVerde, OeeAmarelo));
    }
}
