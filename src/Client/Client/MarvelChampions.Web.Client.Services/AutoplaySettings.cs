namespace MarvelChampions.Web.Client.Services;

public class AutoplaySettings
{
	public int ActionDelayMs { get; set; } = 2000;

	public int DramaticPauseMs { get; set; } = 3000;

	public bool ShowCommentary { get; set; } = true;

	public bool ShowHighlights { get; set; } = true;

	public bool SmartDecisions { get; set; } = true;

	public double PlaySpeed { get; set; } = 1.0;
}
