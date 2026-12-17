using CrDigital.Api.Contratos;
using CrDigital.Dominio.Consulta;
using CrDigital.Dominio.Hierarquia;
using CrDigital.Dominio.Indicadores;
using CrDigital.Dominio.Rotinas;
using Npgsql;

namespace CrDigital.Api.Infraestrutura.Leitura;

public sealed class RepositorioReunioes(NpgsqlDataSource fonteDados)
{
    public const int TamanhoPaginaPadrao = 12;

    private const string ColunasReuniao =
        "r.id, r.planta_id, p.nome AS planta_nome, p.codigo AS planta_codigo, r.nivel, r.data_reuniao, r.dia_semana, " +
        "r.inicio, r.fim, r.status, r.campo_timer_segundos, r.resumo_texto";

    public async Task<ListaPaginada<ReuniaoListada>> ListarAsync(FiltroReunioes filtro, Paginacao paginacao, CancellationToken cancelamento)
    {
        var consulta = new ConsultaSql();
        if (filtro.PlantaId.HasValue)
        {
            consulta.Filtrar("r.planta_id = @planta_id", "planta_id", filtro.PlantaId.Value);
        }

        if (filtro.Nivel is not null)
        {
            consulta.Filtrar("r.nivel = @nivel", "nivel", filtro.Nivel);
        }

        consulta.Parametro("tamanho", paginacao.Tamanho).Parametro("deslocamento", paginacao.Deslocamento);

        const string sqlPagina = "SELECT r.id FROM reuniao r{where} ORDER BY r.id LIMIT @tamanho OFFSET @deslocamento";

        await using var lote = fonteDados.CreateBatch();
        lote.BatchCommands.Add(consulta.Comando("SELECT count(*) AS total FROM reuniao r{where}"));
        lote.BatchCommands.Add(consulta.Comando(
            $"SELECT {ColunasReuniao}, " +
            "(SELECT count(*) FROM reuniao_usuario ru WHERE ru.reuniao_id = r.id) AS total_participantes, " +
            "(SELECT count(*) FROM reuniao_usuario ru WHERE ru.reuniao_id = r.id AND ru.presente) AS total_presentes, " +
            "(SELECT count(*) FROM piap pi WHERE pi.reuniao_id = r.id) AS total_piaps " +
            "FROM reuniao r LEFT JOIN planta p ON p.id = r.planta_id{where} " +
            "ORDER BY r.id LIMIT @tamanho OFFSET @deslocamento"));
        lote.BatchCommands.Add(consulta.Comando(
            "SELECT pa.reuniao_id, pa.concluido, pa.status FROM plano_acao pa " +
            $"WHERE pa.reuniao_id IN ({sqlPagina})"));

        await using var leitor = await lote.ExecuteReaderAsync(cancelamento);

        long total = 0;
        if (await leitor.ReadAsync(cancelamento))
        {
            total = leitor.Longo("total");
        }

        await leitor.NextResultAsync(cancelamento);
        var linhas = new List<(ReuniaoListada Reuniao, int Planos)>();
        var indicePorReuniao = new Dictionary<long, int>();
        while (await leitor.ReadAsync(cancelamento))
        {
            var reuniao = new ReuniaoListada(
                leitor.Longo("id"),
                leitor.Inteiro("planta_id"),
                NomePlanta(leitor.Inteiro("planta_id"), leitor.TextoOuNulo("planta_nome"), leitor.TextoOuNulo("planta_codigo")),
                leitor.Texto("nivel"),
                leitor.DataOuNulo("data_reuniao"),
                leitor.TextoOuNulo("dia_semana"),
                leitor.DataHoraOuNulo("inicio"),
                leitor.DataHoraOuNulo("fim"),
                leitor.TextoOuNulo("status"),
                leitor.Inteiro("campo_timer_segundos"),
                leitor.TextoOuNulo("resumo_texto"),
                leitor.Inteiro("total_participantes"),
                leitor.Inteiro("total_presentes"),
                leitor.Inteiro("total_piaps"),
                0);
            indicePorReuniao[reuniao.Id] = linhas.Count;
            linhas.Add((reuniao, 0));
        }

        await leitor.NextResultAsync(cancelamento);
        while (await leitor.ReadAsync(cancelamento))
        {
            if (!PlanoAcao.EstaAberto(leitor.Booleano("concluido"), leitor.TextoOuNulo("status")))
            {
                continue;
            }

            if (indicePorReuniao.TryGetValue(leitor.Longo("reuniao_id"), out var indice))
            {
                linhas[indice] = (linhas[indice].Reuniao, linhas[indice].Planos + 1);
            }
        }

        var itens = linhas
            .Select(l => l.Reuniao with { TotalPlanosAbertos = l.Planos })
            .ToList();

        return new ListaPaginada<ReuniaoListada>(total, paginacao.Pagina, paginacao.Tamanho, itens);
    }

