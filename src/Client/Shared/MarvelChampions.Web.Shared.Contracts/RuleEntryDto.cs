using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class RuleEntryDto
{
	public string Id { get; set; } = "";

	public string Title { get; set; } = "";

	public int Page { get; set; }

	public string Kind { get; set; } = "rule";

	public string? Product { get; set; }

	public string? Card { get; set; }

	public string Summary { get; set; } = "";

	public string? Question { get; set; }

	public string? Answer { get; set; }

	public string Status { get; set; } = "todo";

	public string Handling { get; set; } = "";

	public List<string> Gaps { get; set; } = new List<string>();

	public string? NaReason { get; set; }

	public List<string> Refs { get; set; } = new List<string>();
}
