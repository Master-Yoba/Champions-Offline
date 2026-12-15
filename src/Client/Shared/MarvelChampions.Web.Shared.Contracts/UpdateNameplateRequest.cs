namespace MarvelChampions.Web.Shared.Contracts;

public class UpdateNameplateRequest
{
	public string? WornTitleId { get; set; }

	public bool Hidden { get; set; }

	public NameplateDynamic? Dynamic { get; set; }
}
