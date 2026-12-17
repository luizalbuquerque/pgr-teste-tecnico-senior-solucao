using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace CrDigital.Testes.Integracao;

public class OcorrenciasTestes(FabricaApi fabrica) : IClassFixture<FabricaApi>
{
    [Fact]
    public async Task Piaps_SemFiltro_RetornaPaginaPadraoComAutorEscalonamentosEComentarios()
    {
        using var cliente = fabrica.CreateClient();

        var corpo = await cliente.GetFromJsonAsync<JsonElement>("/api/piaps");
        var itens = corpo.GetProperty("itens").EnumerateArray().ToList();
        var primeiro = itens[0];

        Assert.Equal(8000, corpo.GetProperty("total").GetInt64());
        Assert.Equal(12, itens.Count);
        Assert.Equal(1, primeiro.GetProperty("id").GetInt64());
        Assert.Equal(65, primeiro.GetProperty("criado_por").GetProperty("id").GetInt32());
        Assert.True(primeiro.GetProperty("suporte_solicitado").GetBoolean());
        Assert.True(primeiro.GetProperty("aberto").GetBoolean());
        Assert.Equal(1, primeiro.GetProperty("escalonamentos").GetArrayLength());
        Assert.Equal(2, primeiro.GetProperty("comentarios").GetArrayLength());
        Assert.All(itens, i => Assert.True(i.GetProperty("comentarios").GetArrayLength() <= 5));
    }

    [Fact]
    public async Task Piaps_ComentariosOrdenadosDoMaisRecente()
    {
        using var cliente = fabrica.CreateClient();

        var corpo = await cliente.GetFromJsonAsync<JsonElement>("/api/piaps?tamanho=1");
        var datas = corpo.GetProperty("itens")[0].GetProperty("comentarios").EnumerateArray()
            .Select(c => c.GetProperty("criado_em").GetString()!)
            .ToList();

        Assert.Equal(datas.OrderByDescending(d => d).ToList(), datas);
    }

    [Fact]
    public async Task Piaps_ComFiltros_RestringeStatusETop3()
    {
        using var cliente = fabrica.CreateClient();

        var corpo = await cliente.GetFromJsonAsync<JsonElement>("/api/piaps?status=aberto&top3=true&tamanho=30");
        var itens = corpo.GetProperty("itens").EnumerateArray().ToList();

        Assert.NotEmpty(itens);
        Assert.True(corpo.GetProperty("total").GetInt64() < 8000);
        Assert.All(itens, i =>
        {
            Assert.Equal("ABERTO", i.GetProperty("status").GetString());
            Assert.True(i.GetProperty("top3").GetBoolean());
        });
    }

    [Fact]
    public async Task Piaps_StatusConcluido_MarcaComoNaoAberto()
    {
        using var cliente = fabrica.CreateClient();

        var corpo = await cliente.GetFromJsonAsync<JsonElement>("/api/piaps?status=CONCLUIDO&tamanho=5");

        Assert.All(corpo.GetProperty("itens").EnumerateArray(), i => Assert.False(i.GetProperty("aberto").GetBoolean()));
    }

    [Theory]
    [InlineData("/api/piaps?status=ABERTO%20OR%201=1")]
    [InlineData("/api/piaps?top3=talvez")]
    [InlineData("/api/piaps?pagina=x")]
    public async Task Piaps_ParametroInvalido_Retorna400(string rota)
    {
        using var cliente = fabrica.CreateClient();

        var resposta = await cliente.GetAsync(rota);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }

    [Fact]
    public async Task Escalonamentos_SemFiltro_RetornaPaginaPadraoComResumoDoPiap()
    {
        using var cliente = fabrica.CreateClient();

        var corpo = await cliente.GetFromJsonAsync<JsonElement>("/api/escalonamentos");
        var itens = corpo.GetProperty("itens").EnumerateArray().ToList();
        var primeiro = itens[0];

        Assert.Equal(13223, corpo.GetProperty("total").GetInt64());
        Assert.Equal(15, itens.Count);
        Assert.Equal(1, primeiro.GetProperty("id").GetInt64());
        Assert.Equal(1, primeiro.GetProperty("piap_id").GetInt64());
        Assert.Equal(JsonValueKind.Null, primeiro.GetProperty("escalonamento_anterior").ValueKind);
        Assert.Equal(1, primeiro.GetProperty("profundidade_cadeia").GetInt32());
        Assert.Equal(5, primeiro.GetProperty("piap_resumo").GetProperty("planta_id").GetInt32());
    }

    [Fact]
    public async Task Escalonamentos_ComVinculoAnterior_NavegaACadeia()
    {
        using var cliente = fabrica.CreateClient();

        var corpo = await cliente.GetFromJsonAsync<JsonElement>("/api/escalonamentos?pagina=5&tamanho=1");
        var item = corpo.GetProperty("itens")[0];
        var anterior = item.GetProperty("escalonamento_anterior");

        Assert.Equal(5, item.GetProperty("id").GetInt64());
        Assert.Equal(4, item.GetProperty("campo_escalonado_id").GetInt64());
        Assert.Equal(4, anterior.GetProperty("id").GetInt64());
        Assert.Equal("N3", anterior.GetProperty("nivel_origem").GetString());
        Assert.Equal("N4", anterior.GetProperty("nivel_destino").GetString());
        Assert.Equal(2, item.GetProperty("profundidade_cadeia").GetInt32());
        Assert.Equal("ESCALONAMENTO_DIRETO", item.GetProperty("tipo_movimento").GetString());
    }

    [Fact]
    public async Task Escalonamentos_ComFiltros_RestringeOrigemEDestino()
    {
        using var cliente = fabrica.CreateClient();

        var corpo = await cliente.GetFromJsonAsync<JsonElement>("/api/escalonamentos?nivelOrigem=n3&nivelDestino=N4&tamanho=25");
        var itens = corpo.GetProperty("itens").EnumerateArray().ToList();

        Assert.NotEmpty(itens);
        Assert.All(itens, i =>
        {
            Assert.Equal("N3", i.GetProperty("nivel_origem").GetString());
            Assert.Equal("N4", i.GetProperty("nivel_destino").GetString());
        });
    }

    [Theory]
    [InlineData("/api/escalonamentos?nivelOrigem=N7")]
    [InlineData("/api/escalonamentos?nivelDestino=X")]
    [InlineData("/api/escalonamentos?tamanho=0")]
    public async Task Escalonamentos_ParametroInvalido_Retorna400(string rota)
    {
        using var cliente = fabrica.CreateClient();

        var resposta = await cliente.GetAsync(rota);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }
}
