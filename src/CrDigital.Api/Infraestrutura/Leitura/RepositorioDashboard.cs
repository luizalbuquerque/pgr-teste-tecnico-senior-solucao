using CrDigital.Api.Contratos;
using CrDigital.Dominio.Indicadores;
using Npgsql;

namespace CrDigital.Api.Infraestrutura.Leitura;

public sealed class RepositorioDashboard(NpgsqlDataSource fonteDados)
{
    public const int DiasPadrao = 10;
    public const int DiasMinimo = 1;
    public const int DiasMaximo = 30;

    public async Task<Dashboard?> ObterAsync(int plantaId, int dias, CancellationToken cancelamento)
    {
        const string sqlSnapshots =
            "SELECT s.id, s.planta_id, s.periodo, s.delay, s.speed_loss, s.waste, s.oee, s.kpi_json::text AS kpi_json, s.recalculado " +
            "FROM dashboard_snapshot s WHERE s.planta_id = @planta_id ORDER BY s.periodo DESC, s.id DESC LIMIT @dias";

        await using var lote = fonteDados.CreateBatch();
        var parametros = new (string, object)[] { ("planta_id", plantaId), ("dias", dias) };

        lote.BatchCommands.Add(ConsultaSql.Comando(
            "SELECT p.id, p.nome, p.codigo FROM planta p WHERE p.id = @planta_id", ("planta_id", plantaId)));
        lote.BatchCommands.Add(ConsultaSql.Comando(sqlSnapshots, parametros));
        lote.BatchCommands.Add(ConsultaSql.Comando(
            $"WITH periodos AS (SELECT DISTINCT s.periodo FROM ({sqlSnapshots}) s) " +
            "SELECT pe.periodo, i.id AS indicador_id, i.nome, i.unidade, i.meta, i.limite_verde, i.limite_amarelo, " +
            "m.valor AS meta_periodo, m.tipo_periodo, v.real, v.acumulado, v.override_valor, v.origem, v.quantidade " +
            "FROM periodos pe CROSS JOIN indicador i " +
            "LEFT JOIN LATERAL (SELECT mi.valor, mi.tipo_periodo FROM meta_indicador mi " +
            "  WHERE mi.planta_id = @planta_id AND mi.indicador_id = i.id AND mi.periodo = pe.periodo " +
            "  ORDER BY CASE WHEN mi.tipo_periodo = 'DIA' THEN 0 ELSE 1 END, mi.id DESC LIMIT 1) m ON TRUE " +
            "LEFT JOIN LATERAL (SELECT iv.real, iv.acumulado, iv.override_valor, iv.origem, count(*) OVER () AS quantidade " +
            "  FROM indicador_valor iv " +
            "  WHERE iv.planta_id = @planta_id AND iv.indicador_id = i.id AND iv.periodo = pe.periodo " +
            "  ORDER BY iv.id DESC LIMIT 1) v ON TRUE " +
            "WHERE i.ativo ORDER BY pe.periodo DESC, i.id", parametros));

        await using var leitor = await lote.ExecuteReaderAsync(cancelamento);

        if (!await leitor.ReadAsync(cancelamento))
        {
            return null;
        }

        var planta = new PlantaResumida(leitor.Inteiro("id"), leitor.TextoOuNulo("nome"), leitor.TextoOuNulo("codigo"));

        await leitor.NextResultAsync(cancelamento);
        var brutos = new List<(long Id, int PlantaId, DateOnly? Periodo, double? Delay, double? SpeedLoss, double? Waste, double? Oee, string? KpiJson, bool Recalculado)>();
        while (await leitor.ReadAsync(cancelamento))
        {
            brutos.Add((
                leitor.Longo("id"),
                leitor.Inteiro("planta_id"),
                leitor.DataOuNulo("periodo"),
                leitor.DuploOuNulo("delay"),
                leitor.DuploOuNulo("speed_loss"),
                leitor.DuploOuNulo("waste"),
                leitor.DuploOuNulo("oee"),
                leitor.TextoOuNulo("kpi_json"),
                leitor.Booleano("recalculado")));
        }

        await leitor.NextResultAsync(cancelamento);
        var kpisPorPeriodo = new Dictionary<DateOnly, List<KpiSnapshot>>();
        while (await leitor.ReadAsync(cancelamento))
        {
            var periodo = leitor.DataOuNulo("periodo");
            if (!periodo.HasValue)
            {
                continue;
            }

            var medicao = Medicao.Resolver(leitor.DuploOuNulo("real"), leitor.TextoOuNulo("override_valor"));
            var limiteVerde = leitor.DuploOuNulo("limite_verde");
            var limiteAmarelo = leitor.DuploOuNulo("limite_amarelo");
            var semaforo = limiteVerde.HasValue && limiteAmarelo.HasValue
                ? Semaforo.Classificar(medicao.Efetivo, limiteVerde.Value, limiteAmarelo.Value)
                : null;

            var kpi = new KpiSnapshot(
                leitor.Inteiro("indicador_id"),
                leitor.TextoOuNulo("nome"),
                leitor.TextoOuNulo("unidade"),
                leitor.Inteiro("quantidade"),
                medicao.Real,
                leitor.DuploOuNulo("acumulado"),
                medicao.Override,
                medicao.Efetivo,
                MetaIndicador.Resolver(leitor.TextoOuNulo("meta_periodo"), leitor.DuploOuNulo("meta")),
                MetaIndicador.TipoPeriodo(leitor.TextoOuNulo("tipo_periodo")),
                leitor.TextoOuNulo("origem"),
                semaforo);

            if (!kpisPorPeriodo.TryGetValue(periodo.Value, out var lista))
            {
                lista = [];
                kpisPorPeriodo[periodo.Value] = lista;
            }

            lista.Add(kpi);
        }

        var snapshots = new List<SnapshotDashboard>(brutos.Count);
        for (var i = 0; i < brutos.Count; i++)
        {
            var atual = brutos[i];
            var oeeAnterior = i + 1 < brutos.Count ? brutos[i + 1].Oee : null;
            var tendencia = Tendencia.Resolver(atual.KpiJson, atual.Oee ?? 0, oeeAnterior);
            var kpis = atual.Periodo.HasValue && kpisPorPeriodo.TryGetValue(atual.Periodo.Value, out var lista)
                ? lista
                : [];

            snapshots.Add(new SnapshotDashboard(
                atual.Id,
                atual.PlantaId,
                atual.Periodo,
                atual.Delay,
                atual.SpeedLoss,
                atual.Waste,
                atual.Oee,
                tendencia,
                atual.Recalculado,
                kpis));
        }

        return new Dashboard(planta, dias, snapshots);
    }
}
