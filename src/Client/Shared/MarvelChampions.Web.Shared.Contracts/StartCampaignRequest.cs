using System.ComponentModel.DataAnnotations;

namespace MarvelChampions.Web.Shared.Contracts;

public class StartCampaignRequest
{
	[Required]
	[StringLength(100)]
	public string CampaignId { get; set; } = string.Empty;

	public bool Expert { get; set; }

	public bool DeckRestrictions { get; set; }

	[StringLength(100)]
	public string? Name { get; set; }

	public int? StandardTier { get; set; }

	public int? ExpertTier { get; set; }

	public bool AnotherRun { get; set; }
}
