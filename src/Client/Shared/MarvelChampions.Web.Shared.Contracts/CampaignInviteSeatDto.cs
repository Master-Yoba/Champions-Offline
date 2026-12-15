namespace MarvelChampions.Web.Shared.Contracts;

public class CampaignInviteSeatDto
{
	public int SeatNumber { get; set; }

	public string? HeroName { get; set; }

	public bool Taken { get; set; }

	public string? MemberName { get; set; }
}
