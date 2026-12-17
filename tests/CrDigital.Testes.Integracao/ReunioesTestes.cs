using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace CrDigital.Testes.Integracao;

public class ReunioesTestes(FabricaApi fabrica) : IClassFixture<FabricaApi>
{
    [Fact]
    public async Task Listar_SemFiltro_RetornaPaginaPadraoDe12ComTotalGeral()
    {
        using var cliente = fabrica.CreateClient();

        var corpo = await cliente.GetFromJsonAsync<JsonElement>("/api/reunioes");

        Assert.Equal(20000, corpo.GetProperty("total").GetInt64());
        Assert.Equal(1, corpo.GetProperty("pagina").GetInt32());
        Assert.Equal(12, corpo.GetProperty("tamanho").GetInt32());
        Assert.Equal(12, corpo.GetProperty("itens").GetArrayLength());
    }

    [Fact]
    public async Task Listar_PrimeiroItem_ReproduzConsolidacaoDaReferencia()
    {
        using var cliente = fabrica.CreateClient();

        var corpo = await cliente.GetFromJsonAsync<JsonElement>("/api/reunioes?tamanho=1");
        var item = corpo.GetProperty("itens")[0];

        Assert.Equal(1, item.GetProperty("id").GetInt64());
        Assert.Equal("Unidade Industrial Beta (PL-02)", item.GetProperty("planta_nome").GetString());
        Assert.Equal("N4", item.GetProperty("nivel").GetString());
        Assert.Equal("2026-02-13", item.GetProperty("data_reuniao").GetString());
        Assert.Equal(953, item.GetProperty("campo_timer_segundos").GetInt32());
        Assert.Equal(4, item.GetProperty("total_participantes").GetInt32());
        Assert.Equal(4, item.GetProperty("total_presentes").GetInt32());
        Assert.Equal(0, item.GetProperty("total_piaps").GetInt32());
        Assert.Equal(0, item.GetProperty("total_planos_abertos").GetInt32());
    }

    [Fact]
    public async Task Listar_ComPaginacao_RetornaIdsDaSegundaPagina()
    {
        using var cliente = fabrica.CreateClient();

        var corpo = await cliente.GetFromJsonAsync<JsonElement>("/api/reunioes?pagina=2&tamanho=5");
        var ids = corpo.GetProperty("itens").EnumerateArray().Select(i => i.GetProperty("id").GetInt64()).ToList();

        Assert.Equal([6, 7, 8, 9, 10], ids);
    }

    [Fact]
    public async Task Listar_ComFiltros_RestringePlantaENivel()
    {
        using var cliente = fabrica.CreateClient();

        var corpo = await cliente.GetFromJsonAsync<JsonElement>("/api/reunioes?plantaId=2&nivel=n4&tamanho=20");
        var itens = corpo.GetProperty("itens").EnumerateArray().ToList();

        Assert.NotEmpty(itens);
        Assert.True(corpo.GetProperty("total").GetInt64() < 20000);
        Assert.All(itens, i =>
        {
            Assert.Equal(2, i.GetProperty("planta_id").GetInt32());
            Assert.Equal("N4", i.GetProperty("nivel").GetString());
        });
    }

    [Theory]
    [InlineData("/api/reunioes?plantaId=abc")]
    [InlineData("/api/reunioes?plantaId=-1")]
    [InlineData("/api/reunioes?nivel=N9")]
    [InlineData("/api/reunioes?pagina=0")]
    [InlineData("/api/reunioes?tamanho=500")]
    public async Task Listar_ParametroInvalido_Retorna400ComMensagem(string rota)
    {
        using var cliente = fabrica.CreateClient();

        var resposta = await cliente.GetAsync(rota);
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Contains("inválid", corpo.GetProperty("erro").GetString());
    }

    [Fact]
    public async Task Resumo_ReuniaoExistente_AgregaTodosOsBlocos()
    {
        using var cliente = fabrica.CreateClient();

        var corpo = await cliente.GetFromJsonAsync<JsonElement>("/api/reunioes/1/resumo");
        var reuniao = corpo.GetProperty("reuniao");

        Assert.Equal(1, reuniao.GetProperty("id").GetInt64());
        Assert.Equal("PL-02", reuniao.GetProperty("planta").GetProperty("codigo").GetString());
        Assert.Equal(1228, corpo.GetProperty("tempo_total_pilares_segundos").GetInt32());
        Assert.Equal(4, corpo.GetProperty("total_presentes").GetInt32());
        Assert.Equal(0, corpo.GetProperty("total_ausentes").GetInt32());
        Assert.Equal(4, corpo.GetProperty("participantes").GetArrayLength());
        Assert.Equal(6, corpo.GetProperty("pilares").GetArrayLength());
        Assert.Equal(4, corpo.GetProperty("indicadores").GetArrayLength());
        Assert.Equal(2, corpo.GetProperty("comentarios").GetArrayLength());

        var pilares = corpo.GetProperty("pilares").EnumerateArray().Select(p => p.GetProperty("ordem").GetInt32()).ToList();
        Assert.Equal([1, 2, 3, 4, 5, 6], pilares);

        var semaforos = corpo.GetProperty("indicadores").EnumerateArray().Select(i => i.GetProperty("semaforo").GetString()).ToList();
        Assert.Equal(["AMARELO", "AMARELO", "VERMELHO", "VERMELHO"], semaforos);

        var autores = corpo.GetProperty("comentarios").EnumerateArray().Select(c => c.GetProperty("autor").GetString()).ToList();
        Assert.All(autores, a => Assert.StartsWith("Colaborador Simulado", a));
    }

    [Fact]
    public async Task Resumo_ReuniaoComPlanosEPiaps_TrazDonoEscalonamentosEStatusAberto()
    {
        using var cliente = fabrica.CreateClient();

        var corpo = await cliente.GetFromJsonAsync<JsonElement>("/api/reunioes/2/resumo");
        var plano = corpo.GetProperty("planos_acao")[0];
        var piap = corpo.GetProperty("piaps")[0];
        var escalonamento = piap.GetProperty("escalonamentos")[0];

        Assert.Equal(1, plano.GetProperty("id").GetInt64());
        Assert.True(plano.GetProperty("aberto").GetBoolean());
        Assert.Equal(17, plano.GetProperty("dono").GetProperty("id").GetInt32());
        Assert.Equal(1, piap.GetProperty("id").GetInt64());
        Assert.Equal("N4", escalonamento.GetProperty("nivel_origem").GetString());
        Assert.Equal("N5", escalonamento.GetProperty("nivel_destino").GetString());
        Assert.Equal("ESCALONAMENTO_DIRETO", escalonamento.GetProperty("tipo_movimento").GetString());
    }

    [Fact]
    public async Task Resumo_ReuniaoInexistente_Retorna404ComMensagem()
    {
        using var cliente = fabrica.CreateClient();

        var resposta = await cliente.GetAsync("/api/reunioes/999999/resumo");
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.Contains("999999", corpo.GetProperty("erro").GetString());
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("0")]
    [InlineData("-3")]
    public async Task Resumo_IdInvalido_Retorna400(string id)
    {
        using var cliente = fabrica.CreateClient();

        var resposta = await cliente.GetAsync($"/api/reunioes/{id}/resumo");

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }
}
