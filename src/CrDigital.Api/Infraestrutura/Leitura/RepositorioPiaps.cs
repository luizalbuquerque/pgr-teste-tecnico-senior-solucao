using CrDigital.Api.Contratos;
using CrDigital.Dominio.Consulta;
using CrDigital.Dominio.Rotinas;
using Npgsql;

namespace CrDigital.Api.Infraestrutura.Leitura;

public sealed class RepositorioPiaps(NpgsqlDataSource fonteDados)
{
    public const int TamanhoPaginaPadrao = 12;
    public const int ComentariosRecentes = 5;

    public async Task<ListaPaginada<PiapListado>> ListarAsync(FiltroPiaps filtro, Paginacao paginacao, CancellationToken cancelamento)
    {
        var consulta = new ConsultaSql();
        if (filtro.Status is not null)
        {
            consulta.Filtrar("upper(pi.status) = @status", "status", filtro.Status.Trim().ToUpperInvariant());
        }

        if (filtro.Top3.HasValue)
        {
            consulta.Filtrar("pi.top3 = @top3", "top3", filtro.Top3.Value);
        }

        consulta.Parametro("tamanho", paginacao.Tamanho)
            .Parametro("deslocamento", paginacao.Deslocamento)
            .Parametro("recentes", ComentariosRecentes);

        const string sqlPagina = "SELECT pi.id FROM piap pi{where} ORDER BY pi.id LIMIT @tamanho OFFSET @deslocamento";

        await using var lote = fonteDados.CreateBatch();
        lote.BatchCommands.Add(consulta.Comando("SELECT count(*) AS total FROM piap pi{where}"));
        lote.BatchCommands.Add(consulta.Comando(
            "SELECT pi.id, pi.planta_id, pi.reuniao_id, pi.criado_por, pe.nome AS autor_nome, pe.cargo AS autor_cargo, " +
            "pi.problema, pi.impacto, pi.acao_imediata, pi.top3, pi.go_and_see, pi.suporte_solicitado, pi.status, pi.criado_em " +
            "FROM piap pi LEFT JOIN pessoa pe ON pe.id = pi.criado_por{where} " +
            "ORDER BY pi.id LIMIT @tamanho OFFSET @deslocamento"));
        lote.BatchCommands.Add(consulta.Comando(
            "SELECT e.id, e.piap_id, e.nivel_origem, e.nivel_destino, e.campo_escalonado_id, e.motivo, e.criado_em " +
            $"FROM escalonamento e WHERE e.piap_id IN ({sqlPagina}) ORDER BY e.piap_id, e.id"));
        lote.BatchCommands.Add(consulta.Comando(
            "SELECT c.id, c.piap_id, pe.nome AS autor, c.texto, c.criado_em FROM (" +
            "  SELECT c.id, c.entidade_id AS piap_id, c.pessoa_id, c.texto, c.criado_em, " +
            "         row_number() OVER (PARTITION BY c.entidade_id ORDER BY c.criado_em DESC, c.id DESC) AS posicao " +
            $"  FROM comentario c WHERE c.entidade_tipo = 'PIAP' AND c.entidade_id IN ({sqlPagina})) c " +
            "LEFT JOIN pessoa pe ON pe.id = c.pessoa_id " +
            "WHERE c.posicao <= @recentes ORDER BY c.piap_id, c.criado_em DESC, c.id DESC"));

        await using var leitor = await lote.ExecuteReaderAsync(cancelamento);

        long total = 0;
        if (await leitor.ReadAsync(cancelamento))
        {
            total = leitor.Longo("total");
        }

        await leitor.NextResultAsync(cancelamento);
        var itens = new List<PiapListado>();
        var indicePorPiap = new Dictionary<long, int>();
        while (await leitor.ReadAsync(cancelamento))
        {
            var autorId = leitor.Inteiro("criado_por");
            var autorNome = leitor.TextoOuNulo("autor_nome");
            var status = leitor.TextoOuNulo("status");
            var piap = new PiapListado(
                leitor.Longo("id"),
                leitor.Inteiro("planta_id"),
                leitor.LongoOuNulo("reuniao_id"),
                autorNome is null ? null : new PessoaResumida(autorId, autorNome, leitor.TextoOuNulo("autor_cargo")),
                leitor.TextoOuNulo("problema"),
                leitor.TextoOuNulo("impacto"),
                leitor.TextoOuNulo("acao_imediata"),
                leitor.Booleano("top3"),
                leitor.Booleano("go_and_see"),
                leitor.Booleano("suporte_solicitado"),
                status,
                Piap.EstaAberto(status),
                leitor.DataHoraOuNulo("criado_em"),
                new List<EscalonamentoDoPiap>(),
                new List<ComentarioComAutor>());
            indicePorPiap[piap.Id] = itens.Count;
            itens.Add(piap);
        }

        await leitor.NextResultAsync(cancelamento);
        while (await leitor.ReadAsync(cancelamento))
        {
            if (indicePorPiap.TryGetValue(leitor.Longo("piap_id"), out var indice))
            {
                ((List<EscalonamentoDoPiap>)itens[indice].Escalonamentos).Add(RepositorioReunioes.LerEscalonamentoDoPiap(leitor));
            }
        }

        await leitor.NextResultAsync(cancelamento);
        while (await leitor.ReadAsync(cancelamento))
        {
            if (indicePorPiap.TryGetValue(leitor.Longo("piap_id"), out var indice))
            {
                ((List<ComentarioComAutor>)itens[indice].Comentarios).Add(new ComentarioComAutor(
                    leitor.Longo("id"),
                    leitor.Texto("autor", "N/A"),
                    leitor.TextoOuNulo("texto"),
                    leitor.DataHoraOuNulo("criado_em")));
            }
        }

        return new ListaPaginada<PiapListado>(total, paginacao.Pagina, paginacao.Tamanho, itens);
    }
}
