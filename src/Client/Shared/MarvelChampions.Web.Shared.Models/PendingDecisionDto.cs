using System;
using System.Collections.Generic;

namespace MarvelChampions.Web.Shared.Models;

public class PendingDecisionDto
{
	public string DecisionId { get; set; } = string.Empty;

	public int OwnerPlayerNumber { get; set; }

	public string DecisionType { get; set; } = string.Empty;

	public string Prompt { get; set; } = string.Empty;

	public string? AttackerName { get; set; }

	public int DefendRequestFromPlayerNumber { get; set; }

	public bool DefendRequestIsOffer { get; set; }

	public List<int> DefendOfferDeclinedSeats { get; set; } = new List<int>();

	public string? AttackSourceName { get; set; }

	public string? AttackTriggerKind { get; set; }

	public Guid? AttackerUniqueId { get; set; }

	public string? TargetName { get; set; }

	public int? IncomingDamage { get; set; }

	public string? IncomingThreat { get; set; }

	public int BoostIconsMin { get; set; }

	public int BoostIconsMax { get; set; }

	public int PendingBoostCount { get; set; }

	public bool AttackPiercing { get; set; }

	public List<DefenderOptionDto> Options { get; set; } = new List<DefenderOptionDto>();

	public bool DefenderSelected { get; set; }

	public bool AttackAlreadyDefended { get; set; }

	public List<InterruptOptionDto> InterruptOptions { get; set; } = new List<InterruptOptionDto>();

	public string? TriggerType { get; set; }

	public string? TriggerDescription { get; set; }

	public string? AttackLine { get; set; }

	public string? DefenseNote { get; set; }

	public TriggerTargetCardDto? TriggerTargetCard { get; set; }

	public TriggerTargetCardDto? TriggerSourceCard { get; set; }

	public List<CardChoiceOptionDto> CardChoiceOptions { get; set; } = new List<CardChoiceOptionDto>();

	public CardDto? SourceCard { get; set; }

	public string? SourceCardShortName { get; set; }

	public bool AllowPass { get; set; }

	public bool AllowCancel { get; set; }

	public int MinSelections { get; set; } = 1;

	public int MaxSelections { get; set; } = 1;

	public string? VillainPhaseStepType { get; set; }

	public int? EncounterRevealIndex { get; set; }

	public int? EncounterRevealTotal { get; set; }

	public string? VillainPhaseStepDetails { get; set; }

	public List<EncounterCardDto> RevealedEncounterCards { get; set; } = new List<EncounterCardDto>();

	public List<BoostCardDto>? VillainPhaseBoostCards { get; set; }

	public ResourceRequirementsDto? ResourceRequirements { get; set; }

	public List<IndirectDamageTargetDto>? IndirectDamageTargets { get; set; }

	public int? TotalIndirectDamage { get; set; }

	public string? AllocationUnit { get; set; }

	public bool ShowBoostIcons { get; set; }

	public Dictionary<string, int>? BoostIconCounts { get; set; }

	public int? TotalBoostDamage { get; set; }

	public List<CardDto>? PlaceableCards { get; set; }

	public List<BinOptionDto>? Bins { get; set; }
}
