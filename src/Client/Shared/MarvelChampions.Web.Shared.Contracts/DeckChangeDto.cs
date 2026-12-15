using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class DeckChangeDto
{
	public DateTime At { get; set; }

	public List<DeckChangeLineDto> Lines { get; set; } = new List<DeckChangeLineDto>();
}
