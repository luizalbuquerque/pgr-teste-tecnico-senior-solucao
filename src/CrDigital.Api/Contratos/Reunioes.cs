namespace CrDigital.Api.Contratos;

public sealed record PlantaResumida(int Id, string? Nome, string? Codigo);

public sealed record PessoaResumida(int Id, string? Nome, string? Cargo);

public sealed record ReuniaoListada(
    long Id,
    int PlantaId,
    string PlantaNome,
    string Nivel,
    DateOnly? DataReuniao,
    string? DiaSemana,
    DateTime? Inicio,
    DateTime? Fim,
    string? Status,
    int CampoTimerSegundos,
    string? ResumoTexto,
    int TotalParticipantes,
    int TotalPresentes,
    int TotalPiaps,
    int TotalPlanosAbertos);

public sealed record ReuniaoCabecalho(
    long Id,
    int PlantaId,
    PlantaResumida? Planta,
    string Nivel,
    DateOnly? DataReuniao,
    string? DiaSemana,
    DateTime? Inicio,
    DateTime? Fim,
    string? Status,
    int CampoTimerSegundos,
    string? ResumoTexto);

public sealed record Participante(
    int PessoaId,
    string? Nome,
    string? Email,
    string? Cargo,
    bool Presente,
    string Papel);

public sealed record PilarReuniao(
    int PilarId,
    string? Descricao,
    int Ordem,
    int TimerSegundos,
    string? Observacao);

public sealed record IndicadorReuniao(
    long Id,
    int IndicadorId,
    string? Nome,
    string? Unidade,
    DateOnly? Periodo,
    double? Real,
    double? Acumulado,
    double? OverrideValor,
    double? ValorEfetivo,
    double? Meta,
    string Origem,
    string? Semaforo);

public sealed record ComentarioSimples(long Id, string? Texto, DateTime? CriadoEm);

public sealed record ComentarioComAutor(long Id, string Autor, string? Texto, DateTime? CriadoEm);

public sealed record PlanoAcaoReuniao(
    long Id,
    PessoaResumida? Dono,
    string? Descricao,
    DateOnly? Prazo,
    string? Status,
    string? Semaforo,
    bool Concluido,
    bool Aberto,
    IReadOnlyList<ComentarioSimples> Comentarios);

public sealed record EscalonamentoDoPiap(
    long Id,
    string? NivelOrigem,
    string? NivelDestino,
    long? CampoEscalonadoId,
    string? Motivo,
    DateTime? CriadoEm,
    string TipoMovimento);

public sealed record PiapDaReuniao(
    long Id,
    int CriadoPorId,
    string? Problema,
    string? Impacto,
    string? AcaoImediata,
    bool Top3,
    bool GoAndSee,
    bool SuporteSolicitado,
    string? Status,
    DateTime? CriadoEm,
    IReadOnlyList<EscalonamentoDoPiap> Escalonamentos);

public sealed record ResumoReuniao(
    ReuniaoCabecalho Reuniao,
    int TempoTotalPilaresSegundos,
    int TotalPresentes,
    int TotalAusentes,
    IReadOnlyList<Participante> Participantes,
    IReadOnlyList<PilarReuniao> Pilares,
    IReadOnlyList<IndicadorReuniao> Indicadores,
    IReadOnlyList<PlanoAcaoReuniao> PlanosAcao,
    IReadOnlyList<PiapDaReuniao> Piaps,
    IReadOnlyList<ComentarioComAutor> Comentarios);
