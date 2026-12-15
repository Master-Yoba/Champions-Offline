namespace MarvelChampions.Web.Shared.Contracts;

public class UpdateProfileRequest
{
	public string? Slug { get; set; }

	public string? DisplayName { get; set; }

	public string? Bio { get; set; }

	public bool IsPublic { get; set; }

	public bool? ShowNameOnSharedDecks { get; set; }
}
