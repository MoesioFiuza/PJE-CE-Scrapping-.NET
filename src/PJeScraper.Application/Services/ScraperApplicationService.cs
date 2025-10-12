using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PJeScraper.Application.DTOs;
using PJeScraper.Domain.Entities;
using PJeScraper.Domain.Interfaces;

namespace PJeScraper.Application.Services;

public class ScraperApplicationService
{
    private readonly IScraperService _scraperService;
    private readonly IExcelService _excelService;
    private readonly ILogger<ScraperApplicationService> _logger;
    private readonly ConfiguracaoScraper _configuracao;

    public ScraperApplicationService(
        IScraperService scraperService,
        IExcelService excelService,
        ILogger<ScraperApplicationService> logger,
        IOptions<ConfiguracaoScraper> configuracao)
    {
        _scraperService = scraperService;
        _excelService = excelService;
        _logger = logger;
        _configuracao = configuracao.Value;
    }

    public async Task ExecutarScrapingAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Iniciando processo de scraping");

            // Carregar processos existentes
            var processosExistentes = await _excelService.CarregarDadosExistentesAsync(
                _configuracao.CaminhoArquivoSaida, cancellationToken);

            var processosExistentesSet = processosExistentes
                .Select(p => p.NumeroProcesso)
                .ToHashSet();

            // Ler processos da planilha de entrada
            var todosProcessos = await _excelService.LerProcessosAsync(
                _configuracao.CaminhoArquivoEntrada, cancellationToken);

            var processosNovos = todosProcessos
                .Where(p => !processosExistentesSet.Contains(p))
                .ToList();

            _logger.LogInformation("Total de processos: {Total}, Novos: {Novos}", 
                todosProcessos.Count(), processosNovos.Count);

            if (!processosNovos.Any())
            {
                _logger.LogInformation("Nenhum novo processo para consultar");
                return;
            }

            var resultados = new List<ProcessoJudicial>();
            var contador = 0;

            foreach (var numeroProcesso in processosNovos)
            {
                if (cancellationToken.IsCancellationRequested)
                    break;

                contador++;
                _logger.LogInformation("Consultando processo {Contador}/{Total}: {NumeroProcesso}", 
                    contador, processosNovos.Count, numeroProcesso);

                try
                {
                    var processo = await _scraperService.ConsultarProcessoAsync(
                        numeroProcesso, cancellationToken);
                    resultados.Add(processo);

                    // Salvar a cada 10 processos
                    if (contador % 10 == 0)
                    {
                        await SalvarResultadosParciais(resultados, processosExistentes);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erro ao consultar processo {NumeroProcesso}", numeroProcesso);
                    resultados.Add(new ProcessoJudicial
                    {
                        NumeroProcesso = numeroProcesso,
                        Erro = ex.Message,
                        ProcessadoComSucesso = false
                    });
                }

                // Delay entre processos
                if (contador < processosNovos.Count)
                {
                    await Task.Delay(TimeSpan.FromSeconds(_configuracao.DelayEntreProcessos), cancellationToken);
                }
            }

            // Salvar resultados finais
            await SalvarResultadosParciais(resultados, processosExistentes);

            _logger.LogInformation("Processo de scraping concluído com sucesso");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro durante a execução do scraping");
            throw;
        }
    }

    private async Task SalvarResultadosParciais(
        List<ProcessoJudicial> novosResultados, 
        IEnumerable<ProcessoJudicial> processosExistentes)
    {
        var todosProcessos = processosExistentes.Concat(novosResultados).ToList();
        await _excelService.SalvarResultadosAsync(todosProcessos, _configuracao.CaminhoArquivoSaida);
        _logger.LogInformation("Resultados salvos: {Total} processos", todosProcessos.Count);
    }
}