using System;
using System.Collections.Generic;
using MarvelChampions.Web.Shared.Contracts;

namespace MarvelChampions.Web.Shared.Models;

public class PlayerStateDto
{
	public string PlayerId { get; set; } = string.Empty;

	public string PlayerName { get; set; } = string.Empty;

	public string HeroName { get; set; } = string.Empty;

	public string? HeroTitle { get; set; }

	public NameplateDto? PlayerTitle { get; set; }

	public int HeroRingTier { get; set; }

	public string? Aspect { get; set; }

	public int PlayerNumber { get; set; } = 1;

	public bool IsActivePlayer { get; set; } = true;

	public bool IsEliminated { get; set; }

	public int GameAreaId { get; set; }

	public int LocationNumber { get; set; }

	public int Side { get; set; }

	public string? IdentityCardId { get; set; }

	public Guid IdentityUniqueId { get; set; }

	public bool IsHeroForm { get; set; }

	public bool IsTextBoxBlanked { get; set; }

	public int Health { get; set; }

	public int MaxHealth { get; set; }

	public int Attack { get; set; }

	public int Thwart { get; set; }

	public int Defense { get; set; }

	public int Recovery { get; set; }

	public int HandSize { get; set; }

	public bool Ready { get; set; }

	public bool Stunned { get; set; }

	public bool Confused { get; set; }

	public int StunnedCount { get; set; }

	public int ConfusedCount { get; set; }

	public bool Tough { get; set; }

	public int ToughCount { get; set; }

	public bool ToughStacks { get; set; }

	public bool Weakened { get; set; }

	public bool Empowered { get; set; }

	public bool Cloaked { get; set; }

	public bool Dazed { get; set; }

	public int Retaliate { get; set; }

	public List<string> ActiveKeywords { get; set; } = new List<string>();

	public string? AltArtCaption { get; set; }

	public string? IdentityModeLabel { get; set; }

	public int Threat { get; set; }

	public List<TokenDto> Tokens { get; set; } = new List<TokenDto>();

	public bool IsConnected { get; set; }

	public bool CanChangeForm { get; set; } = true;

	public string? HeroImageUrl { get; set; }

	public string? AlterEgoImageUrl { get; set; }

	public bool IdentityHasThirdForm { get; set; }

	public List<CardDto> IdentityAttachments { get; set; } = new List<CardDto>();

	public List<CardDto> Obligations { get; set; } = new List<CardDto>();

	public List<CardDto> Allies { get; set; } = new List<CardDto>();

	public List<CardDto> Supports { get; set; } = new List<CardDto>();

	public List<CardDto> Upgrades { get; set; } = new List<CardDto>();

	public int DeckCount { get; set; }

	public int DiscardCount { get; set; }

	public int HandCount { get; set; }

	public int DealtEncounterCount { get; set; }

	public int BoostCardCount { get; set; }

	public List<CardDto>? Hand { get; set; }

	public List<CardDto>? TopOfDiscard { get; set; }

	public List<CardDto>? DiscardPile { get; set; }

	public List<CardDto>? Deck { get; set; }

	public List<CardDto>? InvocationDeck { get; set; }

	public List<CardDto>? InvocationDiscards { get; set; }

	public int InvocationDeckCount { get; set; }

	public int InvocationDiscardCount { get; set; }

	public List<CardDto>? SenseDeck { get; set; }

	public int SenseDeckCount { get; set; }

	public List<CardDto>? WeatherDeck { get; set; }

	public int WeatherDeckCount { get; set; }

	public int NinjaDeckCount { get; set; }

	public int JudgmentDeckCount { get; set; }

	public int NeoSpaceDeckCount { get; set; }

	public List<CardDto>? NeoSpaceDiscard { get; set; }

	public int? LootDeckCount { get; set; }

	public List<CardDto>? MadTitanStoneDeck { get; set; }

	public int MadTitanStoneDeckCount { get; set; }

	public List<CardDto>? NinjaSet { get; set; }

	public CardDto? RevealedTopCard { get; set; }

	public bool RevealedTopCardPlayable { get; set; }

	public List<ResourceAbilityDto> AvailableResourceAbilities { get; set; } = new List<ResourceAbilityDto>();
}
