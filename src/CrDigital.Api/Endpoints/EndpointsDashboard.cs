using CrDigital.Api.Infraestrutura.Leitura;
using CrDigital.Dominio.Consulta;

namespace CrDigital.Api.Endpoints;

public static class EndpointsDashboard
{
    public static IEndpointRouteBuilder MapearDashboard(this IEndpointRouteBuilder rotas)
    {
        rotas.MapGet("/api/dashboard/{plantaId}", ObterAsync);
        return rotas;
    }

    private static async Task<IResult> ObterAsync(
        string plantaId,
        HttpRequest requisicao,
        RepositorioDashboard repositorio,
        CancellationToken cancelamento)
    {
        if (!Identificador.TentarInterpretarInteiro(plantaId, out var planta))
        {
            return Parametros.Invalido("ID de planta inválido: informe um inteiro positivo.");
        }

        if (!Identificador.TentarInterpretarJanela(
                requisicao.Query["dias"],
                RepositorioDashboard.DiasPadrao,
                RepositorioDashboard.DiasMinimo,
                RepositorioDashboard.DiasMaximo,
                out var dias))
        {
            return Parametros.Invalido(
                $"dias inválido: informe um inteiro entre {RepositorioDashboard.DiasMinimo} e {RepositorioDashboard.DiasMaximo}.");
        }

        var dashboard = await repositorio.ObterAsync(planta, dias, cancelamento);
        return dashboard is null
            ? Parametros.NaoEncontrado($"Planta {planta} não encontrada.")
            : TypedResults.Ok(dashboard);
    }
}
