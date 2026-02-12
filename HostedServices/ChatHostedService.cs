using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Spectre.Console;
using TryMAF.Services;

namespace TryMAF.HostedServices;

/// <summary>
/// Serviço hospedado responsável pelo loop de conversação interativa.
/// </summary>
public class ChatHostedService : IHostedService
{
	private readonly AgentService _agentService;
	private readonly IHostApplicationLifetime _lifetime;
	private readonly ILogger<ChatHostedService> _logger;

	public ChatHostedService(
		AgentService agentService,
		IHostApplicationLifetime lifetime,
		ILogger<ChatHostedService> logger)
	{
		_agentService = agentService;
		_lifetime = lifetime;
		_logger = logger;
	}

	public Task StartAsync(CancellationToken cancellationToken)
	{
		_logger.LogInformation("ChatHostedService iniciado");

		// Executa o loop de conversação em uma task separada
		_ = Task.Run(() => ExecuteChatLoopAsync(cancellationToken), cancellationToken);

		return Task.CompletedTask;
	}

	public Task StopAsync(CancellationToken cancellationToken)
	{
		_logger.LogInformation("ChatHostedService finalizado");
		return Task.CompletedTask;
	}

	private async Task ExecuteChatLoopAsync(CancellationToken cancellationToken)
	{
		try
		{
			AnsiConsole.MarkupLine("[bold]Agent Framework + Gemini[/]");
			AnsiConsole.MarkupLine("[dim]Com suporte a function calling! ??[/]");
			AnsiConsole.MarkupLine("Digite [grey]/sair[/] para encerrar.\n");
			AnsiConsole.MarkupLine("[dim]Experimente: \"Gere um numero aleatorio entre 1 e 10\"[/]\n");

			while (!cancellationToken.IsCancellationRequested)
			{
				var input = AnsiConsole.Prompt(
					new TextPrompt<string>("[green]>[/]")
						.AllowEmpty()
				).Trim();

				if (string.Equals(input, "/sair", StringComparison.OrdinalIgnoreCase) ||
					string.Equals(input, "sair", StringComparison.OrdinalIgnoreCase) ||
					string.Equals(input, "exit", StringComparison.OrdinalIgnoreCase))
				{
					break;
				}

				if (string.IsNullOrWhiteSpace(input))
				{
					continue;
				}

				var response = await _agentService.RunAsync(input, cancellationToken);
				var responseText = response.Text?.Trim();

				if (string.IsNullOrWhiteSpace(responseText))
				{
					AnsiConsole.MarkupLine("[red]Sem resposta do modelo.[/]");
					continue;
				}

				AnsiConsole.MarkupLine($"[yellow]Bot:[/] {Markup.Escape(responseText)}");
			}
		}
		catch (OperationCanceledException)
		{
			_logger.LogInformation("ChatHostedService cancelado");
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Erro no ChatHostedService");
		}
		finally
		{
			// Para a aplicação quando o loop terminar
			_lifetime.StopApplication();
		}
	}
}
