namespace MarvelChampions.Web.Shared.Contracts;

public class UpdateReminderPrefsRequest
{
	public bool OptedInLeagueRoundEnding { get; set; }

	public bool OptedInWeeklyChallenge { get; set; }

	public bool OptedInLeagueResults { get; set; }
}
