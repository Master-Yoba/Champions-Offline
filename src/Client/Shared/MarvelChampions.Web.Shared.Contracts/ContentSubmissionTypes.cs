namespace MarvelChampions.Web.Shared.Contracts;

public static class ContentSubmissionTypes
{
	public const string Hero = "Hero";

	public const string Scenario = "Scenario";

	public const string ModularSet = "Modular set";

	public const string PlayerCards = "Player cards";

	public static readonly string[] All = new string[4] { "Hero", "Scenario", "Modular set", "Player cards" };
}
