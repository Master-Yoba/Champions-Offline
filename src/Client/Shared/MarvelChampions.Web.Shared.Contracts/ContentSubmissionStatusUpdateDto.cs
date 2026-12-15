namespace MarvelChampions.Web.Shared.Contracts;

public class ContentSubmissionStatusUpdateDto
{
	public string Status { get; set; } = "";

	public string? StatusNote { get; set; }

	public string? AdminNote { get; set; }
}
