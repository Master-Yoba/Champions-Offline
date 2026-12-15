using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class AltArtGameResultDto
{
	public List<AltArtSquareDto> Unlocked { get; set; } = new List<AltArtSquareDto>();

	public List<AltArtHintDto> Hints { get; set; } = new List<AltArtHintDto>();
}
