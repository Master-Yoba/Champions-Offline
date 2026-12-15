namespace MarvelChampions.Web.Shared.Contracts;

public class ReleaseTrackUpdateDto
{
	public string Name { get; set; } = "";

	public string Stage { get; set; } = "";

	public string? Note { get; set; }
}
