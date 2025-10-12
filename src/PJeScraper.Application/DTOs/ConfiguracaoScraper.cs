namespace PJeScraper.Application.DTOs;

public class ConfiguracaoScraper
{
    public string ChromeDriverPath { get; set; } = string.Empty;
    public string UrlLogin { get; set; } = string.Empty;
    public string UrlConsulta { get; set; } = string.Empty;
    public string PinCertificado { get; set; } = string.Empty;
    public int MaxProcessosPorSessao { get; set; } = 1000;
    public double DelayEntreProcessos { get; set; } = 0.5;
    public int TimeoutSegundos { get; set; } = 30;
    public string CaminhoArquivoEntrada { get; set; } = string.Empty;
    public string CaminhoArquivoSaida { get; set; } = string.Empty;
}