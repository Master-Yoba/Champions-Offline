using System;

namespace MarvelChampions.Web.Shared.Models;

public class BeatRevealDto
{
	public string Kind { get; set; } = "";

	public int Index { get; set; }

	public int Total { get; set; }

	public string? AbilityText { get; set; }

	public Guid CardId { get; set; }

	public string Name { get; set; } = "";

	public string Type { get; set; } = "";

	public string? ImageUrl { get; set; }

	public int BoostIcons { get; set; }

	public string? Source { get; set; }

	public Guid SourceId { get; set; }

	public string? SourceImageUrl { get; set; }
}
