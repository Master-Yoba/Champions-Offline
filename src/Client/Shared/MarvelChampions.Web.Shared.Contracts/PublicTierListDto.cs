using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class PublicTierListDto
{
	public string Key { get; set; } = "";

	public string Title { get; set; } = "";

	public string Reading { get; set; } = "";

	public List<PublicTierEntryDto> Entries { get; set; } = new List<PublicTierEntryDto>();
}
