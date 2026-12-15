using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignDeckOverlayDto
{
	public List<CampaignCardRefDto> Added { get; set; } = new List<CampaignCardRefDto>();

	public List<string> Banned { get; set; } = new List<string>();

	public bool DeckLocked { get; set; }

	public List<CampaignCardRefDto> LockedCards { get; set; } = new List<CampaignCardRefDto>();
}
