using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignRunDto
{
	public int Id { get; set; }

	public string CampaignId { get; set; } = string.Empty;

	public string? CampaignTitle { get; set; }

	public string? HostName { get; set; }

	public int? YourSeat { get; set; }

	public string? InviteCode { get; set; }

	public string? Name { get; set; }

	public int ChapterIndex { get; set; }

	public bool Completed { get; set; }

	public string Status { get; set; } = "Active";

	public bool IsExpert { get; set; }

	public int StandardTier { get; set; } = 1;

	public int ExpertTier { get; set; }

	public bool IsHost { get; set; }

	public bool IsPractice { get; set; }

	public int Attempts { get; set; }

	public string? CurrentGameId { get; set; }

	public List<string> Identities { get; set; } = new List<string>();

	public List<CampaignLogEntryDto> Log { get; set; } = new List<CampaignLogEntryDto>();

	public List<CampaignSeatDto> Seats { get; set; } = new List<CampaignSeatDto>();

	public CampaignChapterResultDto? LastResult { get; set; }

	public DateTime CreatedAt { get; set; }

	public DateTime? LastPlayedAt { get; set; }

	public DateTime? CompletedAt { get; set; }
}
