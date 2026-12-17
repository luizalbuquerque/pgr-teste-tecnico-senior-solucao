using CrDigital.Api.Contratos;
using CrDigital.Dominio.Consulta;
using CrDigital.Dominio.Hierarquia;

namespace CrDigital.Api.Endpoints;

public static class Parametros
{
    public static IResult Invalido(string mensagem) =>
        Results.Json(new RespostaErro(mensagem), statusCode: StatusCodes.Status400BadRequest);

    public static IResult NaoEncontrado(string mensagem) =>
        Results.Json(new RespostaErro(mensagem), statusCode: StatusCodes.Status404NotFound);

    public static bool TentarPaginacao(HttpRequest requisicao, int tamanhoPadrao, out Paginacao paginacao, out IResult? erro)
    {
        erro = null;
        if (Paginacao.TentarCriar(requisicao.Query["pagina"], requisicao.Query["tamanho"], tamanhoPadrao, out paginacao, out var mensagem))
        {
            return true;
        }

        erro = Invalido(mensagem);
        return false;
    }

    public static bool TentarNivel(string? valor, string nomeParametro, out string? nivel, out IResult? erro)
    {
        nivel = null;
        erro = null;
        if (string.IsNullOrWhiteSpace(valor))
        {
            return true;
        }

        if (Nivel.TentarNormalizar(valor, out var normalizado))
        {
            nivel = normalizado;
            return true;
        }

        erro = Invalido($"{nomeParametro} inválido: valores aceitos {string.Join(", ", Nivel.Validos)}.");
        return false;
    }

    public static bool TentarBooleano(string? valor, string nomeParametro, out bool? resultado, out IResult? erro)
    {
        resultado = null;
        erro = null;
        if (string.IsNullOrWhiteSpace(valor))
        {
            return true;
        }

        switch (valor.Trim().ToLowerInvariant())
        {
            case "true" or "1" or "sim":
                resultado = true;
                return true;
            case "false" or "0" or "nao" or "não":
                resultado = false;
                return true;
            default:
                erro = Invalido($"{nomeParametro} inválido: use true ou false.");
                return false;
        }
    }
}