    public async Task<ResumoReuniao?> ObterResumoAsync(long reuniaoId, CancellationToken cancelamento)
    {
        const string sqlPiapsDaReuniao = "SELECT pi.id FROM piap pi WHERE pi.reuniao_id = @id";
        const string sqlPlanosDaReuniao = "SELECT pa.id FROM plano_acao pa WHERE pa.reuniao_id = @id";

        await using var lote = fonteDados.CreateBatch();
        var id = ("id", (object)reuniaoId);

        lote.BatchCommands.Add(ConsultaSql.Comando(
            $"SELECT {ColunasReuniao} FROM reuniao r LEFT JOIN planta p ON p.id = r.planta_id WHERE r.id = @id", id));
        lote.BatchCommands.Add(ConsultaSql.Comando(
            "SELECT ru.pessoa_id, ru.presente, ru.papel, pe.nome, pe.email, pe.cargo " +
            "FROM reuniao_usuario ru LEFT JOIN pessoa pe ON pe.id = ru.pessoa_id " +
            "WHERE ru.reuniao_id = @id ORDER BY pe.nome, ru.pessoa_id", id));
        lote.BatchCommands.Add(ConsultaSql.Comando(
            "SELECT rp.pilar_id, pi.descricao, pi.ordem, rp.timer_segundos, rp.observacao " +
            "FROM reuniao_pilar rp LEFT JOIN pilar pi ON pi.id = rp.pilar_id " +
            "WHERE rp.reuniao_id = @id ORDER BY pi.ordem, rp.pilar_id", id));
        lote.BatchCommands.Add(ConsultaSql.Comando(
            "SELECT iv.id, iv.indicador_id, i.nome, i.unidade, i.meta, i.limite_verde, i.limite_amarelo, " +
            "iv.periodo, iv.real, iv.acumulado, iv.override_valor, iv.origem, m.valor AS meta_periodo " +
            "FROM indicador_valor iv LEFT JOIN indicador i ON i.id = iv.indicador_id " +
            "LEFT JOIN LATERAL (SELECT mi.valor FROM meta_indicador mi " +
            "  WHERE mi.planta_id = iv.planta_id AND mi.indicador_id = iv.indicador_id AND mi.periodo = iv.periodo " +
            "  ORDER BY CASE WHEN mi.tipo_periodo = 'DIA' THEN 0 ELSE 1 END, mi.id DESC LIMIT 1) m ON TRUE " +
            "WHERE iv.reuniao_id = @id ORDER BY iv.indicador_id, iv.id", id));
        lote.BatchCommands.Add(ConsultaSql.Comando(
            "SELECT pa.id, pa.dono_id, pe.nome, pe.cargo, pa.descricao, pa.prazo, pa.status, pa.semaforo, pa.concluido " +
            "FROM plano_acao pa LEFT JOIN pessoa pe ON pe.id = pa.dono_id " +
            "WHERE pa.reuniao_id = @id ORDER BY pa.id", id));
        lote.BatchCommands.Add(ConsultaSql.Comando(
            "SELECT c.id, c.entidade_id AS plano_id, c.texto, c.criado_em FROM comentario c " +
            $"WHERE c.entidade_tipo = 'PLANO' AND c.entidade_id IN ({sqlPlanosDaReuniao}) " +
            "ORDER BY c.entidade_id, c.criado_em, c.id", id));
        lote.BatchCommands.Add(ConsultaSql.Comando(
            "SELECT pi.id, pi.criado_por, pi.problema, pi.impacto, pi.acao_imediata, pi.top3, pi.go_and_see, " +
            "pi.suporte_solicitado, pi.status, pi.criado_em FROM piap pi WHERE pi.reuniao_id = @id ORDER BY pi.id", id));
        lote.BatchCommands.Add(ConsultaSql.Comando(
            "SELECT e.id, e.piap_id, e.nivel_origem, e.nivel_destino, e.campo_escalonado_id, e.motivo, e.criado_em " +
            $"FROM escalonamento e WHERE e.piap_id IN ({sqlPiapsDaReuniao}) ORDER BY e.piap_id, e.id", id));
        lote.BatchCommands.Add(ConsultaSql.Comando(
            "SELECT c.id, pe.nome AS autor, c.texto, c.criado_em FROM comentario c " +
            "LEFT JOIN pessoa pe ON pe.id = c.pessoa_id " +
            "WHERE c.entidade_tipo = 'REUNIAO' AND c.entidade_id = @id ORDER BY c.criado_em, c.id", id));

        await using var leitor = await lote.ExecuteReaderAsync(cancelamento);

        if (!await leitor.ReadAsync(cancelamento))
        {
            return null;
        }

        var plantaId = leitor.Inteiro("planta_id");
        var plantaNome = leitor.TextoOuNulo("planta_nome");
        var cabecalho = new ReuniaoCabecalho(
            leitor.Longo("id"),
            plantaId,
            plantaNome is null ? null : new PlantaResumida(plantaId, plantaNome, leitor.TextoOuNulo("planta_codigo")),
            leitor.Texto("nivel"),
            leitor.DataOuNulo("data_reuniao"),
            leitor.TextoOuNulo("dia_semana"),
            leitor.DataHoraOuNulo("inicio"),
            leitor.DataHoraOuNulo("fim"),
            leitor.TextoOuNulo("status"),
            leitor.Inteiro("campo_timer_segundos"),
            leitor.TextoOuNulo("resumo_texto"));

        await leitor.NextResultAsync(cancelamento);
        var participantes = new List<Participante>();
        while (await leitor.ReadAsync(cancelamento))
        {
            participantes.Add(new Participante(
                leitor.Inteiro("pessoa_id"),
                leitor.TextoOuNulo("nome"),
                leitor.TextoOuNulo("email"),
                leitor.TextoOuNulo("cargo"),
                leitor.Booleano("presente"),
                leitor.Texto("papel", "PARTICIPANTE")));
        }

        await leitor.NextResultAsync(cancelamento);
        var pilares = new List<PilarReuniao>();
        while (await leitor.ReadAsync(cancelamento))
        {
            pilares.Add(new PilarReuniao(
                leitor.Inteiro("pilar_id"),
                leitor.TextoOuNulo("descricao"),
                leitor.Inteiro("ordem"),
                leitor.Inteiro("timer_segundos"),
                leitor.TextoOuNulo("observacao")));
        }

        await leitor.NextResultAsync(cancelamento);
        var indicadores = new List<IndicadorReuniao>();
        while (await leitor.ReadAsync(cancelamento))
        {
            var medicao = Medicao.Resolver(leitor.DuploOuNulo("real"), leitor.TextoOuNulo("override_valor"));
            var limiteVerde = leitor.DuploOuNulo("limite_verde");
            var limiteAmarelo = leitor.DuploOuNulo("limite_amarelo");
            var semaforo = limiteVerde.HasValue && limiteAmarelo.HasValue
                ? Semaforo.Classificar(medicao.Efetivo, limiteVerde.Value, limiteAmarelo.Value)
                : null;

            indicadores.Add(new IndicadorReuniao(
                leitor.Longo("id"),
                leitor.Inteiro("indicador_id"),
                leitor.TextoOuNulo("nome"),
                leitor.TextoOuNulo("unidade"),
                leitor.DataOuNulo("periodo"),
                medicao.Real,
                leitor.DuploOuNulo("acumulado"),
                medicao.Override,
                medicao.Efetivo,
                MetaIndicador.Resolver(leitor.TextoOuNulo("meta_periodo"), leitor.DuploOuNulo("meta")),
                leitor.Texto("origem", "SISTEMA"),
                semaforo));
        }

        await leitor.NextResultAsync(cancelamento);
        var planos = new List<PlanoAcaoReuniao>();
        var indicePlano = new Dictionary<long, int>();
        while (await leitor.ReadAsync(cancelamento))
        {
            var donoId = leitor.Inteiro("dono_id");
            var donoNome = leitor.TextoOuNulo("nome");
            var status = leitor.TextoOuNulo("status");
            var concluido = leitor.Booleano("concluido");
            var plano = new PlanoAcaoReuniao(
                leitor.Longo("id"),
                donoNome is null ? null : new PessoaResumida(donoId, donoNome, leitor.TextoOuNulo("cargo")),
                leitor.TextoOuNulo("descricao"),
                leitor.DataOuNulo("prazo"),
                status,
                leitor.TextoOuNulo("semaforo"),
                concluido,
                PlanoAcao.EstaAberto(concluido, status),
                new List<ComentarioSimples>());
            indicePlano[plano.Id] = planos.Count;
            planos.Add(plano);
        }

        await leitor.NextResultAsync(cancelamento);
        while (await leitor.ReadAsync(cancelamento))
        {
            if (indicePlano.TryGetValue(leitor.Longo("plano_id"), out var indice))
            {
                ((List<ComentarioSimples>)planos[indice].Comentarios).Add(new ComentarioSimples(
                    leitor.Longo("id"), leitor.TextoOuNulo("texto"), leitor.DataHoraOuNulo("criado_em")));
            }
        }

        await leitor.NextResultAsync(cancelamento);
        var piaps = new List<PiapDaReuniao>();
        var indicePiap = new Dictionary<long, int>();
        while (await leitor.ReadAsync(cancelamento))
        {
            var piap = new PiapDaReuniao(
                leitor.Longo("id"),
                leitor.Inteiro("criado_por"),
                leitor.TextoOuNulo("problema"),
                leitor.TextoOuNulo("impacto"),
                leitor.TextoOuNulo("acao_imediata"),
                leitor.Booleano("top3"),
                leitor.Booleano("go_and_see"),
                leitor.Booleano("suporte_solicitado"),
                leitor.TextoOuNulo("status"),
                leitor.DataHoraOuNulo("criado_em"),
                new List<EscalonamentoDoPiap>());
            indicePiap[piap.Id] = piaps.Count;
            piaps.Add(piap);
        }

        await leitor.NextResultAsync(cancelamento);
        while (await leitor.ReadAsync(cancelamento))
        {
            if (indicePiap.TryGetValue(leitor.Longo("piap_id"), out var indice))
            {
                ((List<EscalonamentoDoPiap>)piaps[indice].Escalonamentos).Add(LerEscalonamentoDoPiap(leitor));
            }
        }

        await leitor.NextResultAsync(cancelamento);
        var comentarios = new List<ComentarioComAutor>();
        while (await leitor.ReadAsync(cancelamento))
        {
            comentarios.Add(new ComentarioComAutor(
                leitor.Longo("id"),
                leitor.Texto("autor", "N/A"),
                leitor.TextoOuNulo("texto"),
                leitor.DataHoraOuNulo("criado_em")));
        }

        var presentes = participantes.Count(p => p.Presente);

        return new ResumoReuniao(
            cabecalho,
            pilares.Sum(p => p.TimerSegundos),
            presentes,
            participantes.Count - presentes,
            participantes,
            pilares,
            indicadores,
            planos,
            piaps,
            comentarios);
    }

    public static EscalonamentoDoPiap LerEscalonamentoDoPiap(NpgsqlDataReader leitor)
    {
        var origem = leitor.TextoOuNulo("nivel_origem");
        var destino = leitor.TextoOuNulo("nivel_destino");
        return new EscalonamentoDoPiap(
            leitor.Longo("id"),
            origem,
            destino,
            leitor.LongoOuNulo("campo_escalonado_id"),
            leitor.TextoOuNulo("motivo"),
            leitor.DataHoraOuNulo("criado_em"),
            Nivel.ClassificarSalto(origem, destino));
    }

    public static string NomePlanta(int plantaId, string? nome, string? codigo)
    {
        if (string.IsNullOrWhiteSpace(nome))
        {
            return $"Unidade #{plantaId}";
        }

        return string.IsNullOrWhiteSpace(codigo) ? nome : $"{nome} ({codigo})";
    }
}
