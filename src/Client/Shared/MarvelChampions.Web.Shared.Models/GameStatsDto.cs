using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class GameStatsDto
{
	public string GameId { get; set; } = string.Empty;

	public string Result { get; set; } = string.Empty;

	public string ResultMessage { get; set; } = string.Empty;

	public int TotalTurns { get; set; }

	public TimeSpan GameDuration { get; set; }

	public string HeroName { get; set; } = string.Empty;

	public string AspectName { get; set; } = string.Empty;

	public List<string> AspectNames { get; set; } = new List<string>();

	public int FinalHeroHealth { get; set; }

	public int MaxHeroHealth { get; set; }

	public int TimesFlipped { get; set; }

	public List<PlayerGameStatsDto> Players { get; set; } = new List<PlayerGameStatsDto>();

	public int DamageDealt { get; set; }

	public int ThreatRemoved { get; set; }

	public string VillainName { get; set; } = string.Empty;

	public int VillainStage { get; set; }

	public int VillainHealth { get; set; }

	public int VillainMaxHealth { get; set; }

	public int MainSchemeStage { get; set; }

	public int MainSchemeThreat { get; set; }

	public int TotalThreatOnBoard { get; set; }

	public List<CardStatDto> HeroCardsPlayed { get; set; } = new List<CardStatDto>();

	public List<CardStatDto> VillainCardsRevealed { get; set; } = new List<CardStatDto>();

	public int TotalCardsPlayed { get; set; }

	public int TotalCardsDrawn { get; set; }

	public int TotalResourcesGenerated { get; set; }

	public int AlliesPlayed { get; set; }

	public int AlliesDefeated { get; set; }

	public List<string> FinalAllies { get; set; } = new List<string>();

	public int EventsPlayed { get; set; }

	public int UpgradesPlayed { get; set; }

	public int SupportsPlayed { get; set; }

	public int TimesDefended { get; set; }

	public int DamagePrevented { get; set; }

	public int AttacksUndefended { get; set; }

	public int TotalAttacks { get; set; }

	public int EncounterCardsDrawn { get; set; }

	public int MinionsDefeated { get; set; }

	public int TreacheryCardsRevealed { get; set; }

	public int SideSchemesDefeated { get; set; }

	public int BoostCardsDrawn { get; set; }

	public int TimesStunned { get; set; }

	public int TimesConfused { get; set; }

	public int TimesTough { get; set; }

	public int StatusEffectsApplied { get; set; }

	public List<MostUsedCardDto> MostPlayedCards { get; set; } = new List<MostUsedCardDto>();

	public List<MostUsedCardDto> MostDrawnCards { get; set; } = new List<MostUsedCardDto>();

	public List<TurnStatDto> TurnStats { get; set; } = new List<TurnStatDto>();
}
