using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
using PJeScraper.Application.DTOs;
using PJeScraper.Domain.Entities;
using PJeScraper.Domain.Interfaces;
using PJeScraper.Domain.ValueObjects;
using SeleniumExtras.WaitHelpers;

namespace PJeScraper.Infrastructure.Selenium;

public class PJeScraperService : IScraperService, IDisposable
{
    private readonly ILogger<PJeScraperService> _logger;
    private readonly ConfiguracaoScraper _configuracao;
    private IWebDriver? _driver;
    private bool _disposed = false;
    private bool _loggedIn = false;

    public PJeScraperService(
        ILogger<PJeScraperService> logger,
        IOptions<ConfiguracaoScraper> configuracao)
    {
        _logger = logger;
        _configuracao = configuracao.Value;
    }

    public async Task<ProcessoJudicial> ConsultarProcessoAsync(string numeroProcesso, CancellationToken cancellationToken = default)
    {
        var processo = new ProcessoJudicial { NumeroProcesso = numeroProcesso };

        try
        {
            var numeroProcessoParsed = NumeroProcesso.Parse(numeroProcesso);
            
            if (_driver == null)
            {
                await InicializarDriverAsync();
                await FazerLoginAsync();
                _loggedIn = true;
            }
            
            if (!_loggedIn)
            {
                await NavegarParaConsultaAsync();
            }
            
            var dados = await ExtrairDadosProcessoAsync(numeroProcessoParsed);
            processo = dados;
            processo.ProcessadoComSucesso = true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao consultar processo {NumeroProcesso}", numeroProcesso);
            processo.Erro = ex.Message;
            processo.ProcessadoComSucesso = false;
        }

        return processo;
    }

    public async Task<IEnumerable<ProcessoJudicial>> ConsultarProcessosAsync(
        IEnumerable<string> numerosProcessos, CancellationToken cancellationToken = default)
    {
        var resultados = new List<ProcessoJudicial>();

        foreach (var numeroProcesso in numerosProcessos)
        {
            if (cancellationToken.IsCancellationRequested)
                break;

            var processo = await ConsultarProcessoAsync(numeroProcesso, cancellationToken);
            resultados.Add(processo);

            await Task.Delay(TimeSpan.FromSeconds(_configuracao.DelayEntreProcessos), cancellationToken);
        }

        return resultados;
    }

    private Task InicializarDriverAsync()
    {
        if (_driver != null) return Task.CompletedTask;

        var chromeOptions = new ChromeOptions();
        chromeOptions.AddArgument("--start-maximized");
        chromeOptions.AddExcludedArgument("enable-automation");
        chromeOptions.AddAdditionalOption("useAutomationExtension", false);
        chromeOptions.AddArgument("--disable-blink-features=AutomationControlled");

        var service = ChromeDriverService.CreateDefaultService(Path.GetDirectoryName(_configuracao.ChromeDriverPath));
        _driver = new ChromeDriver(service, chromeOptions);
        _driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(10);

        _logger.LogInformation("Driver do Chrome inicializado");
        return Task.CompletedTask;
    }

    private async Task FazerLoginAsync()
    {
        _logger.LogInformation("Iniciando processo de login");
        
        _driver!.Navigate().GoToUrl(_configuracao.UrlLogin);
        
        var wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(_configuracao.TimeoutSegundos));
        await Task.Delay(5000);

        var botaoCertificado = await EncontrarBotaoCertificadoAsync(wait);
        if (botaoCertificado == null)
        {
            throw new InvalidOperationException("Botão de certificado não encontrado");
        }

        await ClicarBotaoCertificadoAsync(botaoCertificado);
        await ProcessarJanelaPinAsync();

