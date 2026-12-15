using System;

namespace MarvelChampions.Web.Shared.Contracts;

public class EmailReminderPreferencesDto
{
	public bool OptedInLeagueRoundEnding { get; set; }

	public bool OptedInWeeklyChallenge { get; set; }

	public bool OptedInLeagueResults { get; set; }

	public DateTime? LastSentLeagueRoundEnding { get; set; }

	public DateTime? LastSentWeeklyChallenge { get; set; }

	public DateTime? LastSentLeagueResults { get; set; }

	public Guid UnsubscribeToken { get; set; }
}
