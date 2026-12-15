namespace MarvelChampions.Web.Shared.Models;

public class UndoStepDto
{
	public string Description { get; set; } = "";

	public int Seat { get; set; }

	public string? BlockedReason { get; set; }
}
