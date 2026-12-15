namespace MarvelChampions.Web.Shared.Contracts;

public class SetCampaignDifficultyRequest
{
	public int StandardTier { get; set; } = 1;

	public int ExpertTier { get; set; }
}
