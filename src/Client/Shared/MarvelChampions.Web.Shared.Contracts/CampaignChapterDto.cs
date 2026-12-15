using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignChapterDto
{
	public string Id { get; set; } = string.Empty;

	public string Title { get; set; } = string.Empty;

	public int Number { get; set; }

	public string VillainId { get; set; } = string.Empty;

	public string VillainName { get; set; } = string.Empty;

	public List<string> ModuleNames { get; set; } = new List<string>();

	public string Prologue { get; set; } = string.Empty;

	public string Epilogue { get; set; } = string.Empty;

	public List<string> SetupInstructions { get; set; } = new List<string>();

	public bool IsComplete { get; set; }

	public bool IsCurrent { get; set; }

	public bool IsLocked { get; set; }

	public List<CampaignOfferDto> Offers { get; set; } = new List<CampaignOfferDto>();
}
