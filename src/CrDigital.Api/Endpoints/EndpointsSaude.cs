using CrDigital.Api.Contratos;
using Npgsql;

namespace CrDigital.Api.Endpoints;

public static class EndpointsSaude
{
    public const string NomeServico = "cr-digital-api";

    private static readonly TimeSpan TempoLimiteBanco = TimeSpan.FromSeconds(3);

    public static IEndpointRouteBuilder MapearSaude(this IEndpointRouteBuilder rotas)
    {
        rotas.MapGet("/health", VerificarAsync);
        return rotas;
    }

    private static async Task<IResult> VerificarAsync(
        NpgsqlDataSource fonteDados,
        ILoggerFactory fabricaLog,
        CancellationToken cancelamento)
    {
        using var limite = CancellationTokenSource.CreateLinkedTokenSource(cancelamento);
        limite.CancelAfter(TempoLimiteBanco);

        try
        {
            await using var comando = fonteDados.CreateCommand("SELECT 1");
            await comando.ExecuteScalarAsync(limite.Token);
            return TypedResults.Ok(new RespostaSaude("ok", NomeServico, "online"));
        }
        catch (Exception erro) when (BancoIndisponivel(erro, cancelamento))
        {
            fabricaLog.CreateLogger(nameof(EndpointsSaude)).LogWarning(erro, "Banco indisponível no health check");
            return TypedResults.Json(
                new RespostaSaude("erro", NomeServico, "offline"),
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }

    private static bool BancoIndisponivel(Exception erro, CancellationToken cancelamento) =>
        erro is NpgsqlException or TimeoutException
        || (erro is OperationCanceledException && !cancelamento.IsCancellationRequested);
}
