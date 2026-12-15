using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class XPAwardResultDto
{
	public int TotalXP { get; set; }

	public List<XPAwardItemDto> Awards { get; set; } = new List<XPAwardItemDto>();

	public bool LeveledUp { get; set; }

	public int? NewLevel { get; set; }

	public int? PreviousLevel { get; set; }

	public List<ContentUnlockDto> NewUnlocks { get; set; } = new List<ContentUnlockDto>();
}
