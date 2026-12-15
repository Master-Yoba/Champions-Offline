namespace MarvelChampions.Web.Shared.Models;

public class ModuleDto
{
	public string ModuleId { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public int DifficultyRating { get; set; }

	public string Set { get; set; } = string.Empty;

	public string? Description { get; set; }

	public bool Released { get; set; } = true;
}
