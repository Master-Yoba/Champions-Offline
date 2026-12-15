using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignInterludeChoiceDto
{
	public string Id { get; set; } = string.Empty;

	public string Key { get; set; } = string.Empty;

	public int Seat { get; set; }

	public bool IsTableWide { get; set; }

	public string Label { get; set; } = string.Empty;

	public List<CampaignChoiceOptionDto> Options { get; set; } = new List<CampaignChoiceOptionDto>();

	public CampaignOptionCardDto? SubjectCard { get; set; }

	public bool DistinctAcrossSeats { get; set; }

	public int DeciderSeat { get; set; }

	public string? DeciderName { get; set; }

	public bool YouDecide { get; set; }

	public List<CampaignVoteDto> Votes { get; set; } = new List<CampaignVoteDto>();

	public string? Decision { get; set; }

	public int? DecidedBySeat { get; set; }

	public DateTime? DecidedAt { get; set; }
}
