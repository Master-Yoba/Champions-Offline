using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace MarvelChampions.Web.Shared.Contracts;

public class LaunchChapterRequest
{
	[Required]
	[StringLength(100)]
	public string CampaignId { get; set; } = string.Empty;

	[MaxLength(4)]
	public List<CampaignSeatRequest> Seats { get; set; } = new List<CampaignSeatRequest>();
}
