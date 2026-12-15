namespace MarvelChampions.Web.Shared.Models;

public class ContentUnlockInfoDto
{
	public string ContentId { get; set; } = string.Empty;

	public string ContentType { get; set; } = string.Empty;

	public string DisplayName { get; set; } = string.Empty;

	public bool IsUnlocked { get; set; }

	public int? UnlockLevel { get; set; }

	public string? UnlockRequirement { get; set; }
}
