using System;

namespace MarvelChampions.Web.Shared.Contracts;

public class ChallengeAttemptDto
{
	public string Id { get; set; } = string.Empty;

	public string? PlayerName { get; set; }

	public string? Result { get; set; }

	public int TurnCount { get; set; }

	public DateTime StartedAt { get; set; }

	public DateTime? CompletedAt { get; set; }

	public string? ReplayId { get; set; }
}
