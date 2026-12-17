namespace CrDigital.Dominio.Indicadores;

public readonly record struct Medicao(double? Real, double? Override)
{
    public double? Efetivo => Override ?? Real;

    public bool TemOverride => Override.HasValue;

    public static Medicao Resolver(double? real, string? overrideTexto) =>
        new(real, NumeroTexto.ConverterOuNulo(overrideTexto));
}
