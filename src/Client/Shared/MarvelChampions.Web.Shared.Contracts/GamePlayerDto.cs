namespace MarvelChampions.Web.Shared.Contracts;

public class GamePlayerDto
{
	public string UserId { get; set; } = string.Empty;

	public string DisplayName { get; set; } = string.Empty;

	public NameplateDto? Title { get; set; }

	public int HeroRingTier { get; set; }

	public string? PublicSlug { get; set; }

	public int PlayerNumber { get; set; }

	public string? HeroName { get; set; }

	public string? DeckName { get; set; }

	public bool IsReady { get; set; }

	public bool IsConnected { get; set; }

	public int ReconnectSecondsLeft { get; set; }

	public bool CanRemove { get; set; }

	public bool IsHost { get; set; }

	public string? Aspect { get; set; }

	public long? MarvelCdbDeckId { get; set; }

	public int Side { get; set; }
}