        _logger.LogInformation("Login realizado com sucesso");
    }

    private Task<IWebElement?> EncontrarBotaoCertificadoAsync(WebDriverWait wait)
    {
        var estrategias = new[]
        {
            () => _driver!.FindElement(By.Id("kc-pje-office")),
            () => _driver!.FindElement(By.XPath("//input[@value='CERTIFICADO DIGITAL']")),
            () => _driver!.FindElement(By.CssSelector(".botao-certificado")),
            () => _driver!.FindElement(By.XPath("//input[contains(@onclick, 'autenticar')]"))
        };

        foreach (var estrategia in estrategias)
        {
            try
            {
                var elemento = wait.Until(_ => estrategia());
                _logger.LogInformation("Botão de certificado encontrado");
                return Task.FromResult<IWebElement?>(elemento);
            }
            catch (Exception ex)
            {
                _logger.LogDebug("Estratégia falhou: {Erro}", ex.Message);
            }
        }

        return Task.FromResult<IWebElement?>(null);
    }

    private async Task ClicarBotaoCertificadoAsync(IWebElement botao)
    {
        try
        {
            if (!botao.Displayed)
            {
                ((IJavaScriptExecutor)_driver!).ExecuteScript("arguments[0].scrollIntoView(true);", botao);
                await Task.Delay(2000);
            }

            botao.Click();
            _logger.LogInformation("Botão de certificado clicado");
            await Task.Delay(5000);
        }
        catch (Exception ex)
        {
            _logger.LogWarning("Erro ao clicar no botão: {Erro}. Tentando JavaScript", ex.Message);
            ((IJavaScriptExecutor)_driver!).ExecuteScript("arguments[0].click();", botao);
            await Task.Delay(5000);
        }
    }

    private async Task ProcessarJanelaPinAsync()
    {
        _logger.LogInformation("Processando janela de PIN - Aguardando entrada manual");
        _logger.LogInformation("Por favor, insira o PIN do certificado na janela que apareceu");
        _logger.LogInformation($"PIN configurado: {_configuracao.PinCertificado}");
        
        System.Console.WriteLine();
        System.Console.WriteLine("JANELA DE PIN ABERTA");
        System.Console.WriteLine("Insira o PIN do certificado na janela do Chrome");
        System.Console.WriteLine($"PIN sugerido: {_configuracao.PinCertificado}");
        System.Console.WriteLine();
        System.Console.WriteLine("Aguardando você inserir o PIN e clicar em OK...");
        System.Console.WriteLine("Pressione Enter aqui quando terminar o login no Chrome");
        
        System.Console.ReadLine();
        
        await Task.Delay(3000);
        _logger.LogInformation("PIN processado - continuando...");
    }

    private Task NavegarParaConsultaAsync()
    {
        _logger.LogInformation("Navegando para página de consulta");
        _driver!.Navigate().GoToUrl(_configuracao.UrlConsulta);
        
        var wait = new WebDriverWait(_driver, TimeSpan.FromSeconds(_configuracao.TimeoutSegundos));
        wait.Until(ExpectedConditions.ElementExists(By.Id("fPP:numeroProcesso:numeroSequencial")));
        
        _logger.LogInformation("Navegação para consulta concluída");
        return Task.CompletedTask;
    }

    private async Task<ProcessoJudicial> ExtrairDadosProcessoAsync(NumeroProcesso numeroProcesso)
    {
        var processo = new ProcessoJudicial { NumeroProcesso = numeroProcesso.NumeroCompleto };

        try
        {
            if (_driver!.Url != _configuracao.UrlConsulta)
            {
                await NavegarParaConsultaAsync();
            }

            _logger.LogInformation("Preenchendo formulário de consulta para {NumeroProcesso}", numeroProcesso.NumeroCompleto);

            LimparCamposConsulta();

            PreencherCampo("fPP:numeroProcesso:numeroSequencial", numeroProcesso.Sequencial);
            PreencherCampo("fPP:numeroProcesso:numeroDigitoVerificador", numeroProcesso.DigitoVerificador);
            PreencherCampo("fPP:numeroProcesso:Ano", numeroProcesso.Ano);
            
            _driver.FindElement(By.Id("fPP:numeroProcesso:ramoJustica")).SendKeys("8");
            _driver.FindElement(By.Id("fPP:numeroProcesso:respectivoTribunal")).SendKeys("06");
            _driver.FindElement(By.Id("fPP:numeroProcesso:NumeroOrgaoJustica")).SendKeys(numeroProcesso.Orgao);
            
            _logger.LogInformation("Enviando consulta...");
            _driver.FindElement(By.Id("fPP:numeroProcesso:NumeroOrgaoJustica")).SendKeys(OpenQA.Selenium.Keys.Enter);

            _logger.LogInformation("Consulta enviada para {NumeroProcesso}", numeroProcesso.NumeroCompleto);
            
            await Task.Delay(TimeSpan.FromSeconds(3));

            await ExtrairDadosTabelaAsync(processo, numeroProcesso.NumeroCompleto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao extrair dados do processo {NumeroProcesso}", numeroProcesso.NumeroCompleto);
            processo.Erro = ex.Message;
        }

        return processo;
    }

    private void LimparCamposConsulta()
    {
        try
        {
            var campos = new[] { 
                "fPP:numeroProcesso:numeroSequencial",
                "fPP:numeroProcesso:numeroDigitoVerificador", 
                "fPP:numeroProcesso:Ano",
                "fPP:numeroProcesso:ramoJustica",
                "fPP:numeroProcesso:respectivoTribunal",
                "fPP:numeroProcesso:NumeroOrgaoJustica"
            };

            foreach (var campo in campos)
            {
                try
                {
                    var elemento = _driver!.FindElement(By.Id(campo));
                    elemento.Clear();
                }
                catch (Exception ex)
                {
                    _logger.LogDebug("Erro ao limpar campo {Campo}: {Erro}", campo, ex.Message);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogDebug("Erro ao limpar campos: {Erro}", ex.Message);
        }
    }

    private void PreencherCampo(string id, string valor)
    {
        var elemento = _driver!.FindElement(By.Id(id));
        elemento.Clear();
        elemento.SendKeys(valor);
        _logger.LogDebug("Campo {Id} preenchido com: {Valor}", id, valor);
    }

    private async Task ExtrairDadosTabelaAsync(ProcessoJudicial processo, string numeroProcessoCompleto)
    {
        try
        {
            _logger.LogInformation("Procurando resultados na tabela...");

            var wait = new WebDriverWait(_driver!, TimeSpan.FromSeconds(15));
            
            try
            {
                wait.Until(ExpectedConditions.ElementExists(By.Id("fPP:processosTable:tb")));
                _logger.LogInformation("Tabela de resultados encontrada");
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Tabela de resultados não encontrada: {Erro}", ex.Message);
                processo.Erro = "Tabela de resultados não encontrada";
                return;
            }

            await Task.Delay(2000);

            var tabela = _driver!.FindElement(By.Id("fPP:processosTable:tb"));
            var linhas = tabela.FindElements(By.TagName("tr"));

            _logger.LogInformation("Tabela encontrada com {Count} linhas", linhas.Count);

            if (linhas.Count <= 1) 
            {
                _logger.LogWarning("Nenhum resultado encontrado na tabela");
                processo.Erro = "Nenhum resultado encontrado";
                return;
            }

            var processRow = await EncontrarLinhaProcessoAsync(numeroProcessoCompleto);
            if (processRow == null)
            {
                _logger.LogWarning("Linha do processo {NumeroProcesso} não encontrada", numeroProcessoCompleto);

                _logger.LogInformation("Linhas disponíveis na tabela:");
                for (int i = 0; i < Math.Min(linhas.Count, 5); i++)
                {
                    try
                    {
                        var texto = linhas[i].Text;
                        _logger.LogInformation("Linha {Index}: {Texto}", i, texto);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogDebug("Erro ao ler linha {Index}: {Erro}", i, ex.Message);
                    }
                }
                
                processo.Erro = "Processo não encontrado nos resultados";
                return;
            }

            _logger.LogInformation("Linha do processo encontrada, extraindo dados...");

            var campos = new Dictionary<string, string>
            {
                ["Órgão Julgador"] = ":j_id475",
                ["Autuado em"] = ":j_id478",
                ["Classe Judicial"] = ":j_id481",
                ["Polo Ativo"] = ":j_id484",
                ["Polo Passivo"] = ":j_id487",
                ["Última Movimentação"] = ":j_id497"
            };

            foreach (var campo in campos)
            {
                try
                {
                    var elemento = processRow.FindElement(By.CssSelector($"td[id$='{campo.Value}']"));
                    var valor = elemento.Text.Trim();
                    
                    switch (campo.Key)
                    {
                        case "Órgão Julgador": processo.OrgaoJulgador = valor; break;
                        case "Autuado em": processo.AutuadoEm = valor; break;
                        case "Classe Judicial": processo.ClasseJudicial = valor; break;
                        case "Polo Ativo": processo.PoloAtivo = valor; break;
                        case "Polo Passivo": processo.PoloPassivo = valor; break;
                        case "Última Movimentação": processo.UltimaMovimentacao = valor; break;
                    }
                    
                    _logger.LogDebug("Campo {Campo}: {Valor}", campo.Key, valor);
                }
                catch (Exception ex)
                {
                    _logger.LogDebug("Campo {Campo} não encontrado: {Erro}", campo.Key, ex.Message);
                }
            }

            try
            {
                var characteristicsTd = processRow.FindElement(By.CssSelector("td[id$=':j_id461']"));
                var icons = characteristicsTd.FindElements(By.TagName("i"));
                var characteristics = icons
                    .Where(icon => !string.IsNullOrEmpty(icon.GetAttribute("title")))
                    .Select(icon => icon.GetAttribute("title")!.Trim())
                    .ToList();
                
                processo.Caracteristicas = characteristics.Any() ? string.Join("; ", characteristics) : "Nenhuma";
            }
            catch (Exception ex)
            {
                _logger.LogDebug("Erro ao extrair características: {Erro}", ex.Message);
                processo.Caracteristicas = "Não Aplicável";
            }

            processo.ProcessadoComSucesso = true;
            _logger.LogInformation("Dados extraídos com sucesso para {NumeroProcesso}", numeroProcessoCompleto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao extrair dados da tabela");
            processo.Erro = ex.Message;
        }
    }

    private Task<IWebElement?> EncontrarLinhaProcessoAsync(string numeroProcessoCompleto)
    {
        try
        {
            var wait = new WebDriverWait(_driver!, TimeSpan.FromSeconds(10));
            
            try
            {
                var elemento = wait.Until(ExpectedConditions.ElementExists(By.XPath(
                    $"//table[@id='fPP:processosTable']//a[@title='{numeroProcessoCompleto}']/ancestor::tr")));
                _logger.LogInformation("Processo encontrado por link com título");
                return Task.FromResult<IWebElement?>(elemento);
            }
            catch
            {
                try
                {
                    var elemento = wait.Until(ExpectedConditions.ElementExists(By.XPath(
                        $"//table[@id='fPP:processosTable']//tr[contains(., '{numeroProcessoCompleto}')]")));
                    _logger.LogInformation("Processo encontrado por texto na linha");
                    return Task.FromResult<IWebElement?>(elemento);
                }
                catch
                {
                    try
                    {
                        var parteNumero = numeroProcessoCompleto.Split('-')[0];
                        var elemento = wait.Until(ExpectedConditions.ElementExists(By.XPath(
                            $"//table[@id='fPP:processosTable']//tr[contains(., '{parteNumero}')]")));
                        _logger.LogInformation("Processo encontrado por parte do número");
                        return Task.FromResult<IWebElement?>(elemento);
                    }
                    catch
                    {
                        _logger.LogWarning("Nenhuma estratégia encontrou o processo");
                        return Task.FromResult<IWebElement?>(null);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao procurar linha do processo");
            return Task.FromResult<IWebElement?>(null);
        }
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _driver?.Quit();
            _driver?.Dispose();
            _disposed = true;
        }
    }
}