using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace CrDigital.Testes.Integracao;

public class RotasDesconhecidasTestes(FabricaApi fabrica) : IClassFixture<FabricaApi>
{
    [Fact]
    public async Task RotaInexistente_Retorna404ComMensagem()
    {
        using var cliente = fabrica.CreateClient();

        var resposta = await cliente.GetAsync("/api/nao-existe");
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(corpo.GetProperty("erro").GetString()));
    }

    [Fact]
    public async Task MetodoDiferenteDeGet_Retorna405()
    {
        using var cliente = fabrica.CreateClient();

        var resposta = await cliente.PostAsync("/health", content: null);

        Assert.Equal(HttpStatusCode.MethodNotAllowed, resposta.StatusCode);
    }
}
