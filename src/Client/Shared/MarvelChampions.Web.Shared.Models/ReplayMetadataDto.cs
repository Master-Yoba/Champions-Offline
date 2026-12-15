using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class ReplayMetadataDto
{
	public string Id { get; set; } = "";

	public string GameId { get; set; } = "";

	public string GameName { get; set; } = "";

	public DateTime RecordedAt { get; set; }

	public int TotalTurns { get; set; }

	public int TotalFrames { get; set; }

	public List<string> Players { get; set; } = new List<string>();

	public string Villain { get; set; } = "";

	public string? Outcome { get; set; }

	public bool IsPublic { get; set; }

	public int ViewCount { get; set; }

	public bool IsOwner { get; set; }

	public string? OwnerName { get; set; }
}
