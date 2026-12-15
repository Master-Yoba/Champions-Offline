namespace MarvelChampions.Web.Shared.Models;

public class SchemeDto
{
	public string SchemeId { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string Type { get; set; } = string.Empty;

	public int BaseThreat { get; set; }

	public int ThreatIncrement { get; set; }

	public int? ThreatLimit { get; set; }

	public int CurrentThreat { get; set; }

	public bool CanThwart { get; set; } = true;

	public string? AbilityText { get; set; }
}
