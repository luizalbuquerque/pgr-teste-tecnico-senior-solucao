using CrDigital.Api.Contratos;
using CrDigital.Dominio.Consulta;
using CrDigital.Dominio.Hierarquia;
using Npgsql;

namespace CrDigital.Api.Infraestrutura.Leitura;

public sealed class RepositorioEscalonamentos(NpgsqlDataSource fonteDados)
{
    public const int TamanhoPaginaPadrao = 15;
    public const int ProfundidadeMaximaCadeia = 50;

    public async Task<ListaPaginada<EscalonamentoListado>> ListarAsync(FiltroEscalonamentos filtro, Paginacao paginacao, CancellationToken cancelamento)
    {
        var consulta = new ConsultaSql();
        if (filtro.NivelOrigem is not null)
        {
            consulta.Filtrar("e.nivel_origem = @nivel_origem", "nivel_origem", filtro.NivelOrigem);
        }

        if (filtro.NivelDestino is not null)
        {
            consulta.Filtrar("e.nivel_destino = @nivel_destino", "nivel_destino", filtro.NivelDestino);
        }

        consulta.Parametro("tamanho", paginacao.Tamanho)
            .Parametro("deslocamento", paginacao.Deslocamento)
            .Parametro("profundidade_maxima", ProfundidadeMaximaCadeia);

        await using var lote = fonteDados.CreateBatch();
        lote.BatchCommands.Add(consulta.Comando("SELECT count(*) AS total FROM escalonamento e{where}"));
        lote.BatchCommands.Add(consulta.Comando(
            "WITH RECURSIVE pagina AS (" +
            "  SELECT e.id, e.piap_id, e.nivel_origem, e.nivel_destino, e.campo_escalonado_id, e.motivo, e.criado_em " +
            "  FROM escalonamento e{where} ORDER BY e.id LIMIT @tamanho OFFSET @deslocamento), " +
            "cadeia AS (" +
            "  SELECT p.id AS raiz, p.campo_escalonado_id AS anterior, 1 AS profundidade, ARRAY[p.id] AS visitados FROM pagina p " +
            "  UNION ALL " +
            "  SELECT c.raiz, e.campo_escalonado_id, c.profundidade + 1, c.visitados || e.id " +
            "  FROM cadeia c JOIN escalonamento e ON e.id = c.anterior " +
            "  WHERE c.profundidade < @profundidade_maxima AND NOT (e.id = ANY(c.visitados))) " +
            "SELECT p.id, p.piap_id, p.nivel_origem, p.nivel_destino, p.campo_escalonado_id, p.motivo, p.criado_em, " +
            "  a.id AS anterior_id, a.nivel_origem AS anterior_origem, a.nivel_destino AS anterior_destino, " +
            "  pi.id AS piap_resumo_id, pi.problema, pi.status AS piap_status, pi.planta_id, " +
            "  (SELECT max(c.profundidade) FROM cadeia c WHERE c.raiz = p.id) AS profundidade_cadeia " +
            "FROM pagina p " +
            "LEFT JOIN escalonamento a ON a.id = p.campo_escalonado_id " +
            "LEFT JOIN piap pi ON pi.id = p.piap_id " +
            "ORDER BY p.id"));

        await using var leitor = await lote.ExecuteReaderAsync(cancelamento);

        long total = 0;
        if (await leitor.ReadAsync(cancelamento))
        {
            total = leitor.Longo("total");
        }

        await leitor.NextResultAsync(cancelamento);
        var itens = new List<EscalonamentoListado>();
        while (await leitor.ReadAsync(cancelamento))
        {
            var origem = leitor.TextoOuNulo("nivel_origem");
            var destino = leitor.TextoOuNulo("nivel_destino");
            var anteriorId = leitor.LongoOuNulo("anterior_id");
            var piapResumoId = leitor.LongoOuNulo("piap_resumo_id");

            itens.Add(new EscalonamentoListado(
                leitor.Longo("id"),
                leitor.LongoOuNulo("piap_id"),
                origem,
                destino,
                Nivel.ClassificarSalto(origem, destino),
                leitor.LongoOuNulo("campo_escalonado_id"),
                anteriorId.HasValue
                    ? new EscalonamentoAnterior(anteriorId.Value, leitor.TextoOuNulo("anterior_origem"), leitor.TextoOuNulo("anterior_destino"))
                    : null,
                leitor.Inteiro("profundidade_cadeia"),
                leitor.TextoOuNulo("motivo"),
                leitor.DataHoraOuNulo("criado_em"),
                piapResumoId.HasValue
                    ? new PiapResumo(piapResumoId.Value, leitor.TextoOuNulo("problema"), leitor.TextoOuNulo("piap_status"), leitor.Inteiro("planta_id"))
                    : null));
        }

        return new ListaPaginada<EscalonamentoListado>(total, paginacao.Pagina, paginacao.Tamanho, itens);
    }
}
