using CrDigital.Api.Infraestrutura.Leitura;
using CrDigital.Dominio.Rotinas;

namespace CrDigital.Api.Endpoints;

public static class EndpointsOcorrencias
{
    public static IEndpointRouteBuilder MapearOcorrencias(this IEndpointRouteBuilder rotas)
    {
        rotas.MapGet("/api/piaps", ListarPiapsAsync);
        rotas.MapGet("/api/escalonamentos", ListarEscalonamentosAsync);
        return rotas;
    }

    private static async Task<IResult> ListarPiapsAsync(
        HttpRequest requisicao,
        RepositorioPiaps repositorio,
        CancellationToken cancelamento)
    {
        string? status = null;
        var statusTexto = requisicao.Query["status"].ToString();
        if (!string.IsNullOrWhiteSpace(statusTexto))
        {
            if (!Piap.StatusValidoParaFiltro(statusTexto))
            {
                return Parametros.Invalido("status inválido: use apenas letras, números e sublinhado.");
            }

            status = statusTexto;
        }

        if (!Parametros.TentarBooleano(requisicao.Query["top3"], "top3", out var top3, out var erroTop3))
        {
            return erroTop3!;
        }

        if (!Parametros.TentarPaginacao(requisicao, RepositorioPiaps.TamanhoPaginaPadrao, out var paginacao, out var erroPaginacao))
        {
            return erroPaginacao!;
        }

        var lista = await repositorio.ListarAsync(new FiltroPiaps(status, top3), paginacao, cancelamento);
        return TypedResults.Ok(lista);
    }

    private static async Task<IResult> ListarEscalonamentosAsync(
        HttpRequest requisicao,
        RepositorioEscalonamentos repositorio,
        CancellationToken cancelamento)
    {
        if (!Parametros.TentarNivel(requisicao.Query["nivelOrigem"], "nivelOrigem", out var origem, out var erroOrigem))
        {
            return erroOrigem!;
        }

        if (!Parametros.TentarNivel(requisicao.Query["nivelDestino"], "nivelDestino", out var destino, out var erroDestino))
        {
            return erroDestino!;
        }

        if (!Parametros.TentarPaginacao(requisicao, RepositorioEscalonamentos.TamanhoPaginaPadrao, out var paginacao, out var erroPaginacao))
        {
            return erroPaginacao!;
        }

        var lista = await repositorio.ListarAsync(new FiltroEscalonamentos(origem, destino), paginacao, cancelamento);
        return TypedResults.Ok(lista);
    }
}
