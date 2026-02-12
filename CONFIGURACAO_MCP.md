# Exemplo de configuração com MCP Server

Para conectar a um MCP server HTTP, adicione as seguintes configurações:

## 1. Instale o pacote NuGet do MCP SDK

```bash
dotnet add package ModelContextProtocol --prerelease
```

## 2. Configure o MCP Server no appsettings.json ou user-secrets

```json
{
  "Gemini": {
    "ApiKey": "sua-chave-aqui",
    "Model": "gemini-2.0-flash-exp"
  },
  "McpServer": {
    "Enabled": true,
    "Url": "https://learn.microsoft.com/api/mcp",
    "Name": "Microsoft Learn MCP",
    "Headers": {
      "Authorization": "Bearer seu-token-aqui"
    }
  }
}
```

## 3. Atualize o Program.cs para conectar ao MCP Server

```csharp
// Registrar serviços
builder.Services.AddSingleton<IChatClient>(sp =>
{
	var logger = sp.GetRequiredService<ILogger<Program>>();
	logger.LogInformation("Inicializando GenerativeAIChatClient com modelo: {Model}", model);
	return new GenerativeAIChatClient(apiKey, model);
});

builder.Services.AddSingleton<IRandomNumberService, RandomNumberService>();
builder.Services.AddSingleton<McpClientService>();

// Configurar AgentService com MCP (se habilitado)
builder.Services.AddSingleton<AgentService>(sp =>
{
	var chatClient = sp.GetRequiredService<IChatClient>();
	var randomService = sp.GetRequiredService<IRandomNumberService>();
	var logger = sp.GetRequiredService<ILogger<AgentService>>();
	var mcpService = sp.GetRequiredService<McpClientService>();
	var config = sp.GetRequiredService<IConfiguration>();
	
	var agentService = new AgentService(chatClient, randomService, logger);
	
	// Conectar ao MCP server se configurado
	var mcpEnabled = config.GetValue<bool>("McpServer:Enabled");
	if (mcpEnabled)
	{
		var mcpUrl = config["McpServer:Url"];
		var mcpName = config["McpServer:Name"] ?? "McpServer";
		
		// Headers opcionais para autenticação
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
			var mcpTools = mcpService.ConnectAsync(mcpUrl!, mcpName, headers).GetAwaiter().GetResult();
			agentService.Initialize(mcpTools);
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Falha ao conectar ao MCP server. Continuando sem ferramentas MCP.");
			agentService.Initialize();
		}
	}
	else
	{
		agentService.Initialize();
	}
	
	return agentService;
});
```

## 4. Exemplos de MCP Servers Públicos

### Microsoft Learn MCP Server
```json
{
  "McpServer": {
    "Enabled": true,
    "Url": "https://learn.microsoft.com/api/mcp",
    "Name": "Microsoft Learn"
  }
}
```

### GitHub MCP Server (local via npx)
Para servidores locais, você precisaria usar `StdioClientTransport` ao invés de `SseClientTransport`:

```csharp
var mcpClient = await McpClientFactory.CreateAsync(new StdioClientTransport(new()
{
    Name = "GitHub",
    Command = "npx",
    Arguments = ["-y", "@modelcontextprotocol/server-github"],
}));
```

## 5. Testando

Execute o aplicativo e faça perguntas que possam usar as ferramentas MCP:

- "Busque documentação sobre Azure Functions"
- "Procure exemplos de código C# para autenticação"
- "Gere um número aleatório entre 1 e 50" (usa ferramenta local)

O agente irá automaticamente escolher entre as ferramentas locais e MCP conforme necessário!
