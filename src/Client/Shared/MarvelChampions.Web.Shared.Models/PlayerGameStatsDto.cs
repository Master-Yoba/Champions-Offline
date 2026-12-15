using System.Collections.Generic;
using MarvelChampions.Web.Shared.Contracts;

namespace MarvelChampions.Web.Shared.Models;

public class PlayerGameStatsDto
{
	public int PlayerNumber { get; set; }

	public string HeroName { get; set; } = string.Empty;

	public string? DisplayName { get; set; }

	public string? PlayerName { get; set; }

	public NameplateDto? PlayerTitle { get; set; }

	public int HeroRingTier { get; set; }

	public string AspectName { get; set; } = string.Empty;

	public List<string> AspectNames { get; set; } = new List<string>();

	public int FinalHeroHealth { get; set; }

	public int MaxHeroHealth { get; set; }

	public long? MarvelCdbDeckId { get; set; }

	public string? DeckName { get; set; }

	public int DamageToVillains { get; set; }

	public int DamageToMinions { get; set; }

	public int ThreatFromMainSchemes { get; set; }

	public int ThreatFromSideSchemes { get; set; }

	public int DamagePrevented { get; set; }

	public int AttacksDefended { get; set; }

	public int CardsPlayed { get; set; }

	public List<MostUsedCardDto> MostPlayedCards { get; set; } = new List<MostUsedCardDto>();
}
