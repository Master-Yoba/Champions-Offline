namespace MarvelChampions.Web.Shared.Models;

public class TargetOptionDto
{
	public string TargetId { get; set; } = string.Empty;

	public string TargetName { get; set; } = string.Empty;

	public string TargetType { get; set; } = string.Empty;

	public int? Health { get; set; }

	public int? MaxHealth { get; set; }

	public int? Threat { get; set; }
}
