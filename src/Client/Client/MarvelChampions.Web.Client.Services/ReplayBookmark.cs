namespace MarvelChampions.Web.Client.Services;

public class ReplayBookmark
{
	public int FrameIndex { get; set; }

	public string Name { get; set; } = "";

	public BookmarkType Type { get; set; }
}
