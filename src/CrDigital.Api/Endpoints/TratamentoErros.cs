using CrDigital.Api.Contratos;

namespace CrDigital.Api.Endpoints;

public static class TratamentoErros
{
    public static WebApplication UsarTratamentoErros(this WebApplication app)
    {
        app.UseExceptionHandler(configuracao => configuracao.Run(async contexto =>
        {
            contexto.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await contexto.Response.WriteAsJsonAsync(new RespostaErro("Erro interno ao processar a requisição."));
        }));

        return app;
    }

    public static IEndpointRouteBuilder MapearRotaNaoEncontrada(this IEndpointRouteBuilder rotas)
    {
        rotas.MapFallback((HttpContext contexto) =>
            HttpMethods.IsGet(contexto.Request.Method) || HttpMethods.IsHead(contexto.Request.Method)
                ? Results.Json(new RespostaErro("Rota não encontrada."), statusCode: StatusCodes.Status404NotFound)
                : Results.Json(new RespostaErro("Método não permitido."), statusCode: StatusCodes.Status405MethodNotAllowed));

        return rotas;
    }
}
