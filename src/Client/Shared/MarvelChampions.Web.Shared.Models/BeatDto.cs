using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class BeatDto
{
	public long Seq { get; set; }

	public string Caption { get; set; } = "";

	public bool VillainPhase { get; set; }

	public List<BeatChangeDto> Changes { get; set; } = new List<BeatChangeDto>();

	public BeatRevealDto? Reveal { get; set; }
}
