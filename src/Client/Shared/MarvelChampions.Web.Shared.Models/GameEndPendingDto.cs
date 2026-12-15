namespace MarvelChampions.Web.Shared.Models;

public class GameEndPendingDto
{
	public bool Won { get; set; }

	public string? Message { get; set; }

	public int Seat { get; set; }

	public string? PlayerName { get; set; }

	public bool CanAnswer { get; set; }

	public bool WaitsForQuestion { get; set; }
}
