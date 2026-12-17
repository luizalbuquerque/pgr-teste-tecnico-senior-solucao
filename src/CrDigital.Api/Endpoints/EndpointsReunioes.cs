using CrDigital.Api.Infraestrutura.Leitura;
using CrDigital.Dominio.Consulta;

namespace CrDigital.Api.Endpoints;

public static class EndpointsReunioes
{
    public static IEndpointRouteBuilder MapearReunioes(this IEndpointRouteBuilder rotas)
    {
        rotas.MapGet("/api/reunioes", ListarAsync);
        rotas.MapGet("/api/reunioes/{id}/resumo", ResumoAsync);
        return rotas;
    }

    private static async Task<IResult> ListarAsync(
        HttpRequest requisicao,
        RepositorioReunioes repositorio,
        CancellationToken cancelamento)
    {
        int? plantaId = null;
        var plantaTexto = requisicao.Query["plantaId"].ToString();
        if (!string.IsNullOrWhiteSpace(plantaTexto))
        {
            if (!Identificador.TentarInterpretarInteiro(plantaTexto, out var planta))
            {
                return Parametros.Invalido("plantaId inválido: informe um inteiro positivo.");
            }

            plantaId = planta;
        }

        if (!Parametros.TentarNivel(requisicao.Query["nivel"], "nivel", out var nivel, out var erroNivel))
        {
            return erroNivel!;
        }

        if (!Parametros.TentarPaginacao(requisicao, RepositorioReunioes.TamanhoPaginaPadrao, out var paginacao, out var erroPaginacao))
        {
            return erroPaginacao!;
        }

        var lista = await repositorio.ListarAsync(new FiltroReunioes(plantaId, nivel), paginacao, cancelamento);
        return TypedResults.Ok(lista);
    }

    private static async Task<IResult> ResumoAsync(
        string id,
        RepositorioReunioes repositorio,
        CancellationToken cancelamento)
    {
        if (!Identificador.TentarInterpretar(id, out var reuniaoId))
        {
            return Parametros.Invalido("ID de reunião inválido: informe um inteiro positivo.");
        }

        var resumo = await repositorio.ObterResumoAsync(reuniaoId, cancelamento);
        return resumo is null
            ? Parametros.NaoEncontrado($"Reunião {reuniaoId} não encontrada.")
            : TypedResults.Ok(resumo);
    }
}
