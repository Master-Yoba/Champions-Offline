using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class NameplateGameResultDto
{
	public List<NameplateTitleDto> Earned { get; set; } = new List<NameplateTitleDto>();
}
