using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class EndeavorGameRewardsDto
{
	public bool HasProfile { get; set; }

	public bool Applied { get; set; }

	public List<EndeavorCardDto> Cards { get; set; } = new List<EndeavorCardDto>();

	public List<string> Milestones { get; set; } = new List<string>();

	public List<string> PoolsOpened { get; set; } = new List<string>();

	public int PendingRecruitments { get; set; }
}
