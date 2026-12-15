using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class EndeavorLibraryDto
{
	public int UnlockedCount { get; set; }

	public int TotalCount { get; set; }

	public int MaxCycle { get; set; }

	public List<EndeavorLibraryCardDto> Cards { get; set; } = new List<EndeavorLibraryCardDto>();
}
