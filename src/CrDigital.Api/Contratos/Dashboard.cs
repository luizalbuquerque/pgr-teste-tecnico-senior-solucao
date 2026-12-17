namespace CrDigital.Api.Contratos;

public sealed record KpiSnapshot(
    int IndicadorId,
    string? Nome,
    string? Unidade,
    int Medicoes,
    double? Real,
    double? Acumulado,
    double? OverrideValor,
    double? ValorEfetivo,
    double? Meta,
    string TipoPeriodo,
    string? Origem,
    string? Semaforo);

public sealed record SnapshotDashboard(
    long Id,
    int PlantaId,
    DateOnly? Periodo,
    double? Delay,
    double? SpeedLoss,
    double? Waste,
    double? Oee,
    string Tendencia,
    bool Recalculado,
    IReadOnlyList<KpiSnapshot> Kpis);

public sealed record Dashboard(PlantaResumida Planta, int Dias, IReadOnlyList<SnapshotDashboard> Snapshots);
