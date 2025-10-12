using PJeScraper.Domain.Entities;

namespace PJeScraper.Domain.Interfaces;

public interface IExcelService
{
    Task<IEnumerable<string>> LerProcessosAsync(string caminhoArquivo, CancellationToken cancellationToken = default);
    Task SalvarResultadosAsync(IEnumerable<ProcessoJudicial> processos, string caminhoArquivo, CancellationToken cancellationToken = default);
    Task<IEnumerable<ProcessoJudicial>> CarregarDadosExistentesAsync(string caminhoArquivo, CancellationToken cancellationToken = default);
}