using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class CardDto
{
	public Guid UniqueId { get; set; }

	public string CardId { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string Type { get; set; } = string.Empty;

	public string CardType { get; set; } = string.Empty;

	public string? Aspect { get; set; }

	public int? Cost { get; set; }

	public List<string> Traits { get; set; } = new List<string>();

	public string? Text { get; set; }

	public int? HitPoints { get; set; }

	public bool Unique { get; set; }

	public int MaxPerDeck { get; set; } = 3;

	public List<CardResourceDto> Resources { get; set; } = new List<CardResourceDto>();

	public List<string> Keywords { get; set; } = new List<string>();

	public string Set { get; set; } = string.Empty;

	public string? ImageUrl { get; set; }

	public string? OwnerName { get; set; }

	public string? AbilityText { get; set; }

	public bool Released { get; set; } = true;

	public string? FlavorText { get; set; }

	public List<string> Tags { get; set; } = new List<string>();

	public string? Id { get; set; }

	public string? MarvelCdbId { get; set; }

	public bool IgnoreForHandSize { get; set; }

	public int? Attack { get; set; }

	public int? Thwart { get; set; }

	public int? Defense { get; set; }

	public int? Health { get; set; }

	public int? MaxHealth { get; set; }

	public int? Recovery { get; set; }

	public int? HandSize { get; set; }

	public int? AttackConsequential { get; set; }

	public int? ThwartConsequential { get; set; }

	public int? Stage { get; set; }

	public int? Scheme { get; set; }

	public int? BaseThreat { get; set; }

	public int? ThreatIncrement { get; set; }

	public int? ThreatLimit { get; set; }

	public int? Threat { get; set; }

	public bool Ready { get; set; } = true;

	public bool FaceUp { get; set; } = true;

	public bool Stunned { get; set; }

	public bool Confused { get; set; }

	public int StunnedCount { get; set; }

	public int ConfusedCount { get; set; }

	public bool Tough { get; set; }

	public int ToughCount { get; set; }

	public bool Cloaked { get; set; }

	public bool Dazed { get; set; }

	public bool Weakened { get; set; }

	public bool Empowered { get; set; }

	public int Retaliate { get; set; }

	public List<string> ActiveKeywords { get; set; } = new List<string>();

	public List<TokenDto> Tokens { get; set; } = new List<TokenDto>();

	public int? BoostIcons { get; set; }

	public int AccelerationIcons { get; set; }

	public bool HideFlipSide { get; set; }

	public string? DebugFlipImageUrl { get; set; }

	public bool HasThirdSide { get; set; }

	public bool CanPlay { get; set; } = true;

	public bool OnCall { get; set; }

	public string? CannotPlayReason { get; set; }

	public bool VariableCost { get; set; }

	public bool HasRequirement { get; set; }

	public bool CanOverpay { get; set; }

	public bool IsPhantom { get; set; }

	public bool CanUseAbility { get; set; }

	public string? ForOther { get; set; }

	public int OtherAmount { get; set; }

	public List<string> DoubleResourcesWhenPaying { get; set; } = new List<string>();

	public bool SharesIdentityTrait { get; set; }

	public bool DoublingIsOptional { get; set; }

	public int ExtraResourcePotential { get; set; }

	public string? ExtraResourceSymbol { get; set; }

	public List<CardDto> AttachedCards { get; set; } = new List<CardDto>();
}
