namespace MarvelChampions.Web.Shared.Models;

public class ValidationError
{
	public string Code { get; set; } = "";

	public string Message { get; set; } = "";

	public ValidationErrorType Type { get; set; }

	public string? CardId { get; set; }
}
