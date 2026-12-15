namespace MarvelChampions.Web.Shared.Contracts;

public class EndeavorMilestoneDto
{
	public string Id { get; set; } = string.Empty;

	public string Title { get; set; } = string.Empty;

	public string Description { get; set; } = string.Empty;

	public bool Achieved { get; set; }
}
