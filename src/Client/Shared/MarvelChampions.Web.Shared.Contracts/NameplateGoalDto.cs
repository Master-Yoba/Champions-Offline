namespace MarvelChampions.Web.Shared.Contracts;

public class NameplateGoalDto
{
	public int Tier { get; set; }

	public string Title { get; set; } = "";

	public string Condition { get; set; } = "";

	public bool Open { get; set; }
}
