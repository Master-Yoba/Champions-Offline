using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignCooperationDto
{
	public bool Open { get; set; }

	public string? ClosedReason { get; set; }

	public List<CampaignCooperationRowDto> Rows { get; set; } = new List<CampaignCooperationRowDto>();

	public List<CampaignCooperationCardDto> Area { get; set; } = new List<CampaignCooperationCardDto>();

	public List<CampaignCooperationSeatDto> Seats { get; set; } = new List<CampaignCooperationSeatDto>();

	public CampaignCooperationVictoryDto? LastVictory { get; set; }
}
