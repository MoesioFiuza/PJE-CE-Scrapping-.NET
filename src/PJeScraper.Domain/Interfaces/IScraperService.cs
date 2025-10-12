using PJeScraper.Domain.Entities;

namespace PJeScraper.Domain.Interfaces;

public interface IScraperService
{
    Task<ProcessoJudicial> ConsultarProcessoAsync(string numeroProcesso, CancellationToken cancellationToken = default);
    Task<IEnumerable<ProcessoJudicial>> ConsultarProcessosAsync(IEnumerable<string> numerosProcessos, CancellationToken cancellationToken = default);
}