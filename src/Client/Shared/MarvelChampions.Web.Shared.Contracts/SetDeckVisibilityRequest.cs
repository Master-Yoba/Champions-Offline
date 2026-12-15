namespace MarvelChampions.Web.Shared.Contracts;

public class SetDeckVisibilityRequest
{
	public string Visibility { get; set; } = "Private";

	public bool? ShowName { get; set; }
}
