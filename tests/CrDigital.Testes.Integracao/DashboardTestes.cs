using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace CrDigital.Testes.Integracao;

public class DashboardTestes(FabricaApi fabrica) : IClassFixture<FabricaApi>
{
    private static readonly string[] NomesKpis = ["Delay", "Speed Loss", "Waste", "OEE"];

    [Fact]
    public async Task Obter_PlantaExistente_Retorna10SnapshotsComOs4Kpis()
    {
        using var cliente = fabrica.CreateClient();

        var corpo = await cliente.GetFromJsonAsync<JsonElement>("/api/dashboard/1");
        var planta = corpo.GetProperty("planta");
        var snapshots = corpo.GetProperty("snapshots").EnumerateArray().ToList();

        Assert.Equal(1, planta.GetProperty("id").GetInt32());
        Assert.Equal("PL-01", planta.GetProperty("codigo").GetString());
        Assert.Equal(10, corpo.GetProperty("dias").GetInt32());
        Assert.Equal(10, snapshots.Count);
        Assert.All(snapshots, s =>
        {
            Assert.Equal(1, s.GetProperty("planta_id").GetInt32());
            var nomes = s.GetProperty("kpis").EnumerateArray().Select(k => k.GetProperty("nome").GetString()).ToList();
            Assert.Equal(NomesKpis, nomes);
            Assert.False(string.IsNullOrWhiteSpace(s.GetProperty("tendencia").GetString()));
        });
    }

    [Fact]
    public async Task Obter_SnapshotsOrdenadosDoMaisRecenteParaOMaisAntigo()
    {
        using var cliente = fabrica.CreateClient();

        var corpo = await cliente.GetFromJsonAsync<JsonElement>("/api/dashboard/1");
        var periodos = corpo.GetProperty("snapshots").EnumerateArray().Select(s => s.GetProperty("periodo").GetString()!).ToList();

        Assert.Equal(periodos.OrderByDescending(p => p).ToList(), periodos);
    }

    [Fact]
    public async Task Obter_KpiComMedicao_TemMetaESemaforoCoerentesComOValorEfetivo()
    {
        using var cliente = fabrica.CreateClient();

        var corpo = await cliente.GetFromJsonAsync<JsonElement>("/api/dashboard/1?dias=5");
        var kpis = corpo.GetProperty("snapshots").EnumerateArray()
            .SelectMany(s => s.GetProperty("kpis").EnumerateArray())
            .ToList();

        Assert.All(kpis, k =>
        {
            Assert.Equal(JsonValueKind.Number, k.GetProperty("meta").ValueKind);
            var medicoes = k.GetProperty("medicoes").GetInt32();
            if (medicoes == 0)
            {
                Assert.Equal(JsonValueKind.Null, k.GetProperty("valor_efetivo").ValueKind);
                Assert.Equal(JsonValueKind.Null, k.GetProperty("semaforo").ValueKind);
            }
            else
            {
                Assert.Equal(JsonValueKind.Number, k.GetProperty("valor_efetivo").ValueKind);
                Assert.Contains(k.GetProperty("semaforo").GetString(), new[] { "VERDE", "AMARELO", "VERMELHO" });
            }
        });
    }

    [Fact]
    public async Task Obter_ComDias_LimitaQuantidadeDeSnapshots()
    {
        using var cliente = fabrica.CreateClient();

        var corpo = await cliente.GetFromJsonAsync<JsonElement>("/api/dashboard/1?dias=3");

        Assert.Equal(3, corpo.GetProperty("dias").GetInt32());
        Assert.Equal(3, corpo.GetProperty("snapshots").GetArrayLength());
    }

    [Fact]
    public async Task Obter_PlantaInexistente_Retorna404()
    {
        using var cliente = fabrica.CreateClient();

        var resposta = await cliente.GetAsync("/api/dashboard/999");
        var corpo = await resposta.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
        Assert.Contains("999", corpo.GetProperty("erro").GetString());
    }

    [Theory]
    [InlineData("/api/dashboard/abc")]
    [InlineData("/api/dashboard/0")]
    [InlineData("/api/dashboard/1?dias=0")]
    [InlineData("/api/dashboard/1?dias=31")]
    [InlineData("/api/dashboard/1?dias=x")]
    public async Task Obter_ParametroInvalido_Retorna400(string rota)
    {
        using var cliente = fabrica.CreateClient();

        var resposta = await cliente.GetAsync(rota);

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
    }
}
