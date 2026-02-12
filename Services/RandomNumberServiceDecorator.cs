using Spectre.Console;

namespace TryMAF.Services;

/// <summary>
/// Decorator que adiciona feedback visual às chamadas do RandomNumberService.
/// </summary>
public class RandomNumberServiceDecorator : IRandomNumberService
{
	private readonly IRandomNumberService _innerService;

	public RandomNumberServiceDecorator(IRandomNumberService innerService)
	{
		_innerService = innerService;
	}

	public int GerarNumeroAleatorio(int minimo = 1, int maximo = 100)
	{
		var numero = _innerService.GerarNumeroAleatorio(minimo, maximo);
		
		// Adiciona feedback visual
		AnsiConsole.MarkupLine($"[dim]?? Ferramenta chamada: GerarNumeroAleatorio({minimo}, {maximo}) = {numero}[/]");
		
		return numero;
	}
}
