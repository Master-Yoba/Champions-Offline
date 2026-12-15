using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Contracts;

public class AdminReplayDto
{
	public string Id { get; set; } = string.Empty;

	public string GameId { get; set; } = string.Empty;

	public string GameName { get; set; } = string.Empty;

	public string UserId { get; set; } = string.Empty;

	public string? UserDisplayName { get; set; }

	public DateTime RecordedAt { get; set; }

	public int TotalTurns { get; set; }

	public int TotalFrames { get; set; }

	public string HeroName { get; set; } = string.Empty;

	public string VillainName { get; set; } = string.Empty;

	public List<string> Modules { get; set; } = new List<string>();

	public string Difficulty { get; set; } = string.Empty;

	public string? Outcome { get; set; }

	public long FileSizeBytes { get; set; }

	public string? ChallengeLinkId { get; set; }

	public string? ChallengeName { get; set; }

	public bool IsFromChallenge { get; set; }
}
