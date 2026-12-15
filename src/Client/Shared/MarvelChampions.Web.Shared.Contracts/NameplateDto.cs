namespace MarvelChampions.Web.Shared.Contracts;

public class NameplateDto
{
	public string Title { get; set; } = "";

	public int BadgeCount { get; set; }

	public int BadgeTier => NameplateTiers.BadgeTier(BadgeCount);

	public string BadgeText => $"Beaten {BadgeCount} different {((BadgeCount == 1) ? "villain" : "villains")} on Expert";

	public int Tier { get; set; }

	public string Source { get; set; } = "";

	public string Kind { get; set; } = "";

	public double HeldBy { get; set; }

	public string Describe()
	{
		return NameplateTiers.Name(Tier) + " title, earned " + NameplateTiers.Against(Kind, Source) + "." + ((HeldBy > 0.0) ? (" Held by " + NameplateTiers.Share(HeldBy) + " of players.") : "");
	}
}
