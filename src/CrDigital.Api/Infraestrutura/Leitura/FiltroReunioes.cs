namespace CrDigital.Api.Infraestrutura.Leitura;

public sealed record FiltroReunioes(int? PlantaId, string? Nivel);

public sealed record FiltroPiaps(string? Status, bool? Top3);

public sealed record FiltroEscalonamentos(string? NivelOrigem, string? NivelDestino);
