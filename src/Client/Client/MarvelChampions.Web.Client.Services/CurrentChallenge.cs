using System;

namespace MarvelChampions.Web.Client.Services;

public class CurrentChallenge
{
	public string ChallengeId { get; set; } = "";

	public string Difficulty { get; set; } = "Standard";

	public string GameSessionId { get; set; } = "";

	public DateTime StartedAt { get; set; }

	public int StandardLevel { get; set; } = 1;

	public int ExpertLevel { get; set; }
}
