namespace MarvelChampions.Web.Shared.Models;

public class ValidationWarning
{
	public string Code { get; set; } = "";

	public string Message { get; set; } = "";

	public string? Suggestion { get; set; }
}
