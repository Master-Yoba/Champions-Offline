namespace MarvelChampions.Web.Shared.Contracts;

public class EndeavorCardDto
{
	public string Id { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string Aspect { get; set; } = string.Empty;

	public int Cycle { get; set; }

	public string ImageUrl { get; set; } = string.Empty;

	public bool IsNew { get; set; }
}
