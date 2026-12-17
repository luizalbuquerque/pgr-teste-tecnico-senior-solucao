namespace CrDigital.Api.Contratos;

public sealed record ListaPaginada<T>(long Total, int Pagina, int Tamanho, IReadOnlyList<T> Itens);
