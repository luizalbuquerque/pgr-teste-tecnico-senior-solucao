namespace CrDigital.Dominio.Consulta;

public sealed record Paginacao(int Pagina, int Tamanho)
{
    public const int PaginaInicial = 1;
    public const int TamanhoMaximo = 100;

    public int Deslocamento => (Pagina - PaginaInicial) * Tamanho;

    public static bool TentarCriar(string? pagina, string? tamanho, int tamanhoPadrao, out Paginacao resultado, out string erro)
    {
        resultado = new Paginacao(PaginaInicial, tamanhoPadrao);
        erro = string.Empty;

        var numeroPagina = PaginaInicial;
        if (!string.IsNullOrWhiteSpace(pagina))
        {
            if (!int.TryParse(pagina.Trim(), out numeroPagina) || numeroPagina < PaginaInicial)
            {
                erro = "pagina inválida: informe um inteiro a partir de 1.";
                return false;
            }
        }

        var tamanhoPagina = tamanhoPadrao;
        if (!string.IsNullOrWhiteSpace(tamanho))
        {
            if (!int.TryParse(tamanho.Trim(), out tamanhoPagina) || tamanhoPagina < 1 || tamanhoPagina > TamanhoMaximo)
            {
                erro = $"tamanho inválido: informe um inteiro entre 1 e {TamanhoMaximo}.";
                return false;
            }
        }

        resultado = new Paginacao(numeroPagina, tamanhoPagina);
        return true;
    }
}
