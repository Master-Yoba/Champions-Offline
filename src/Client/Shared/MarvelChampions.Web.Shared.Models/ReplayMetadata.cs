using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace MarvelChampions.Web.Shared.Models;

public class ReplayMetadata
{
	public string? ServerId { get; set; }

	public string GameId { get; set; } = "";

	public string GameName { get; set; } = "";

	public DateTime RecordedAt { get; set; } = DateTime.UtcNow;

	public TimeSpan Duration { get; set; }

	public int TotalTurns { get; set; }

	public List<string> Players { get; set; } = new List<string>();

	public string Villain { get; set; } = "";

	public string? Outcome { get; set; }

	public string? ChallengeLinkId { get; set; }

	public string? AttemptId { get; set; }

	[JsonIgnore]
	public bool IsPublic { get; set; }

	[JsonIgnore]
	public bool IsOwner { get; set; }

	[JsonIgnore]
	public int ViewCount { get; set; }
}
