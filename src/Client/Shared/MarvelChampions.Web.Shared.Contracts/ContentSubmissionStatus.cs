namespace MarvelChampions.Web.Shared.Contracts;

public static class ContentSubmissionStatus
{
	public const string Pending = "Pending";

	public const string Approved = "Approved";

	public const string Building = "Building";

	public const string Ready = "Ready";

	public const string NeedsChanges = "NeedsChanges";

	public const string Rejected = "Rejected";

	public const string Withdrawn = "Withdrawn";

	public static readonly string[] All = new string[7] { "Pending", "Approved", "Building", "Ready", "NeedsChanges", "Rejected", "Withdrawn" };

	public static string Label(string status)
	{
		return status switch
		{
			"Pending" => "Waiting for review",
			"Approved" => "In the build queue",
			"Building" => "Being built",
			"Ready" => "Ready to play",
			"NeedsChanges" => "Needs a fix from you",
			"Rejected" => "Not taken",
			"Withdrawn" => "Withdrawn",
			_ => status,
		};
	}
}
