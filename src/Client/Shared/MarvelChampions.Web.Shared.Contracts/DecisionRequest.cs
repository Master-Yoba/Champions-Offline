using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class DecisionRequest
{
	public string DecisionId { get; set; } = Guid.NewGuid().ToString();

	public string PlayerId { get; set; } = string.Empty;

	public DecisionType Type { get; set; }

	public string Prompt { get; set; } = string.Empty;

	public int MinSelections { get; set; }

	public int MaxSelections { get; set; }

	public List<SelectableOption> Options { get; set; } = new List<SelectableOption>();

	public int? TimeoutSeconds { get; set; }

	public bool IsOptional { get; set; }
}
