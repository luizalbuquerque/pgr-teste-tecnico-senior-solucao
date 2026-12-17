using System.Text.Json;
using CrDigital.Api.Configuracao;
using CrDigital.Api.Endpoints;
using CrDigital.Api.Infraestrutura;

var builder = WebApplication.CreateBuilder(args);

var url = ConfiguracaoServidor.ResolverUrl(builder.Configuration);
if (url is not null)
{
    builder.WebHost.UseUrls(url);
}

builder.Services.ConfigureHttpJsonOptions(opcoes =>
{
    opcoes.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
});

builder.Services.AdicionarBanco();

var app = builder.Build();

app.UsarTratamentoErros();
app.MapearSaude();
app.MapearReunioes();
app.MapearDashboard();
app.MapearOcorrencias();
app.MapearRotaNaoEncontrada();

app.Run();

public partial class Program;
