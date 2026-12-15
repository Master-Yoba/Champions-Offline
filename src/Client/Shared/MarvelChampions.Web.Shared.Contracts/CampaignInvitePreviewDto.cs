using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignInvitePreviewDto
{
	public int RunId { get; set; }

	public string CampaignId { get; set; } = string.Empty;

	public string CampaignTitle { get; set; } = string.Empty;

	public string? RunName { get; set; }

	public string? HostName { get; set; }

	public int ChapterIndex { get; set; }

	public int ChapterCount { get; set; }

	public string Status { get; set; } = "Active";

	public List<CampaignInviteSeatDto> Seats { get; set; } = new List<CampaignInviteSeatDto>();

	public bool YouAreMember { get; set; }

	public bool CanJoin { get; set; }

	public string? Reason { get; set; }
}
