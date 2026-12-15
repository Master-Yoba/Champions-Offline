namespace MarvelChampions.Web.Shared.Contracts;

public class LaunchChapterResponse
{
	public string GameId { get; set; } = string.Empty;

	public string ChapterTitle { get; set; } = string.Empty;

	public int ChapterNumber { get; set; }
}
