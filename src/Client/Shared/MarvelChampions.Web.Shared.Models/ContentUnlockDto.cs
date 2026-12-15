namespace MarvelChampions.Web.Shared.Models;

public class ContentUnlockDto
{
	public string Type { get; set; } = string.Empty;

	public string Id { get; set; } = string.Empty;

	public int Level { get; set; }

	public string? DisplayName { get; set; }
}
