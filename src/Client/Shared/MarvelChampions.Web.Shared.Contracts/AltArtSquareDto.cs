using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class AltArtSquareDto
{
	public string Id { get; set; } = "";

	public string Kind { get; set; } = "";

	public string Name { get; set; } = "";

	public string Tier { get; set; } = "";

	public bool Hidden { get; set; }

	public string? Condition { get; set; }

	public string? Why { get; set; }

	public string Source { get; set; } = "";

	public bool Unlocked { get; set; }

	public DateTime? UnlockedAt { get; set; }

	public bool Enabled { get; set; }

	public double RarityPercent { get; set; }

	public string? BaseArtUrl { get; set; }

	public string? AltArtUrl { get; set; }

	public List<string> AltArtSides { get; set; } = new List<string>();
}
