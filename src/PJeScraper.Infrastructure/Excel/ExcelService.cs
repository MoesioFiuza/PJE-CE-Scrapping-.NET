using ClosedXML.Excel;
using Microsoft.Extensions.Logging;
using PJeScraper.Domain.Entities;
using PJeScraper.Domain.Interfaces;

namespace PJeScraper.Infrastructure.Excel;

public class ExcelService : IExcelService
{
    private readonly ILogger<ExcelService> _logger;

    public ExcelService(ILogger<ExcelService> logger)
    {
        _logger = logger;
    }

    public Task<IEnumerable<string>> LerProcessosAsync(string caminhoArquivo, CancellationToken cancellationToken = default)
    {
        try
        {
            using var workbook = new XLWorkbook(caminhoArquivo);
            var worksheet = workbook.Worksheets.First();
            
            var processos = new List<string>();
            var row = 2;

            while (!worksheet.Cell(row, 1).IsEmpty())
            {
                var numeroProcesso = worksheet.Cell(row, 1).GetString();
                if (!string.IsNullOrWhiteSpace(numeroProcesso))
                {
                    processos.Add(numeroProcesso.Trim());
                }
                row++;
            }

            _logger.LogInformation("Lidos {Count} processos do arquivo {Arquivo}", processos.Count, caminhoArquivo);
            return Task.FromResult<IEnumerable<string>>(processos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao ler arquivo Excel {Arquivo}", caminhoArquivo);
            throw;
        }
    }

    public Task SalvarResultadosAsync(IEnumerable<ProcessoJudicial> processos, string caminhoArquivo, CancellationToken cancellationToken = default)
    {
        try
        {
            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Resultados");

            var headers = new[]
            {
                "Processo", "Órgão Julgador", "Autuado em", "Classe Judicial",
                "Polo Ativo", "Polo Passivo", "Última Movimentação", "Características",
                "Data Consulta", "Processado com Sucesso", "Erro"
            };

            for (int i = 0; i < headers.Length; i++)
            {
                worksheet.Cell(1, i + 1).Value = headers[i];
                worksheet.Cell(1, i + 1).Style.Font.Bold = true;
            }

            var row = 2;
            foreach (var processo in processos)
            {
                worksheet.Cell(row, 1).Value = processo.NumeroProcesso;
                worksheet.Cell(row, 2).Value = processo.OrgaoJulgador;
                worksheet.Cell(row, 3).Value = processo.AutuadoEm;
                worksheet.Cell(row, 4).Value = processo.ClasseJudicial;
                worksheet.Cell(row, 5).Value = processo.PoloAtivo;
                worksheet.Cell(row, 6).Value = processo.PoloPassivo;
                worksheet.Cell(row, 7).Value = processo.UltimaMovimentacao;
                worksheet.Cell(row, 8).Value = processo.Caracteristicas;
                worksheet.Cell(row, 9).Value = processo.DataConsulta;
                worksheet.Cell(row, 10).Value = processo.ProcessadoComSucesso;
                worksheet.Cell(row, 11).Value = processo.Erro;
                row++;
            }

            worksheet.Columns().AdjustToContents();

            workbook.SaveAs(caminhoArquivo);
            _logger.LogInformation("Resultados salvos em {Arquivo}: {Count} processos", caminhoArquivo, processos.Count());
            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao salvar arquivo Excel {Arquivo}", caminhoArquivo);
            throw;
        }
    }

    public Task<IEnumerable<ProcessoJudicial>> CarregarDadosExistentesAsync(string caminhoArquivo, CancellationToken cancellationToken = default)
    {
        if (!File.Exists(caminhoArquivo))
        {
            return Task.FromResult(Enumerable.Empty<ProcessoJudicial>());
        }

        try
        {
            using var workbook = new XLWorkbook(caminhoArquivo);
            var worksheet = workbook.Worksheets.First();
            
            var processos = new List<ProcessoJudicial>();
            var row = 2;

            while (!worksheet.Cell(row, 1).IsEmpty())
            {
                var processo = new ProcessoJudicial
                {
                    NumeroProcesso = worksheet.Cell(row, 1).GetString(),
                    OrgaoJulgador = worksheet.Cell(row, 2).GetString(),
                    AutuadoEm = worksheet.Cell(row, 3).GetString(),
                    ClasseJudicial = worksheet.Cell(row, 4).GetString(),
                    PoloAtivo = worksheet.Cell(row, 5).GetString(),
                    PoloPassivo = worksheet.Cell(row, 6).GetString(),
                    UltimaMovimentacao = worksheet.Cell(row, 7).GetString(),
                    Caracteristicas = worksheet.Cell(row, 8).GetString(),
                    DataConsulta = worksheet.Cell(row, 9).GetDateTime(),
                    ProcessadoComSucesso = worksheet.Cell(row, 10).GetBoolean(),
                    Erro = worksheet.Cell(row, 11).GetString()
                };
                
                processos.Add(processo);
                row++;
            }

            _logger.LogInformation("Carregados {Count} processos existentes de {Arquivo}", processos.Count, caminhoArquivo);
            return Task.FromResult<IEnumerable<ProcessoJudicial>>(processos);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao carregar dados existentes de {Arquivo}", caminhoArquivo);
            return Task.FromResult(Enumerable.Empty<ProcessoJudicial>());
        }
    }
}