using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class BuilderPreconDto
{
	public string PreconId { get; set; } = "";

	public List<string> Aspects { get; set; } = new List<string>();

	public DeckDraftDto Draft { get; set; } = new DeckDraftDto();
}
