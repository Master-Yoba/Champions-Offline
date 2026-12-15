namespace MarvelChampions.Web.Shared.Contracts;

public static class ReleaseStage
{
	public const string Built = "Built";

	public const string DesignerTesting = "DesignerTesting";

	public const string Fixing = "Fixing";

	public const string ReleaseApproved = "ReleaseApproved";

	public const string Public = "Public";

	public static readonly string[] All = new string[5] { "Built", "DesignerTesting", "Fixing", "ReleaseApproved", "Public" };

	public static string Label(string stage)
	{
		return stage switch
		{
			"Built" => "Built",
			"DesignerTesting" => "Designer testing",
			"Fixing" => "Fixing",
			"ReleaseApproved" => "Release approved",
			"Public" => "Public",
			_ => stage,
		};
	}

	public static string Owner(string stage)
	{
		return stage switch
		{
			"Built" => "Admin",
			"DesignerTesting" => "Designer",
			"Fixing" => "Us",
			"ReleaseApproved" => "Admin",
			_ => "",
		};
	}
}
