namespace PJeScraper.Domain.ValueObjects;

public record NumeroProcesso
{
    public string Sequencial { get; init; } = string.Empty;
    public string DigitoVerificador { get; init; } = string.Empty;
    public string Ano { get; init; } = string.Empty;
    public string RamoJustica { get; init; } = "8";
    public string Tribunal { get; init; } = "06";
    public string Orgao { get; init; } = string.Empty;
    public string NumeroCompleto { get; init; } = string.Empty;

    public static NumeroProcesso Parse(string numeroProcesso)
    {
        var regex = new System.Text.RegularExpressions.Regex(
            @"(\d{7})-(\d{2})\.(\d{4})\.(\d{1})\.(\d{2})\.(\d{4})");
        
        var match = regex.Match(numeroProcesso);
        if (!match.Success)
            throw new ArgumentException($"Formato inválido do processo: {numeroProcesso}");

        return new NumeroProcesso
        {
            Sequencial = match.Groups[1].Value,
            DigitoVerificador = match.Groups[2].Value,
            Ano = match.Groups[3].Value,
            RamoJustica = match.Groups[4].Value,
            Tribunal = match.Groups[5].Value,
            Orgao = match.Groups[6].Value,
            NumeroCompleto = numeroProcesso
        };
    }
}