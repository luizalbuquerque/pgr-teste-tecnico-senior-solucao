namespace CrDigital.Api.Contratos;

public sealed record PiapListado(
    long Id,
    int PlantaId,
    long? ReuniaoId,
    PessoaResumida? CriadoPor,
    string? Problema,
    string? Impacto,
    string? AcaoImediata,
    bool Top3,
    bool GoAndSee,
    bool SuporteSolicitado,
    string? Status,
    bool Aberto,
    DateTime? CriadoEm,
    IReadOnlyList<EscalonamentoDoPiap> Escalonamentos,
    IReadOnlyList<ComentarioComAutor> Comentarios);

public sealed record EscalonamentoAnterior(long Id, string? NivelOrigem, string? NivelDestino);

public sealed record PiapResumo(long Id, string? Problema, string? Status, int PlantaId);

public sealed record EscalonamentoListado(
    long Id,
    long? PiapId,
    string? NivelOrigem,
    string? NivelDestino,
    string TipoMovimento,
    long? CampoEscalonadoId,
    EscalonamentoAnterior? EscalonamentoAnterior,
    int ProfundidadeCadeia,
    string? Motivo,
    DateTime? CriadoEm,
    PiapResumo? PiapResumo);
