using System;

namespace MarvelChampions.Web.Shared.Contracts;

public class NameplateTitleDto
{
	public string Id { get; set; } = "";

	public string Title { get; set; } = "";

	public int Tier { get; set; }

	public string Kind { get; set; } = "";

	public string Source { get; set; } = "";

	public DateTime EarnedAt { get; set; }

	public double HeldBy { get; set; }
}
