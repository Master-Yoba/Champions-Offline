namespace MarvelChampions.Web.Shared.Validation;

public class ValidationWarning
{
	public string Code { get; set; } = string.Empty;

	public string Message { get; set; } = string.Empty;

	public string? Suggestion { get; set; }
}
