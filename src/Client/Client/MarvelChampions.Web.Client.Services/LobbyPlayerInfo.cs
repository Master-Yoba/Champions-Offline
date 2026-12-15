namespace MarvelChampions.Web.Client.Services;

public class LobbyPlayerInfo
{
	public string PlayerId { get; set; } = string.Empty;

	public string HeroId { get; set; } = string.Empty;

	public bool IsReady { get; set; }

	public bool IsConnected { get; set; }
}
