namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignOptionCardDto
{
	public string Code { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string? ImageUrl { get; set; }

	public string? Aspect { get; set; }

	public string? Type { get; set; }

	public string? Caption { get; set; }

	public bool Wide { get; set; }
}
