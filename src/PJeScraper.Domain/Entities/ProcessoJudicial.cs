namespace PJeScraper.Domain.Entities;

public class ProcessoJudicial
{
    public string NumeroProcesso { get; set; } = string.Empty;
    public string OrgaoJulgador { get; set; } = "N/A";
    public string AutuadoEm { get; set; } = "N/A";
    public string ClasseJudicial { get; set; } = "N/A";
    public string PoloAtivo { get; set; } = "N/A";
    public string PoloPassivo { get; set; } = "N/A";
    public string UltimaMovimentacao { get; set; } = "N/A";
    public string Caracteristicas { get; set; } = "N/A";
    public DateTime DataConsulta { get; set; } = DateTime.Now;
    public bool ProcessadoComSucesso { get; set; } = false;
    public string? Erro { get; set; }
}