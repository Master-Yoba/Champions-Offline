namespace MarvelChampions.Web.Shared.Contracts;

public class ImportSkippedCardDto
{
	public string Code { get; set; } = "";

	public int Copies { get; set; }

	public string Name { get; set; } = "";

	public string Reason { get; set; } = "";

	public string Url { get; set; } = "";
}
