using System.ComponentModel;
using Microsoft.Extensions.Logging;

namespace TryMAF.Services;

/// <summary>
/// Implementação do serviço de geração de números aleatórios.
/// </summary>
public class RandomNumberService : IRandomNumberService
{
	private readonly ILogger<RandomNumberService> _logger;

	public RandomNumberService(ILogger<RandomNumberService> logger)
	{
		_logger = logger;
	}

	[Description("Gera um numero aleatorio entre um valor minimo e maximo.")]
	public int GerarNumeroAleatorio(
		[Description("O valor minimo (inclusive). Padrao: 1")] int minimo = 1,
		[Description("O valor maximo (inclusive). Padrao: 100")] int maximo = 100)
	{
		if (minimo > maximo)
		{
			_logger.LogWarning("Valores invertidos detectados. Minimo: {Minimo}, Maximo: {Maximo}", minimo, maximo);
			(minimo, maximo) = (maximo, minimo);
		}

		var numero = Random.Shared.Next(minimo, maximo + 1);
		_logger.LogInformation("Numero aleatorio gerado: {Numero} (entre {Minimo} e {Maximo})", numero, minimo, maximo);

		return numero;
	}
}
