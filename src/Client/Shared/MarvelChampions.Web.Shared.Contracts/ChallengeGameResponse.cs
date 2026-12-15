namespace MarvelChampions.Web.Shared.Contracts;

public class ChallengeGameResponse
{
	public string GameSessionId { get; set; } = string.Empty;

	public string AttemptId { get; set; } = string.Empty;

	public ChallengeLinkDto Challenge { get; set; } = new ChallengeLinkDto();
}
