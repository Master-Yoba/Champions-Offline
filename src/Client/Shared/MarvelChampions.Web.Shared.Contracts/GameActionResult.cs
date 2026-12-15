namespace MarvelChampions.Web.Shared.Contracts;

public class GameActionResult
{
	public bool Success { get; set; }

	public string? ErrorMessage { get; set; }

	public DecisionRequest? PendingDecision { get; set; }

	public static GameActionResult Succeeded()
	{
		return new GameActionResult
		{
			Success = true
		};
	}

	public static GameActionResult Failed(string message)
	{
		return new GameActionResult
		{
			Success = false,
			ErrorMessage = message
		};
	}

	public static GameActionResult Pending(DecisionRequest decision)
	{
		return new GameActionResult
		{
			Success = true,
			PendingDecision = decision
		};
	}
}
