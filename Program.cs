using GenerativeAI.Microsoft;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Spectre.Console;
using TryMAF.HostedServices;
using TryMAF.Services;

Console.OutputEncoding = System.Text.Encoding.UTF8;

var builder = Host.CreateApplicationBuilder(args);

// Configuração
builder.Configuration
    .AddUserSecrets<Program>(optional: true)
    .AddEnvironmentVariables();

// Validar API Key
var apiKey = builder.Configuration["Gemini:ApiKey"] ?? builder.Configuration["GEMINI_API_KEY"];
if (string.IsNullOrWhiteSpace(apiKey))
{
    AnsiConsole.MarkupLine("[red]Gemini API key nao configurada.[/]");
    AnsiConsole.MarkupLine("Defina com user-secrets: [grey]dotnet user-secrets set \"Gemini:ApiKey\" \"<sua-chave>\"[/]");
    AnsiConsole.MarkupLine("Ou use variavel de ambiente: [grey]GEMINI_API_KEY[/]");
    return;
}

var model = builder.Configuration["Gemini:Model"] ?? "gemini-3-flash-preview";

// Registrar serviços
builder.Services.AddSingleton<IChatClient>(sp =>
{
    var logger = sp.GetRequiredService<ILogger<Program>>();
    logger.LogInformation("Inicializando GenerativeAIChatClient com modelo: {Model}", model);
    return new GenerativeAIChatClient(apiKey, model);
});

builder.Services.AddSingleton<IRandomNumberService>(sp =>
{
    var logger = sp.GetRequiredService<ILogger<RandomNumberService>>();
    var baseService = new RandomNumberService(logger);
    return new RandomNumberServiceDecorator(baseService);
});

// Registrar McpClientService
builder.Services.AddSingleton<McpClientService>();

// Configurar AgentService com suporte a MCP
builder.Services.AddSingleton<AgentService>(sp =>
{
    var chatClient = sp.GetRequiredService<IChatClient>();
    var randomService = sp.GetRequiredService<IRandomNumberService>();
    var logger = sp.GetRequiredService<ILogger<AgentService>>();
    var mcpService = sp.GetRequiredService<McpClientService>();
    var config = sp.GetRequiredService<IConfiguration>();
    
    var agentService = new AgentService(chatClient, randomService, logger);
    
    // Tentar conectar ao MCP server se configurado
    var mcpEnabled = config.GetValue<bool>("McpServer:Enabled");
    if (mcpEnabled)
    {
        var mcpUrl = config["McpServer:Url"];
        var mcpName = config["McpServer:Name"] ?? "McpServer";
        
        if (!string.IsNullOrWhiteSpace(mcpUrl))
        {
            // Configurar headers opcionais (ex: autenticação)
            Dictionary<string, string>? headers = null;
            var authHeader = config["McpServer:Headers:Authorization"];
            if (!string.IsNullOrEmpty(authHeader))
            {
                headers = new Dictionary<string, string>
                {
                    ["Authorization"] = authHeader
                };
            }
            
            try
            {
                logger.LogInformation("Tentando conectar ao MCP server: {McpUrl}", mcpUrl);
                var mcpTools = mcpService.ConnectAsync(mcpUrl, mcpName, headers).GetAwaiter().GetResult();
                agentService.Initialize(mcpTools);
                
                AnsiConsole.MarkupLine($"[green]✓[/] Conectado ao MCP server: {mcpName}");
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Falha ao conectar ao MCP server. Continuando sem ferramentas MCP.");
                AnsiConsole.MarkupLine($"[yellow]⚠[/] Não foi possível conectar ao MCP server. Continuando sem ferramentas MCP.");
                agentService.Initialize();
            }
        }
        else
        {
            logger.LogWarning("MCP habilitado mas URL não configurada");
            agentService.Initialize();
        }
    }
    else
    {
        agentService.Initialize();
    }
    
    return agentService;
});

// Registrar HostedService para o loop de conversação
builder.Services.AddHostedService<ChatHostedService>();

// Configurar logging (opcional)
builder.Logging.SetMinimumLevel(LogLevel.Warning);

var host = builder.Build();
await host.RunAsync();
