using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class NarrationStateDto
{
	public string? CurrentAction { get; set; }

	public string? CurrentActionDetail { get; set; }

	public string? CurrentPhase { get; set; }

	public string? CurrentStep { get; set; }

	public List<GameEventDto> RecentEvents { get; set; } = new List<GameEventDto>();

	public List<DefeatNoticeDto> DefeatNotices { get; set; } = new List<DefeatNoticeDto>();
}
