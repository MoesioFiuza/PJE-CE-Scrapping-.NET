using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PJeScraper.Application.DTOs;
using PJeScraper.Application.Services;
using PJeScraper.Domain.Interfaces;
using PJeScraper.Infrastructure.Excel;
using PJeScraper.Infrastructure.Selenium;
using Serilog;

namespace PJeScraper.Console;

class Program
{
    static async Task Main(string[] args)
    {
        Log.Logger = new LoggerConfiguration()
            .ReadFrom.Configuration(GetConfiguration())
            .CreateLogger();

        try
        {
            Log.Information("Iniciando PJe Scraper - Sistema do Ceará");

            var host = CreateHostBuilder(args).Build();
            
            await SolicitarCaminhosArquivosAsync(host.Services);

            var scraperService = host.Services.GetRequiredService<ScraperApplicationService>();
            await scraperService.ExecutarScrapingAsync();

            Log.Information("PJe Scraper concluído com sucesso");
        }
        catch (Exception ex)
        {
            Log.Fatal(ex, "Erro fatal durante a execução");
        }
        finally
        {
            Log.CloseAndFlush();
        }
    }
    // Amanda so manda fumo
    private static IConfiguration GetConfiguration()
    {
        return new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .AddEnvironmentVariables()
            .Build();
    }

    private static IHostBuilder CreateHostBuilder(string[] args)
    {
        return Host.CreateDefaultBuilder(args)
            .UseSerilog()
            .ConfigureServices((context, services) =>
            {
                services.Configure<ConfiguracaoScraper>(
                    context.Configuration.GetSection("ConfiguracaoScraper"));

                services.AddScoped<IScraperService, PJeScraperService>();
                services.AddScoped<IExcelService, ExcelService>();
                services.AddScoped<ScraperApplicationService>();
                services.AddHttpClient();
            });
    }

    private static Task SolicitarCaminhosArquivosAsync(IServiceProvider services)
    {
        var configuracao = services.GetRequiredService<IOptions<ConfiguracaoScraper>>().Value;
        
        System.Console.WriteLine("=== PJe Scraper - Sistema do Ceará ===");
        System.Console.WriteLine();
        System.Console.WriteLine("CONFIGURAÇÃO DE ARQUIVOS");
        System.Console.WriteLine();

        do
        {
            System.Console.Write("Digite o caminho completo do arquivo Excel de entrada: ");
            var input = System.Console.ReadLine() ?? "";
            
            if (!input.EndsWith(".xlsx") && !input.EndsWith(".xls"))
            {
                input += ".xlsx";
            }
            
            if (!Path.IsPathRooted(input))
            {
                input = Path.Combine(Directory.GetCurrentDirectory(), input);
            }
            
            configuracao.CaminhoArquivoEntrada = input;
            
            if (!File.Exists(configuracao.CaminhoArquivoEntrada))
            {
                System.Console.WriteLine($"Arquivo não encontrado: {configuracao.CaminhoArquivoEntrada}");
                System.Console.WriteLine("Dica: Use o caminho completo ou apenas o nome do arquivo se estiver na pasta atual");
                System.Console.WriteLine();
            }
        } while (!File.Exists(configuracao.CaminhoArquivoEntrada));

        do
        {
            System.Console.Write("Digite o caminho completo do arquivo Excel de saída: ");
            var input = System.Console.ReadLine() ?? "";
            
            if (!input.EndsWith(".xlsx") && !input.EndsWith(".xls"))
            {
                input += ".xlsx";
            }
            
            if (!Path.IsPathRooted(input))
            {
                input = Path.Combine(Directory.GetCurrentDirectory(), input);
            }
            
            configuracao.CaminhoArquivoSaida = input;
            
            if (string.IsNullOrWhiteSpace(configuracao.CaminhoArquivoSaida))
            {
                System.Console.WriteLine("Caminho de saída não pode estar vazio");
            }
        } while (string.IsNullOrWhiteSpace(configuracao.CaminhoArquivoSaida));

        System.Console.WriteLine();
        System.Console.WriteLine("CONFIGURAÇÃO CONFIRMADA:");
        System.Console.WriteLine($"Entrada: {configuracao.CaminhoArquivoEntrada}");
        System.Console.WriteLine($"Saída: {configuracao.CaminhoArquivoSaida}");
        System.Console.WriteLine();
        System.Console.WriteLine("Iniciando processo de scraping...");
        System.Console.WriteLine("Pressione qualquer tecla para continuar...");
        System.Console.ReadKey();
        
        return Task.CompletedTask;
    }
}