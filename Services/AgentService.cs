using Microsoft.Agents.AI;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace TryMAF.Services;

/// <summary>
/// Serviço responsável pela execução do agente de IA.
/// </summary>
public class AgentService
{
    private readonly IChatClient _chatClient;
    private readonly IRandomNumberService _randomNumberService;
    private readonly ILogger<AgentService> _logger;
    private AIAgent? _agent;
    private AgentSession _session;

    public AgentService(
        IChatClient chatClient,
        IRandomNumberService randomNumberService,
        ILogger<AgentService> logger)
    {
        _chatClient = chatClient;
        _randomNumberService = randomNumberService;
        _logger = logger;
    }

    /// <summary>
    /// Inicializa o agente com as ferramentas locais e opcionalmente ferramentas MCP.
    /// </summary>
    public void Initialize(IEnumerable<AITool>? mcpTools = null)
    {
        var tools = new List<AITool>
        {
            AIFunctionFactory.Create(_randomNumberService.GerarNumeroAleatorio)
        };

        // Adiciona ferramentas MCP se fornecidas
        if (mcpTools is not null)
        {
            tools.AddRange(mcpTools);
            _logger.LogInformation("Agente inicializado com {LocalToolCount} ferramenta(s) local(is) e {McpToolCount} ferramenta(s) MCP",
                1, mcpTools.Count());
        }
        else
        {
            _logger.LogInformation("Agente inicializado com {LocalToolCount} ferramenta(s) local(is)", 1);
        }

        // Cria o agente com todas as ferramentas
        _agent = new ChatClientAgent(
            _chatClient,
            instructions: "Voce e um assistente prestativo e direto. Use as ferramentas disponiveis quando necessario para ajudar o usuario.",
            name: "GeminiBot",
            tools: [.. tools]);

        _logger.LogInformation("AgentService inicializado com sucesso");
    }

    /// <summary>
    /// Executa o agente com uma mensagem do usuário.
    /// </summary>
    public async Task<AgentResponse> RunAsync(string input, CancellationToken cancellationToken = default)
    {
        if (_agent is null)
        {
            throw new InvalidOperationException("Agente não foi inicializado. Chame Initialize() primeiro.");
        }

        _session ??= await _agent.CreateSessionAsync(CancellationToken.None);

        _logger.LogDebug("Executando agente com input: {Input}", input);
        var response = await _agent.RunAsync(input, _session, cancellationToken: cancellationToken);
        return response;
    }
}

