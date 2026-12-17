using CrDigital.Dominio.Rotinas;

namespace CrDigital.Testes.Unitarios.Dominio;

public class RotinasTestes
{
    [Theory]
    [InlineData(false, "NAO_INICIADO", true)]
    [InlineData(false, "EM_ANDAMENTO", true)]
    [InlineData(false, "em_andamento", true)]
    [InlineData(false, null, true)]
    [InlineData(false, "CONCLUIDO", false)]
    [InlineData(false, "concluido ", false)]
    [InlineData(false, "CANCELADO", false)]
    [InlineData(true, "EM_ANDAMENTO", false)]
    public void PlanoAcao_EstaAberto(bool concluido, string? status, bool esperado)
    {
        Assert.Equal(esperado, PlanoAcao.EstaAberto(concluido, status));
    }

    [Theory]
    [InlineData("ABERTO", true)]
    [InlineData("EM_ANALISE", true)]
    [InlineData("EM_TRATATIVA", true)]
    [InlineData(null, true)]
    [InlineData("CONCLUIDO", false)]
    [InlineData("fechado", false)]
    [InlineData("RESOLVIDO", false)]
    public void Piap_EstaAberto(string? status, bool esperado)
    {
        Assert.Equal(esperado, Piap.EstaAberto(status));
    }

    [Theory]
    [InlineData("ABERTO", true)]
    [InlineData("em_tratativa", true)]
    [InlineData("STATUS2", true)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    [InlineData("ABERTO OR 1=1", false)]
    [InlineData("x'; DROP TABLE piap; --", false)]
    public void Piap_StatusValidoParaFiltro(string status, bool esperado)
    {
        Assert.Equal(esperado, Piap.StatusValidoParaFiltro(status));
    }
}
