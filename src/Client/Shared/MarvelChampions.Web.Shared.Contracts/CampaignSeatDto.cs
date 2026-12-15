namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignSeatDto
{
	public int SeatNumber { get; set; }

	public string? HeroName { get; set; }

	public bool IsHost { get; set; }

	public bool IsYou { get; set; }

	public bool HasMember { get; set; }

	public string? MemberName { get; set; }

	public CampaignDeckOverlayDto Overlay { get; set; } = new CampaignDeckOverlayDto();
}
