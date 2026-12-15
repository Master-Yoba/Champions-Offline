using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class DeckProblemDto
{
	public DeckProblemSeverity Severity { get; set; }

	public string Code { get; set; } = "";

	public string Message { get; set; } = "";

	public List<string> CardIds { get; set; } = new List<string>();
}
