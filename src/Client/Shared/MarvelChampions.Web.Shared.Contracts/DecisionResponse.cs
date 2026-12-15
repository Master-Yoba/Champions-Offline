using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class DecisionResponse
{
	public string DecisionId { get; set; } = string.Empty;

	public string PlayerId { get; set; } = string.Empty;

	public List<string> SelectedOptionIds { get; set; } = new List<string>();

	public Dictionary<string, object>? AdditionalData { get; set; }
}
