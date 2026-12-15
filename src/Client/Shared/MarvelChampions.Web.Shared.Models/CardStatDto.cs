namespace MarvelChampions.Web.Shared.Models;

public class CardStatDto
{
	public string CardName { get; set; } = string.Empty;

	public string CardType { get; set; } = string.Empty;

	public string Aspect { get; set; } = string.Empty;

	public int TimesPlayed { get; set; }

	public int FirstPlayedTurn { get; set; }

	public decimal AverageTurnPlayed { get; set; }
}
