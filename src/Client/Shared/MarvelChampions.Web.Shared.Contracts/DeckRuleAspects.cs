namespace MarvelChampions.Web.Shared.Contracts;

public static class DeckRuleAspects
{
	public const string Aggression = "Aggression";

	public const string Justice = "Justice";

	public const string Leadership = "Leadership";

	public const string Protection = "Protection";

	public const string Pool = "Pool";

	public const string Determination = "Determination";

	public const string Venomized = "Venomized";

	public const string Basic = "Basic";

	public static readonly string[] Standard = new string[4] { "Aggression", "Justice", "Leadership", "Protection" };

	public static readonly string[] All = new string[7] { "Aggression", "Justice", "Leadership", "Protection", "Pool", "Determination", "Venomized" };
}
