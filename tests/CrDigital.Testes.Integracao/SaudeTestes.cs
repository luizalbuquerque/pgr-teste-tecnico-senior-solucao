using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CrDigital.Api.Configuracao;

namespace CrDigital.Testes.Integracao;

public class SaudeTestes(FabricaApi fabrica) : IClassFixture<FabricaApi>
{
    [Fact]
    public async Task Health_ComBancoDisponivel_Retorna200()
    {
        using var cliente = fabrica.CreateClient();

        var resposta = await cliente.GetAsync("/health");
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal("ok", corpo.GetProperty("status").GetString());
        Assert.Equal("cr-digital-api", corpo.GetProperty("servico").GetString());
        Assert.Equal("online", corpo.GetProperty("banco").GetString());
    }

    [Fact]
    public async Task Health_ComBancoIndisponivel_Retorna503()
    {
        using var fabricaSemBanco = fabrica.WithWebHostBuilder(construtor =>
            construtor.UseSetting(ConfiguracaoBanco.ChavePorta, "1"));
        using var cliente = fabricaSemBanco.CreateClient();

        var resposta = await cliente.GetAsync("/health");
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, resposta.StatusCode);
        Assert.Equal("erro", corpo.GetProperty("status").GetString());
        Assert.Equal("offline", corpo.GetProperty("banco").GetString());
    }
}
