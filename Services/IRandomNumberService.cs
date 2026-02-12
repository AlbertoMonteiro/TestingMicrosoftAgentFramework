namespace TryMAF.Services;

/// <summary>
/// Serviço para geração de números aleatórios.
/// </summary>
public interface IRandomNumberService
{
	/// <summary>
	/// Gera um número aleatório entre um valor mínimo e máximo.
	/// </summary>
	/// <param name="minimo">O valor mínimo (inclusive). Padrão: 1</param>
	/// <param name="maximo">O valor máximo (inclusive). Padrão: 100</param>
	/// <returns>Um número aleatório entre os valores especificados.</returns>
	int GerarNumeroAleatorio(int minimo = 1, int maximo = 100);
}
