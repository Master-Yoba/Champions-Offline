using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class PromptHost : ComponentBase
{
	private const string Pass = "pass";

	private const string Decline = "none";

	private readonly Dictionary<string, int> _damage = new Dictionary<string, int>();

	private readonly List<(string Card, string Bin)> _bins = new List<(string, string)>();

	private string? _heldCard;

	private readonly List<Guid> _picked = new List<Guid>();

	private readonly HashSet<string> _pickedIds = new HashSet<string>();

	private string? _forDecision;

	private InterruptOptionDto? _interrupt;

	private HandPayment _pp = new HandPayment();

	private string _payKey = "";

	[Parameter]
	public PendingDecisionDto? Decision { get; set; }

	[Parameter]
	public PendingCardPaymentDto? Payment { get; set; }

	[Parameter]
	public PendingAcknowledgmentDto? Acknowledgment { get; set; }

	[Parameter]
	public VillainLedgerDto? Ledger { get; set; }

	private bool ShowLiveLedger
	{
		get
		{
			VillainLedgerDto ledger = Ledger;
			if (ledger != null && ledger.Live)
			{
				List<VillainLedgerEntryDto> entries = ledger.Entries;
				if (entries != null && entries.Count > 0)
				{
					return Decision?.DecisionType != "VillainPhaseStep";
				}
			}
			return false;
		}
	}

	[Parameter]
	public List<CardDto> Hand { get; set; } = new List<CardDto>();

	[Parameter]
	public List<CardDto> AttachedPlayables { get; set; } = new List<CardDto>();

	[Parameter]
	public List<PlayerStateDto> Seats { get; set; } = new List<PlayerStateDto>();

	private string StepSource
	{
		get
		{
			if (Seats.Count < 2 || Decision == null)
			{
				return "Villain phase";
			}
			string text = Seats.FirstOrDefault((PlayerStateDto s) => s.PlayerNumber == Decision.OwnerPlayerNumber)?.HeroName;
			if (text == null || text.Length <= 0)
			{
				return "Villain phase";
			}
			return "Villain phase: " + text;
		}
	}

	private List<CardDto> HandInHand => Hand.Where((CardDto c) => !c.IsPhantom).ToList();

	[Parameter]
	public List<ResourceAbilityDto> ResourceAbilities { get; set; } = new List<ResourceAbilityDto>();

	[CascadingParameter]
	public CardPeek? Peek { get; set; }

	[Parameter]
	public bool GameOver { get; set; }

	[Parameter]
	public bool Victory { get; set; }

	[Parameter]
	public string? ResultMessage { get; set; }

	[Parameter]
	public bool DiscardPhase { get; set; }

	[Parameter]
	public int HandSizeLimit { get; set; } = 6;

	[Parameter]
	public EventCallback<List<string>> OnDiscard { get; set; }

	[Parameter]
	public EventCallback<string> OnChoice { get; set; }

	[Parameter]
	public EventCallback<string> OnDefender { get; set; }

	[Parameter]
	public bool NumberKeys { get; set; }

	[Parameter]
	public EventCallback<InterruptDecision> OnInterrupt { get; set; }

	[Parameter]
	public EventCallback OnContinue { get; set; }

	[Parameter]
	public EventCallback OnAcknowledge { get; set; }

	[Parameter]
	public EventCallback<List<string>> OnMulligan { get; set; }

	[Parameter]
	public EventCallback<List<string>> OnPay { get; set; }

	[Parameter]
	public EventCallback OnCancelPayment { get; set; }

	[Parameter]
	public EventCallback<string?> OnLightCard { get; set; }

	[Parameter]
	public Func<string?, string?>? EngagedWith { get; set; }

	[Parameter]
	public bool CanGoBack { get; set; }

	[Parameter]
	public string? BackTitle { get; set; }

	[Parameter]
	public EventCallback OnBack { get; set; }

	private string StepText => PhaseStep.Text(Decision);

	private int HeldForHandSize => HandInHand.Count((CardDto c) => !c.IgnoreForHandSize);

	private int MustDiscard => Math.Max(0, HeldForHandSize - HandSizeLimit);

	private string DiscardText
	{
		get
		{
			if (MustDiscard <= 0)
			{
				if (HeldForHandSize >= HandSizeLimit)
				{
					return "Nothing to discard";
				}
				return $"Draw {HandSizeLimit - HeldForHandSize} back up to {HandSizeLimit}";
			}
			return $"Discard down to {HandSizeLimit}";
		}
	}

	private string DiscardHint
	{
		get
		{
			if (MustDiscard <= 0)
			{
				return BoardV2.DiscardOptionalHint(HeldForHandSize, HandSizeLimit);
			}
			return $"{HeldForHandSize} in hand, {HandSizeLimit} allowed. Pick {MustDiscard} to discard, then draw back up.";
		}
	}

	private string DiscardConfirmLabel
	{
		get
		{
			if (_picked.Count != 0)
			{
				return $"Discard {_picked.Count} and draw up";
			}
			return "Draw back up";
		}
	}

	private string PayLabel => $"Pay {Payment?.CurrentCost ?? 0} to play this";

	private string ConfirmLabel
	{
		get
		{
			if (!PayingResources && !PricedPicks)
			{
				if (_pickedIds.Count <= 0)
				{
					return "Confirm";
				}
				return $"Confirm {_pickedIds.Count}";
			}
			if (_pickedIds.Count <= 0)
			{
				return "Spend";
			}
			return $"Spend {PickedValue}";
		}
	}

	private int IndirectAssigned => _damage.Values.Sum();

	private int IndirectCap => Math.Min((Decision?.TotalIndirectDamage).GetValueOrDefault(), (Decision?.IndirectDamageTargets ?? new List<IndirectDamageTargetDto>()).Sum((IndirectDamageTargetDto t) => t.MaxAssignable));

	private int IndirectLeft => IndirectCap - IndirectAssigned;

	private int IndirectUnassignable => (Decision?.TotalIndirectDamage).GetValueOrDefault() - IndirectCap;

	private string IndirectHint
	{
		get
		{
			if (IndirectLeft <= 0)
			{
				return "All assigned. Check what each is left on.";
			}
			return $"{IndirectLeft} still to assign. Press + or the number of the character." + ((IndirectUnassignable > 0) ? $" {IndirectUnassignable} cannot be assigned to anyone and is lost." : "");
		}
	}

	private bool IsAmongSplit => !string.IsNullOrEmpty(Decision?.AllocationUnit);

	private bool IsThreatSplit => Decision?.AllocationUnit == "threat";

	private bool IsCounterSplit => Decision?.AllocationUnit == "counters";

	private bool IsHealSplit => Decision?.AllocationUnit == "heal";

	private string SplitUnit
	{
		get
		{
			if (!IsThreatSplit)
			{
				if (!IsCounterSplit)
				{
					if (!IsHealSplit)
					{
						return "damage";
					}
					return "healing";
				}
				return "counters";
			}
			return "threat";
		}
	}

	private string SplitConfirmLabel
	{
		get
		{
			if (IsAmongSplit)
			{
				if (!IsThreatSplit)
				{
					if (!IsCounterSplit)
					{
						if (!IsHealSplit)
						{
							return "Deal the damage";
						}
						return "Heal the damage";
					}
					return "Place the counters";
				}
				return "Remove the threat";
			}
			return "Assign the damage";
		}
	}

	private string AmongHint
	{
		get
		{
			if (IndirectLeft <= 0)
			{
				return "All assigned. Check what each is left on.";
			}
			return $"{IndirectLeft} {SplitUnit} still to assign. Use + and - on each card." + ((IndirectUnassignable > 0) ? $" {IndirectUnassignable} has nowhere to go and is lost." : "");
		}
	}

	private IEnumerable<CardDto> Placeable => Decision?.PlaceableCards ?? new List<CardDto>();

	private IEnumerable<CardDto> Unplaced => Placeable.Where((CardDto c) => !IsPlaced(c.UniqueId.ToString()));

	private bool AllPlaced
	{
		get
		{
			if (Placeable.Any())
			{
				return !Unplaced.Any();
			}
			return false;
		}
	}

	private string BinHint
	{
		get
		{
			if (_heldCard == null)
			{
				if (!AllPlaced)
				{
					return "Tap a card, then tap where it goes.";
				}
				return "Tap a placed card to take it back.";
			}
			return "Now choose where it goes: tap it, or press its number.";
		}
	}

	private string PayTally => _pp.Tally;

	private List<ResourceAbilityDto> PayAbilities => ((_interrupt == null) ? null : (Decision?.InterruptOptions?.FirstOrDefault((InterruptOptionDto o) => o.InterruptId == _interrupt.InterruptId)?.PaymentResourceAbilities ?? _interrupt.PaymentResourceAbilities)) ?? ResourceAbilities;

	private CardDto? PaymentSubject
	{
		get
		{
			object obj;
			if (Payment != null)
			{
				obj = Hand.FirstOrDefault((CardDto c) => c.UniqueId.ToString() == Payment.CardUniqueId);
				if (obj == null)
				{
					return Hand.FirstOrDefault((CardDto c) => c.CardId == Payment.CardId);
				}
			}
			else
			{
				obj = null;
			}
			return (CardDto?)obj;
		}
	}

	private CardDto? InterruptSource
	{
		get
		{
			object obj;
			if (_interrupt != null)
			{
				obj = Hand.FirstOrDefault((CardDto c) => c.UniqueId == _interrupt.SourceCardUniqueId);
				if (obj == null)
				{
					obj = AttachedPlayables.FirstOrDefault((CardDto c) => c.UniqueId == _interrupt.SourceCardUniqueId);
					if (obj == null)
					{
						obj = Hand.FirstOrDefault((CardDto c) => c.CardId == _interrupt.SourceCardId);
						if (obj == null)
						{
							return Hand.FirstOrDefault((CardDto c) => c.UniqueId.ToString() == _interrupt.SourceCardId);
						}
					}
				}
			}
			else
			{
				obj = null;
			}
			return (CardDto?)obj;
		}
	}

	private bool AllForced
	{
		get
		{
			PendingDecisionDto? decision = Decision;
			if (decision != null && decision.InterruptOptions.Count > 0)
			{
				return Decision.InterruptOptions.All((InterruptOptionDto o) => o.IsForced);
			}
			return false;
		}
	}

	private string InterruptPayLabel => $"Pay {(_interrupt?.Cost).GetValueOrDefault()} to use this";

	private Guid PaymentCardUniqueId
	{
		get
		{
			if (!Guid.TryParse(Payment?.CardUniqueId, out var result))
			{
				return Guid.Empty;
			}
			return result;
		}
	}

	private bool Multi
	{
		get
		{
			PendingDecisionDto decision = Decision;
			if (decision == null || decision.MaxSelections <= 1)
			{
				return PayingResources;
			}
			return true;
		}
	}

	private bool PayingResources => (Decision?.ResourceRequirements?.Total).GetValueOrDefault() > 1;

	private bool PricedPicks
	{
		get
		{
			if (!PayingResources)
			{
				List<CardChoiceOptionDto> list = Decision?.CardChoiceOptions;
				if (list != null && list.Count > 0)
				{
					return list.All((CardChoiceOptionDto o) =>
					{
						Dictionary<string, int> resourceValues = o.ResourceValues;
						return resourceValues != null && resourceValues.Count > 0;
					});
				}
			}
			return false;
		}
	}

	private int PayCap
	{
		get
		{
			if (!PayingResources)
			{
				return Decision?.MaxSelections ?? 1;
			}
			return Math.Max(Decision.ResourceRequirements.Total, Decision.MaxSelections);
		}
	}

	private string? MultiHint
	{
		get
		{
			if (!PayingResources)
			{
				if (!PricedPicks)
				{
					if (!Multi)
					{
						return null;
					}
					return "Choose " + ((Decision.MinSelections == Decision.MaxSelections) ? $"{Decision.MinSelections}" : $"{Decision.MinSelections} to {Decision.MaxSelections}") + ".";
				}
				return null;
			}
			return CostHint;
		}
	}

	private string CostHint
	{
		get
		{
			ResourceRequirementsDto resourceRequirements = Decision.ResourceRequirements;
			(int Mental, int Physical, int Energy, int Wild) tuple = Counted();
			int item = tuple.Mental;
			int item2 = tuple.Physical;
			int item3 = tuple.Energy;
			int item4 = tuple.Wild;
			List<string> list = new List<string>();
			if (resourceRequirements.MentalPhysicalPooled)
			{
				if (resourceRequirements.Mental + resourceRequirements.Physical > item + item2)
				{
					list.Add($"{resourceRequirements.Mental + resourceRequirements.Physical - item - item2} mental or physical");
				}
			}
			else
			{
				if (resourceRequirements.Mental > item)
				{
					list.Add($"{resourceRequirements.Mental - item} mental");
				}
				if (resourceRequirements.Physical > item2)
				{
					list.Add($"{resourceRequirements.Physical - item2} physical");
				}
			}
			if (resourceRequirements.Energy > item3)
			{
				list.Add($"{resourceRequirements.Energy - item3} energy");
			}
			int num = item4 - resourceRequirements.Wild;
			int num2 = resourceRequirements.TypedShortfall(item, item2, item3);
			int num3 = resourceRequirements.Total - (item + item2 + item3 + item4);
			if (list.Count == 0 && num3 > 0)
			{
				list.Add($"{num3} more");
			}
			int num4 = resourceRequirements.MinDifferentTypes - DistinctTypes();
			if (num4 > 0)
			{
				list.Add($"{num4} of a type you have not picked");
			}
			if (list.Count == 0 || (num >= num2 && num3 <= 0))
			{
				return "That covers it.";
			}
			return "Still to pay: " + string.Join(", ", list) + ".";
		}
	}

	private int PickedValue
	{
		get
		{
			var (num, num2, num3, num4) = Counted();
			return num + num2 + num3 + num4;
		}
	}

	private bool CostCovered
	{
		get
		{
			ResourceRequirementsDto resourceRequirements = Decision.ResourceRequirements;
			(int Mental, int Physical, int Energy, int Wild) tuple = Counted();
			int item = tuple.Mental;
			int item2 = tuple.Physical;
			int item3 = tuple.Energy;
			int item4 = tuple.Wild;
			int num = resourceRequirements.TypedShortfall(item, item2, item3);
			if (item4 - resourceRequirements.Wild < num)
			{
				return false;
			}
			if (DistinctTypes() < resourceRequirements.MinDifferentTypes)
			{
				return false;
			}
			return item + item2 + item3 + item4 >= resourceRequirements.Total;
		}
	}

	private string PaymentHint
	{
		get
		{
			string text;
			if (Payment == null)
			{
				text = "";
			}
			else if (Payment.OriginalCost > Payment.CurrentCost)
			{
				text = $" Reduced from {Payment.OriginalCost}.";
			}
			else
			{
				text = ((Payment.OriginalCost < Payment.CurrentCost) ? $" Increased from {Payment.OriginalCost}." : "");
			}
			CardDto cardDto = ((_pp.Target == null) ? null : Hand.FirstOrDefault((CardDto c) => !string.IsNullOrEmpty(c.ForOther) && c.OtherAmount > 0 && ResourceValue.Matches(_pp.Target, c.ForOther)));
			string text2 = ((cardDto == null) ? "" : $" {cardDto.Name} is worth {cardDto.OtherAmount} here.");
			List<string> list = Payment?.Requirement;
			string text3 = ((list != null && list.Count > 0) ? (" Needs " + string.Join(" and ", from r in list
				group r by r.ToLowerInvariant() into g
				select $"{g.Count()} {g.Key}") + " among them (wild counts).") : "");
			return "Spend cards from your hand, or a resource ability." + text + text3 + text2;
		}
	}

	private List<DefenderOptionDto> DefendOrder => Decision?.Options?.OrderBy((DefenderOptionDto o) => o.IsOtherPlayer).ToList() ?? new List<DefenderOptionDto>();

	private string DefendPrompt
	{
		get
		{
			if (Decision == null || Seats.Count <= 1 || Decision.AttackAlreadyDefended || string.IsNullOrEmpty(Decision.AttackerName))
			{
				return Decision?.Prompt ?? "";
			}
			PlayerStateDto playerStateDto = Seats.FirstOrDefault((PlayerStateDto s) => s.PlayerNumber == Decision.OwnerPlayerNumber);
			if (playerStateDto != null)
			{
				return Decision.AttackerName + " attacks " + playerStateDto.HeroName + " - choose a defender";
			}
			return Decision.Prompt;
		}
	}

	private PlayerStateDto? OfferingSeat => Seats.FirstOrDefault((PlayerStateDto s) => s.PlayerNumber == Decision?.DefendRequestFromPlayerNumber);

	private string OffererHero
	{
		get
		{
			string text = OfferingSeat?.HeroName;
			if (text == null || text.Length <= 0)
			{
				return "your team-mate";
			}
			return text;
		}
	}

	private string OfferPrompt
	{
		get
		{
			PlayerStateDto offeringSeat = OfferingSeat;
			string text = Decision?.Options?.FirstOrDefault()?.Name;
			if (offeringSeat == null || string.IsNullOrEmpty(text) || string.IsNullOrEmpty(Decision?.AttackerName))
			{
				return Decision?.Prompt ?? "";
			}
			string text2 = ((!string.IsNullOrEmpty(offeringSeat.PlayerName) && offeringSeat.PlayerName != offeringSeat.HeroName) ? offeringSeat.PlayerName : $"Player {offeringSeat.PlayerNumber}");
			return ((text == offeringSeat.HeroName) ? (text + " (" + text2 + ")") : $"{text} ({offeringSeat.HeroName}, {text2})") + " offers to defend you against " + Decision.AttackerName + "'s attack";
		}
	}

	private (int Low, int High)? BoostSwing
	{
		get
		{
			int num = Decision?.PendingBoostCount ?? 0;
			if (num <= 0 || Decision == null)
			{
				return null;
			}
			if (Decision.BoostIconsMax <= 0 && Decision.BoostIconsMin <= 0)
			{
				return null;
			}
			return (num * Decision.BoostIconsMin, num * Decision.BoostIconsMax);
		}
	}

	private string DefendConfirmText => $"{Decision?.AttackerName} attacks for {Decision?.IncomingDamage}";

	private string? DefendSource
	{
		get
		{
			if (string.IsNullOrEmpty(Decision?.AttackSourceName))
			{
				if (!(Decision?.AttackTriggerKind == "Quickstrike"))
				{
					return Decision?.AttackerName;
				}
				return "Quickstrike";
			}
			return Decision.AttackSourceName;
		}
	}

	private string? DefendProvenance
	{
		get
		{
			switch (Decision?.AttackTriggerKind)
			{
			case "Treachery":
				if (!string.IsNullOrEmpty(Decision.AttackSourceName))
				{
					return Decision.AttackSourceName + " makes " + Decision.AttackerName + " attack.";
				}
				return "An encounter card makes this attack happen.";
			case "Card":
				if (!string.IsNullOrEmpty(Decision.AttackSourceName))
				{
					return Decision.AttackSourceName + " makes " + Decision.AttackerName + " attack.";
				}
				break;
			case "Quickstrike":
				return Decision.AttackerName + " has Quickstrike: it attacks as it engages you.";
			}
			return null;
		}
	}

	private string? DefendHint
	{
		get
		{
			string defendShape = DefendShape;
			if (string.IsNullOrEmpty(DefendProvenance))
			{
				return defendShape;
			}
			if (!string.IsNullOrEmpty(defendShape))
			{
				return DefendProvenance + " " + defendShape;
			}
			return DefendProvenance;
		}
	}

	private string? DefendShape
	{
		get
		{
			int? num = Decision?.IncomingDamage;
			if (!num.HasValue || num.GetValueOrDefault() <= 0)
			{
				return null;
			}
			string value = (string.IsNullOrEmpty(Decision.TargetName) ? "" : (", aimed at " + Decision.TargetName));
			int pendingBoostCount = Decision.PendingBoostCount;
			if (pendingBoostCount > 0)
			{
				(int, int)? boostSwing = BoostSwing;
				string text;
				if (boostSwing.HasValue)
				{
					(int, int) valueOrDefault = boostSwing.GetValueOrDefault();
					text = $", {Decision.IncomingDamage + valueOrDefault.Item1}–{Decision.IncomingDamage + valueOrDefault.Item2} in total";
				}
				else
				{
					text = "";
				}
				string value2 = text;
				return $"{Decision.AttackerName} is attacking: {Decision.IncomingDamage} base + {Boosts(pendingBoostCount)} still face down{value2}{value}.";
			}
			return $"{Decision.AttackerName} is attacking for {Decision.IncomingDamage}{value}.";
		}
	}

	[Inject]
	private ResponsePrefs Prefs { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (DiscardPhase)
		{
			__builder.OpenComponent<CaptionBox>(0);
			__builder.AddComponentParameter(1, "Source", "End of turn");
			__builder.AddComponentParameter(2, "Text", RuntimeHelpers.TypeCheck(DiscardText));
			__builder.AddComponentParameter(3, "Hint", RuntimeHelpers.TypeCheck(DiscardHint));
			__builder.AddAttribute(4, "Actions", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.OpenComponent<Button>(5);
				renderTreeBuilder.AddComponentParameter(6, "Weight", "primary");
				renderTreeBuilder.AddComponentParameter(7, "Disabled", RuntimeHelpers.TypeCheck(_picked.Count < MustDiscard));
				renderTreeBuilder.AddComponentParameter(8, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)ConfirmDiscard)));
				renderTreeBuilder.AddAttribute(9, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(10, DiscardConfirmLabel);
				}));
				renderTreeBuilder.CloseComponent();
				if (CanGoBack)
				{
					renderTreeBuilder.OpenComponent<Button>(11);
					renderTreeBuilder.AddComponentParameter(12, "Weight", "quiet");
					renderTreeBuilder.AddComponentParameter(13, "Icon", "undo");
					renderTreeBuilder.AddComponentParameter(14, "Title", RuntimeHelpers.TypeCheck(BackTitle));
					renderTreeBuilder.AddComponentParameter(15, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnBack)));
					renderTreeBuilder.AddAttribute(16, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
					{
						renderTreeBuilder2.AddContent(17, "Undo");
					}));
					renderTreeBuilder.CloseComponent();
				}
			}));
			__builder.CloseComponent();
			__builder.AddMarkupContent(18, "\n    ");
			__builder.OpenElement(19, "div");
			__builder.AddAttribute(20, "class", "prompt__cards");
			foreach (CardDto c in HandInHand)
			{
				bool flag = _picked.Contains(c.UniqueId);
				__builder.OpenComponent<Card>(21);
				__builder.AddComponentParameter(22, "Art", RuntimeHelpers.TypeCheck(c.ImageUrl));
				__builder.AddComponentParameter(23, "Name", RuntimeHelpers.TypeCheck(c.Name));
				__builder.AddComponentParameter(24, "Size", "mini");
				__builder.AddComponentParameter(25, "ShowName", RuntimeHelpers.TypeCheck(value: true));
				__builder.AddComponentParameter(26, "Wide", RuntimeHelpers.TypeCheck(CardShape.IsWide(c.Type)));
				__builder.AddComponentParameter(27, "AriaLabel", RuntimeHelpers.TypeCheck(DiscardLabel(c, flag)));
				__builder.AddComponentParameter(28, "Targetable", RuntimeHelpers.TypeCheck(value: true));
				__builder.AddComponentParameter(29, "Targeted", RuntimeHelpers.TypeCheck(flag));
				__builder.AddComponentParameter(30, "Dimmed", RuntimeHelpers.TypeCheck(flag));
				__builder.AddComponentParameter(31, "Grabbable", RuntimeHelpers.TypeCheck(value: true));
				__builder.AddComponentParameter(32, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
				{
					Toggle(c.UniqueId);
				})));
				__builder.CloseComponent();
			}
			__builder.CloseElement();
		}
		else if (Acknowledgment != null)
		{
			__builder.OpenComponent<CaptionBox>(33);
			__builder.AddComponentParameter(34, "Source", RuntimeHelpers.TypeCheck(Acknowledgment.Title));
			__builder.AddComponentParameter(35, "Text", RuntimeHelpers.TypeCheck(Acknowledgment.Message));
			__builder.AddComponentParameter(36, "Hint", RuntimeHelpers.TypeCheck(Acknowledgment.Details));
			__builder.AddComponentParameter(37, "Tone", "result");
			__builder.AddAttribute(38, "Actions", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.OpenComponent<Button>(39);
				renderTreeBuilder.AddComponentParameter(40, "Weight", "primary");
				renderTreeBuilder.AddComponentParameter(41, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnAcknowledge)));
				renderTreeBuilder.AddComponentParameter(42, "data-spot-key", NumberKeys ? "Enter" : null);
				renderTreeBuilder.AddAttribute(43, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(44, "Continue");
				}));
				renderTreeBuilder.CloseComponent();
			}));
			__builder.CloseComponent();
			List<AcknowledgmentCardDto> cards = Acknowledgment.Cards;
			if (cards != null && cards.Count > 0)
			{
				__builder.OpenElement(45, "div");
				__builder.AddAttribute(46, "class", "prompt__cards");
				foreach (AcknowledgmentCardDto c2 in Acknowledgment.Cards)
				{
					__builder.OpenElement(47, "div");
					__builder.AddAttribute(48, "class", "ack");
					__builder.OpenComponent<Card>(49);
					__builder.AddComponentParameter(50, "Art", RuntimeHelpers.TypeCheck(c2.ImageUrl));
					__builder.AddComponentParameter(51, "Name", RuntimeHelpers.TypeCheck(c2.Name));
					__builder.AddComponentParameter(52, "Size", "mini");
					__builder.AddComponentParameter(53, "ShowName", RuntimeHelpers.TypeCheck(value: true));
					__builder.AddComponentParameter(54, "Wide", RuntimeHelpers.TypeCheck(CardShape.IsWide(c2.Type)));
					__builder.AddComponentParameter(55, "AriaLabel", RuntimeHelpers.TypeCheck(AckLabel(c2)));
					__builder.AddComponentParameter(56, "TapToZoom", RuntimeHelpers.TypeCheck(value: true));
					__builder.AddAttribute(57, "Badge", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						int? boostIcons = c2.BoostIcons;
						if (boostIcons.HasValue && boostIcons.GetValueOrDefault() > 0)
						{
							renderTreeBuilder.OpenElement(58, "span");
							renderTreeBuilder.AddAttribute(59, "class", "ack__boost");
							renderTreeBuilder.AddContent(60, new string('*', c2.BoostIcons.Value));
							renderTreeBuilder.CloseElement();
						}
					}));
					__builder.CloseComponent();
					if (!string.IsNullOrEmpty(c2.ResultText))
					{
						__builder.OpenElement(61, "span");
						__builder.AddAttribute(62, "class", "ack__result ack__result--" + (string.IsNullOrEmpty(c2.ResultType) ? "none" : c2.ResultType));
						__builder.AddContent(63, c2.ResultText);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			else if (!string.IsNullOrEmpty(Acknowledgment.ImageUrl))
			{
				__builder.OpenElement(64, "div");
				__builder.AddAttribute(65, "class", "prompt__cards");
				__builder.OpenComponent<Card>(66);
				__builder.AddComponentParameter(67, "Art", RuntimeHelpers.TypeCheck(Acknowledgment.ImageUrl));
				__builder.AddComponentParameter(68, "Name", RuntimeHelpers.TypeCheck(Acknowledgment.CardName));
				__builder.AddComponentParameter(69, "Size", "mini");
				__builder.AddComponentParameter(70, "ShowName", RuntimeHelpers.TypeCheck(value: true));
				__builder.AddComponentParameter(71, "Wide", RuntimeHelpers.TypeCheck(CardShape.IsWide(Acknowledgment.CardType)));
				__builder.AddComponentParameter(72, "AriaLabel", RuntimeHelpers.TypeCheck(Acknowledgment.CardName ?? Acknowledgment.Title));
				__builder.CloseComponent();
				__builder.CloseElement();
			}
		}
		else if (Payment != null && Decision?.DecisionType != "InterruptSelection")
		{
			__builder.OpenComponent<CaptionBox>(73);
			__builder.AddComponentParameter(74, "Source", RuntimeHelpers.TypeCheck(Payment.CardName));
			__builder.AddComponentParameter(75, "Text", RuntimeHelpers.TypeCheck(PayLabel));
			__builder.AddComponentParameter(76, "Hint", RuntimeHelpers.TypeCheck(PaymentHint));
			__builder.CloseComponent();
			__builder.AddContent(77, RenderPayment(PaymentCardUniqueId));
			__builder.AddContent(78, PayFoot("Play " + Payment.CardName, _pp.Ready, ConfirmPayment, "Cancel", () => OnCancelPayment.InvokeAsync()));
		}
		else if (Decision != null)
		{
			if (Decision.DecisionType == "Mulligan")
			{
				__builder.OpenComponent<CaptionBox>(79);
				__builder.AddComponentParameter(80, "Source", "Setup");
				__builder.AddComponentParameter(81, "Text", "Keep your opening hand, or pick cards to mulligan");
				__builder.AddComponentParameter(82, "Hint", "Most hands are worth keeping. Picked cards are discarded and replaced from your deck, once.");
				__builder.AddAttribute(83, "Actions", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.OpenComponent<Button>(84);
					renderTreeBuilder.AddComponentParameter(85, "Weight", "primary");
					renderTreeBuilder.AddComponentParameter(86, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)ConfirmMulligan)));
					renderTreeBuilder.AddAttribute(87, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
					{
						renderTreeBuilder2.AddContent(88, (_picked.Count == 0) ? "Keep this hand" : $"Mulligan {_picked.Count}");
					}));
					renderTreeBuilder.CloseComponent();
				}));
				__builder.CloseComponent();
				__builder.AddMarkupContent(89, "\n    ");
				__builder.OpenElement(90, "div");
				__builder.AddAttribute(91, "class", "prompt__cards");
				foreach (CardDto c3 in HandInHand)
				{
					bool flag2 = _picked.Contains(c3.UniqueId);
					__builder.OpenComponent<Card>(92);
					__builder.AddComponentParameter(93, "Art", RuntimeHelpers.TypeCheck(c3.ImageUrl));
					__builder.AddComponentParameter(94, "Name", RuntimeHelpers.TypeCheck(c3.Name));
					__builder.AddComponentParameter(95, "Size", "mini");
					__builder.AddComponentParameter(96, "ShowName", RuntimeHelpers.TypeCheck(value: true));
					__builder.AddComponentParameter(97, "Wide", RuntimeHelpers.TypeCheck(CardShape.IsWide(c3.Type)));
					__builder.AddComponentParameter(98, "AriaLabel", RuntimeHelpers.TypeCheck(MulliganLabel(c3, flag2)));
					__builder.AddComponentParameter(99, "Targetable", RuntimeHelpers.TypeCheck(value: true));
					__builder.AddComponentParameter(100, "Targeted", RuntimeHelpers.TypeCheck(flag2));
					__builder.AddComponentParameter(101, "Dimmed", RuntimeHelpers.TypeCheck(flag2));
					__builder.AddComponentParameter(102, "Grabbable", RuntimeHelpers.TypeCheck(value: true));
					__builder.AddComponentParameter(103, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
					{
						Toggle(c3.UniqueId);
					})));
					__builder.CloseComponent();
				}
				__builder.CloseElement();
			}
			else if (Decision.DecisionType == "DefendRequest" && Decision.DefendRequestIsOffer)
			{
				__builder.OpenComponent<CaptionBox>(104);
				__builder.AddComponentParameter(105, "Source", "Defend");
				__builder.AddComponentParameter(106, "Text", RuntimeHelpers.TypeCheck(OfferPrompt));
				__builder.AddComponentParameter(107, "Hint", RuntimeHelpers.TypeCheck($"Accepting makes {OffererHero} the target of this attack ({Decision.IncomingDamage} damage{((Decision.PendingBoostCount > 0) ? $" + {Decision.PendingBoostCount} boost card(s)" : "")}). Declining lets you choose your own defender."));
				__builder.AddAttribute(108, "Actions", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.OpenComponent<Button>(109);
					renderTreeBuilder.AddComponentParameter(110, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => OnDefender.InvokeAsync("request:decline"))));
					renderTreeBuilder.AddAttribute(111, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
					{
						renderTreeBuilder2.AddContent(112, "Decline");
					}));
					renderTreeBuilder.CloseComponent();
					renderTreeBuilder.AddMarkupContent(113, "\n            ");
					renderTreeBuilder.OpenComponent<Button>(114);
					renderTreeBuilder.AddComponentParameter(115, "Weight", "primary");
					renderTreeBuilder.AddComponentParameter(116, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => OnDefender.InvokeAsync("request:accept"))));
					renderTreeBuilder.AddAttribute(117, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
					{
						renderTreeBuilder2.AddContent(118, "Accept");
					}));
					renderTreeBuilder.CloseComponent();
				}));
				__builder.CloseComponent();
				DefenderOptionDto defenderOptionDto = Decision.Options.FirstOrDefault();
				if (defenderOptionDto != null && defenderOptionDto.ImageUrl != null)
				{
					__builder.OpenElement(119, "div");
					__builder.AddAttribute(120, "class", "prompt__cards");
					__builder.OpenComponent<Card>(121);
					__builder.AddComponentParameter(122, "Art", RuntimeHelpers.TypeCheck(defenderOptionDto.ImageUrl));
					__builder.AddComponentParameter(123, "Name", RuntimeHelpers.TypeCheck(defenderOptionDto.Name));
					__builder.AddComponentParameter(124, "Size", "mini");
					__builder.AddComponentParameter(125, "ShowName", RuntimeHelpers.TypeCheck(value: true));
					__builder.AddComponentParameter(126, "AriaLabel", RuntimeHelpers.TypeCheck(defenderOptionDto.Name));
					__builder.CloseComponent();
					__builder.CloseElement();
				}
			}
			else if (Decision.DecisionType == "DefendRequest")
			{
				__builder.OpenComponent<CaptionBox>(127);
				__builder.AddComponentParameter(128, "Source", "Defend");
				__builder.AddComponentParameter(129, "Text", RuntimeHelpers.TypeCheck(Decision.Prompt));
				__builder.AddComponentParameter(130, "Hint", RuntimeHelpers.TypeCheck($"Accepting makes you the target of this attack ({Decision.IncomingDamage} damage{((Decision.PendingBoostCount > 0) ? $" + {Decision.PendingBoostCount} boost card(s)" : "")})."));
				__builder.AddAttribute(131, "Actions", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.OpenComponent<Button>(132);
					renderTreeBuilder.AddComponentParameter(133, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => OnDefender.InvokeAsync("request:decline"))));
					renderTreeBuilder.AddAttribute(134, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
					{
						renderTreeBuilder2.AddContent(135, "Decline");
					}));
					renderTreeBuilder.CloseComponent();
					renderTreeBuilder.AddMarkupContent(136, "\n            ");
					renderTreeBuilder.OpenComponent<Button>(137);
					renderTreeBuilder.AddComponentParameter(138, "Weight", "primary");
					renderTreeBuilder.AddComponentParameter(139, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => OnDefender.InvokeAsync("request:accept"))));
					renderTreeBuilder.AddAttribute(140, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
					{
						renderTreeBuilder2.AddContent(141, "Defend");
					}));
					renderTreeBuilder.CloseComponent();
				}));
				__builder.CloseComponent();
				DefenderOptionDto defenderOptionDto2 = Decision.Options.FirstOrDefault();
				if (defenderOptionDto2 != null && defenderOptionDto2.ImageUrl != null)
				{
					__builder.OpenElement(142, "div");
					__builder.AddAttribute(143, "class", "prompt__cards");
					__builder.OpenComponent<Card>(144);
					__builder.AddComponentParameter(145, "Art", RuntimeHelpers.TypeCheck(defenderOptionDto2.ImageUrl));
					__builder.AddComponentParameter(146, "Name", RuntimeHelpers.TypeCheck(defenderOptionDto2.Name));
					__builder.AddComponentParameter(147, "Size", "mini");
					__builder.AddComponentParameter(148, "ShowName", RuntimeHelpers.TypeCheck(value: true));
					__builder.AddComponentParameter(149, "AriaLabel", RuntimeHelpers.TypeCheck(defenderOptionDto2.Name));
					__builder.CloseComponent();
					__builder.CloseElement();
				}
			}
			else if (Decision.DecisionType == "DefendDecision")
			{
				if (Decision.DefenderSelected)
				{
					__builder.OpenComponent<CaptionBox>(150);
					__builder.AddComponentParameter(151, "Source", RuntimeHelpers.TypeCheck(DefendSource));
					__builder.AddComponentParameter(152, "Text", RuntimeHelpers.TypeCheck(DefendConfirmText));
					__builder.AddComponentParameter(153, "Hint", RuntimeHelpers.TypeCheck(DefendHint));
					__builder.AddAttribute(154, "Actions", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.OpenComponent<Button>(155);
						renderTreeBuilder.AddComponentParameter(156, "Weight", "primary");
						renderTreeBuilder.AddComponentParameter(157, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => OnDefender.InvokeAsync("confirm"))));
						renderTreeBuilder.AddComponentParameter(158, "data-spot-key", NumberKeys ? "Enter" : null);
						renderTreeBuilder.AddAttribute(159, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
						{
							renderTreeBuilder2.AddContent(160, "Resolve the attack");
						}));
						renderTreeBuilder.CloseComponent();
					}));
					__builder.CloseComponent();
					List<BoostCardDto> villainPhaseBoostCards = Decision.VillainPhaseBoostCards;
					if (villainPhaseBoostCards != null && villainPhaseBoostCards.Count > 0)
					{
						__builder.OpenElement(161, "div");
						__builder.AddAttribute(162, "class", "prompt__cards");
						foreach (BoostCardDto villainPhaseBoostCard in Decision.VillainPhaseBoostCards)
						{
							__builder.OpenComponent<Card>(163);
							__builder.AddComponentParameter(164, "Art", RuntimeHelpers.TypeCheck(villainPhaseBoostCard.ImageUrl));
							__builder.AddComponentParameter(165, "Name", RuntimeHelpers.TypeCheck(villainPhaseBoostCard.Name));
							__builder.AddComponentParameter(166, "Size", "mini");
							__builder.AddComponentParameter(167, "ShowName", RuntimeHelpers.TypeCheck(value: true));
							__builder.AddComponentParameter(168, "Wide", RuntimeHelpers.TypeCheck(CardShape.IsWide(villainPhaseBoostCard.Type)));
							__builder.AddComponentParameter(169, "AriaLabel", RuntimeHelpers.TypeCheck(BoostLabel(villainPhaseBoostCard)));
							__builder.AddComponentParameter(170, "TapToZoom", RuntimeHelpers.TypeCheck(value: true));
							__builder.CloseComponent();
						}
						__builder.CloseElement();
					}
				}
				else
				{
					__builder.OpenComponent<CaptionBox>(171);
					__builder.AddComponentParameter(172, "Source", RuntimeHelpers.TypeCheck(DefendSource));
					__builder.AddComponentParameter(173, "Text", RuntimeHelpers.TypeCheck(DefendPrompt));
					__builder.AddComponentParameter(174, "Hint", RuntimeHelpers.TypeCheck(DefendHint));
					__builder.CloseComponent();
					__builder.AddMarkupContent(175, "\n        ");
					__builder.OpenElement(176, "div");
					__builder.AddAttribute(177, "class", "prompt__options");
					int num = 0;
					foreach (var item3 in DefendOrder.Select((DefenderOptionDto item3, int i) => (o: item3, i: i)))
					{
						DefenderOptionDto o = item3.o;
						int item = item3.i;
						int num2 = ((NumberKeys && o.CanDefend && num < 9) ? (++num) : 0);
						if (o.IsOtherPlayer && (item == 0 || !DefendOrder[item - 1].IsOtherPlayer))
						{
							__builder.AddMarkupContent(178, "<div class=\"t-label\">Or a team-mate steps in - they become the target</div>");
						}
						__builder.OpenElement(179, "button");
						__builder.AddAttribute(180, "type", "button");
						__builder.AddAttribute(181, "class", "prompt__option " + ((o.ImageUrl == null) ? "" : "prompt__option--art"));
						__builder.AddAttribute(182, "disabled", !o.CanDefend);
						__builder.AddAttribute(183, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => PickDefender(o)));
						__builder.AddAttribute(184, "data-spot-key", (num2 > 0) ? num2.ToString() : null);
						__builder.AddAttribute(185, "data-peek");
						__builder.AddAttribute(186, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => DefenderEnter(e, o)));
						__builder.AddAttribute(187, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () => DefenderLeave()));
						__builder.AddAttribute(188, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => Peek?.BeginPress(o.ImageUrl, DefenderName(o), wide: false, e.PointerType)));
						__builder.AddAttribute(189, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
						{
							Peek?.EndPress();
						}));
						__builder.AddAttribute(190, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
						{
							Peek?.EndPress();
						}));
						if (num2 > 0)
						{
							__builder.OpenElement(191, "kbd");
							__builder.AddAttribute(192, "class", "spot-key");
							__builder.AddContent(193, num2);
							__builder.CloseElement();
						}
						if (o.ImageUrl != null)
						{
							__builder.OpenElement(194, "img");
							__builder.AddAttribute(195, "class", "prompt__option-art");
							__builder.AddAttribute(196, "src", o.ImageUrl);
							__builder.AddAttribute(197, "alt");
							__builder.AddAttribute(198, "loading", "lazy");
							__builder.CloseElement();
						}
						__builder.OpenElement(199, "span");
						__builder.AddAttribute(200, "class", "prompt__option-body");
						__builder.OpenElement(201, "span");
						__builder.AddContent(202, DefenderName(o));
						if (o.HasTough)
						{
							__builder.OpenComponent<StatusMarker>(203);
							__builder.AddComponentParameter(204, "Type", "tough");
							__builder.CloseComponent();
						}
						__builder.CloseElement();
						__builder.AddMarkupContent(205, "\n                        ");
						__builder.OpenElement(206, "small");
						__builder.AddContent(207, o.CanDefend ? Consequence(o) : (o.CannotDefendReason ?? "exhausted"));
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
			}
			else if (Decision.DecisionType == "InterruptSelection")
			{
				if (_interrupt == null)
				{
					List<InterruptOptionDto> list = Decision.InterruptOptions.Where((InterruptOptionDto interruptOptionDto3) => !interruptOptionDto3.IsForced).ToList();
					InterruptOptionDto interruptOptionDto = list.FirstOrDefault((InterruptOptionDto o5) => ResponsePrefs.Rememberable(o5) && Prefs.Get(o5) == "always");
					bool flag3 = list.Count > 0 && Decision.InterruptOptions.All((InterruptOptionDto interruptOptionDto3) => !interruptOptionDto3.IsForced && Prefs.Get(interruptOptionDto3) == "never");
					List<InterruptOptionDto> list2 = Decision.InterruptOptions.Where((InterruptOptionDto interruptOptionDto3) => interruptOptionDto3.IsForced || Prefs.Get(interruptOptionDto3) != "never").ToList();
					List<ResponseText> list3 = list2.Select(ResponseText.Of).ToList();
					ResponseText lead = list3.FirstOrDefault((ResponseText responseText) => responseText.Moment != null);
					InterruptOptionDto interruptOptionDto2 = ((list2.Count == 1 && ResponsePrefs.Rememberable(list2[0])) ? list2[0] : null);
					if ((interruptOptionDto != null) | flag3)
					{
						__builder.OpenElement(208, "div");
						__builder.AddAttribute(209, "class", "resp");
						__builder.OpenElement(210, "span");
						__builder.AddAttribute(211, "class", "resp__when");
						__builder.AddContent(212, (interruptOptionDto != null) ? ("Using " + interruptOptionDto.SourceCardName + ", set to Always. Change it in Settings.") : "Skipping, set to Never. Change it in Settings.");
						__builder.CloseElement();
						__builder.CloseElement();
					}
					else
					{
						__builder.OpenElement(213, "div");
						__builder.AddAttribute(214, "class", "resp");
						__builder.OpenElement(215, "span");
						__builder.AddAttribute(216, "class", "resp__when");
						__builder.AddContent(217, ((object)lead == null) ? (Decision.AttackLine ?? Decision.TriggerDescription ?? "Your cards can respond") : (lead.Moment + " · " + (lead.IsInterrupt ? "interrupt" : "response")));
						__builder.CloseElement();
						if ((object)lead != null && !string.IsNullOrEmpty(Decision.AttackLine))
						{
							__builder.OpenElement(218, "span");
							__builder.AddAttribute(219, "class", "resp__attack");
							__builder.AddContent(220, Decision.AttackLine);
							__builder.CloseElement();
						}
						if (!string.IsNullOrEmpty(Decision.DefenseNote))
						{
							__builder.OpenElement(221, "span");
							__builder.AddAttribute(222, "class", "resp__attack");
							__builder.AddContent(223, Decision.DefenseNote);
							__builder.CloseElement();
						}
						int? incomingDamage = Decision.IncomingDamage;
						if (incomingDamage.HasValue)
						{
							int valueOrDefault = incomingDamage.GetValueOrDefault();
							__builder.OpenElement(224, "span");
							__builder.AddAttribute(225, "class", "resp__damage");
							__builder.AddContent(226, "You are about to take ");
							__builder.OpenElement(227, "b");
							__builder.AddContent(228, valueOrDefault);
							__builder.AddContent(229, " damage");
							__builder.CloseElement();
							__builder.AddContent(230, ".");
							__builder.CloseElement();
						}
						string incomingThreat = Decision.IncomingThreat;
						if (incomingThreat != null && incomingThreat.Length > 0)
						{
							__builder.OpenElement(231, "span");
							__builder.AddAttribute(232, "class", "resp__threat");
							__builder.AddContent(233, "About to place ");
							__builder.OpenElement(234, "b");
							__builder.AddContent(235, incomingThreat);
							__builder.CloseElement();
							__builder.AddContent(236, ".");
							__builder.CloseElement();
						}
						for (int num3 = 0; num3 < list2.Count; num3++)
						{
							InterruptOptionDto o2 = list2[num3];
							ResponseText t = list3[num3];
							int useKey = ((NumberKeys && num3 < 9) ? (num3 + 1) : 0);
							__builder.OpenElement(237, "div");
							__builder.AddAttribute(238, "class", "resp__opt");
							__builder.AddAttribute(239, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>(this, () => Light(o2.SourceCardUniqueId)));
							__builder.AddAttribute(240, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () => Light(Guid.Empty)));
							if (o2.ImageUrl != null)
							{
								__builder.OpenElement(241, "img");
								__builder.AddAttribute(242, "class", "resp__art");
								__builder.AddAttribute(243, "src", o2.ImageUrl);
								__builder.AddAttribute(244, "alt", "");
								__builder.AddAttribute(245, "loading", "lazy");
								__builder.AddAttribute(246, "data-peek");
								__builder.AddAttribute(247, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => Peek?.HoverAt(JS, e.ClientX, e.ClientY, o2.ImageUrl, o2.SourceCardName, wide: false)));
								__builder.AddAttribute(248, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
								{
									Peek?.Clear();
								}));
								__builder.AddAttribute(249, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => Peek?.BeginPress(o2.ImageUrl, o2.SourceCardName, wide: false, e.PointerType)));
								__builder.AddAttribute(250, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
								{
									Peek?.EndPress();
								}));
								__builder.AddAttribute(251, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
								{
									Peek?.EndPress();
								}));
								__builder.CloseElement();
							}
							__builder.OpenElement(252, "div");
							__builder.AddAttribute(253, "class", "resp__what");
							__builder.OpenElement(254, "b");
							__builder.OpenComponent<RulesText>(255);
							__builder.AddComponentParameter(256, "Text", RuntimeHelpers.TypeCheck(t.Effect));
							__builder.CloseComponent();
							__builder.CloseElement();
							__builder.AddMarkupContent(257, "\n                        ");
							__builder.OpenElement(258, "span");
							__builder.AddContent(259, ResponseMeta(o2));
							__builder.CloseElement();
							__builder.CloseElement();
							__builder.AddMarkupContent(260, "\n                    ");
							__builder.OpenComponent<Button>(261);
							__builder.AddComponentParameter(262, "Weight", "primary");
							__builder.AddComponentParameter(263, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => ChooseInterrupt(o2))));
							__builder.AddComponentParameter(264, "data-spot-key", (useKey > 0) ? useKey.ToString() : null);
							__builder.AddAttribute(265, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
							{
								if (useKey > 0)
								{
									renderTreeBuilder.OpenElement(266, "kbd");
									renderTreeBuilder.AddAttribute(267, "class", "spot-key");
									renderTreeBuilder.AddContent(268, useKey);
									renderTreeBuilder.CloseElement();
								}
								renderTreeBuilder.AddContent(269, t.Button);
							}));
							__builder.CloseComponent();
							if (interruptOptionDto2 == null && ResponsePrefs.Rememberable(o2))
							{
								__builder.OpenElement(270, "div");
								__builder.AddAttribute(271, "class", "resp__optremember");
								__builder.AddContent(272, Remember(o2));
								__builder.CloseElement();
							}
							__builder.CloseElement();
						}
						__builder.OpenElement(273, "div");
						__builder.AddAttribute(274, "class", "resp__foot");
						if (interruptOptionDto2 != null)
						{
							__builder.AddContent(275, Remember(interruptOptionDto2));
						}
						if (!AllForced)
						{
							__builder.OpenComponent<Button>(276);
							__builder.AddComponentParameter(277, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)PassInterrupt)));
							__builder.AddComponentParameter(278, "data-spot-key", NumberKeys ? "Esc" : null);
							__builder.AddAttribute(279, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
							{
								ResponseText responseText = lead;
								renderTreeBuilder.AddContent(280, ((object)responseText != null && responseText.IsInterrupt) ? "Let it happen" : "Pass");
								if (NumberKeys)
								{
									renderTreeBuilder.AddMarkupContent(281, "<kbd class=\"spot-key spot-key--word\">Esc</kbd>");
								}
							}));
							__builder.CloseComponent();
						}
						__builder.CloseElement();
						__builder.CloseElement();
					}
				}
				else
				{
					__builder.OpenComponent<CaptionBox>(282);
					__builder.AddComponentParameter(283, "Source", RuntimeHelpers.TypeCheck(_interrupt.SourceCardName));
					__builder.AddComponentParameter(284, "Text", RuntimeHelpers.TypeCheck(InterruptPayLabel));
					__builder.AddComponentParameter(285, "Hint", RuntimeHelpers.TypeCheck(PaymentHint));
					__builder.CloseComponent();
					__builder.AddContent(286, RenderPayment(_interrupt.SourceCardUniqueId));
					__builder.AddContent(287, PayFoot("Use " + _interrupt.SourceCardName, _pp.Ready, ConfirmInterrupt, "Back", BackFromInterrupt));
				}
			}
			else if (Decision.DecisionType == "IndirectDamage")
			{
				__builder.OpenComponent<CaptionBox>(288);
				__builder.AddComponentParameter(289, "Source", RuntimeHelpers.TypeCheck(WithChooser(Decision.SourceCardShortName ?? (IsThreatSplit ? "Threat" : "Damage"))));
				__builder.AddComponentParameter(290, "Text", RuntimeHelpers.TypeCheck(string.IsNullOrWhiteSpace(Decision.Prompt) ? $"{(IsThreatSplit ? "Remove" : (IsCounterSplit ? "Place" : (IsHealSplit ? "Heal" : "Assign")))} {IndirectCap} {(IsHealSplit ? "damage" : SplitUnit)}" : Decision.Prompt));
				__builder.AddComponentParameter(291, "Hint", RuntimeHelpers.TypeCheck(IsAmongSplit ? AmongHint : IndirectHint));
				__builder.AddAttribute(292, "Actions", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.OpenComponent<Button>(293);
					renderTreeBuilder.AddComponentParameter(294, "Weight", "primary");
					renderTreeBuilder.AddComponentParameter(295, "Disabled", RuntimeHelpers.TypeCheck(IndirectLeft != 0));
					renderTreeBuilder.AddComponentParameter(296, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)ConfirmIndirect)));
					renderTreeBuilder.AddAttribute(297, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
					{
						renderTreeBuilder2.AddContent(298, SplitConfirmLabel);
					}));
					renderTreeBuilder.CloseComponent();
					renderTreeBuilder.AddMarkupContent(299, "\n            ");
					renderTreeBuilder.OpenComponent<Button>(300);
					renderTreeBuilder.AddComponentParameter(301, "Weight", "quiet");
					renderTreeBuilder.AddComponentParameter(302, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
					{
						_damage.Clear();
					})));
					renderTreeBuilder.AddAttribute(303, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
					{
						renderTreeBuilder2.AddContent(304, "Start over");
					}));
					renderTreeBuilder.CloseComponent();
				}));
				__builder.CloseComponent();
				__builder.AddMarkupContent(305, "\n    ");
				__builder.OpenElement(306, "div");
				__builder.AddAttribute(307, "class", "split");
				foreach (IndirectDamageTargetDto tgt in Decision.IndirectDamageTargets ?? new List<IndirectDamageTargetDto>())
				{
					int valueOrDefault2 = _damage.GetValueOrDefault(tgt.TargetId);
					int num4 = Math.Max(0, tgt.CurrentHealth - valueOrDefault2);
					__builder.OpenElement(308, "div");
					__builder.AddAttribute(309, "class", "split__row");
					__builder.OpenComponent<Card>(310);
					__builder.AddComponentParameter(311, "Art", RuntimeHelpers.TypeCheck(tgt.ImageUrl));
					__builder.AddComponentParameter(312, "Name", RuntimeHelpers.TypeCheck(tgt.TargetName));
					__builder.AddComponentParameter(313, "Size", "mini");
					__builder.AddComponentParameter(314, "AriaLabel", RuntimeHelpers.TypeCheck(SplitLabel(tgt, valueOrDefault2, num4)));
					__builder.CloseComponent();
					__builder.AddMarkupContent(315, "\n                ");
					__builder.OpenElement(316, "div");
					__builder.AddAttribute(317, "class", "split__body");
					__builder.OpenElement(318, "div");
					__builder.AddAttribute(319, "class", "split__name");
					__builder.AddContent(320, tgt.TargetName);
					__builder.CloseElement();
					__builder.AddMarkupContent(321, "\n                    ");
					__builder.OpenElement(322, "div");
					__builder.AddAttribute(323, "class", "split__hp");
					if (IsThreatSplit)
					{
						__builder.OpenElement(324, "span");
						__builder.AddAttribute(325, "class", "t-num t-num--md");
						__builder.AddContent(326, num4);
						__builder.CloseElement();
						__builder.AddMarkupContent(327, "\n                            ");
						__builder.AddMarkupContent(328, "<span class=\"t-small t-ink-3\">threat left</span>");
					}
					else if (IsHealSplit)
					{
						__builder.OpenElement(329, "span");
						__builder.AddAttribute(330, "class", "t-num t-num--md");
						__builder.AddContent(331, Math.Min(tgt.MaxHealth, tgt.CurrentHealth + valueOrDefault2));
						__builder.OpenElement(332, "span");
						__builder.AddAttribute(333, "class", "t-num__of");
						__builder.AddContent(334, "/");
						__builder.AddContent(335, tgt.MaxHealth);
						__builder.CloseElement();
						__builder.CloseElement();
					}
					else if (IsCounterSplit)
					{
						__builder.OpenElement(336, "span");
						__builder.AddAttribute(337, "class", "t-num t-num--md");
						__builder.AddContent(338, tgt.CurrentHealth + valueOrDefault2);
						__builder.CloseElement();
						__builder.AddMarkupContent(339, "\n                            ");
						__builder.OpenElement(340, "span");
						__builder.AddAttribute(341, "class", "t-small t-ink-3");
						__builder.AddContent(342, (tgt.CurrentHealth + valueOrDefault2 == 1) ? "counter" : "counters");
						__builder.AddContent(343, " after");
						__builder.CloseElement();
					}
					else
					{
						__builder.OpenElement(344, "span");
						__builder.AddAttribute(345, "class", "t-num t-num--md " + ((num4 == 0) ? "t-danger" : ""));
						__builder.AddContent(346, num4);
						__builder.OpenElement(347, "span");
						__builder.AddAttribute(348, "class", "t-num__of");
						__builder.AddContent(349, "/");
						__builder.AddContent(350, tgt.MaxHealth);
						__builder.CloseElement();
						__builder.CloseElement();
						if (tgt.HasTough)
						{
							__builder.OpenComponent<StatusMarker>(351);
							__builder.AddComponentParameter(352, "Type", "tough");
							__builder.CloseComponent();
						}
					}
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(353, "\n                ");
					__builder.OpenElement(354, "div");
					__builder.AddAttribute(355, "class", "split__count t-num t-num--lg");
					__builder.AddContent(356, valueOrDefault2);
					__builder.CloseElement();
					__builder.AddMarkupContent(357, "\n                ");
					__builder.OpenElement(358, "div");
					__builder.AddAttribute(359, "class", "split__acts");
					__builder.OpenComponent<Button>(360);
					__builder.AddComponentParameter(361, "Size", "sm");
					__builder.AddComponentParameter(362, "Icon", "minus");
					__builder.AddComponentParameter(363, "Title", RuntimeHelpers.TypeCheck("One less on " + tgt.TargetName));
					__builder.AddComponentParameter(364, "Disabled", RuntimeHelpers.TypeCheck(valueOrDefault2 == 0));
					__builder.AddComponentParameter(365, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
					{
						Assign(tgt, -1);
					})));
					__builder.CloseComponent();
					__builder.AddMarkupContent(366, "\n                    ");
					__builder.OpenComponent<Button>(367);
					__builder.AddComponentParameter(368, "Size", "sm");
					__builder.AddComponentParameter(369, "Icon", "plus");
					__builder.AddComponentParameter(370, "Title", RuntimeHelpers.TypeCheck("One more on " + tgt.TargetName));
					__builder.AddComponentParameter(371, "Disabled", RuntimeHelpers.TypeCheck(IndirectLeft == 0 || valueOrDefault2 >= tgt.MaxAssignable));
					__builder.AddComponentParameter(372, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
					{
						Assign(tgt, 1);
					})));
					__builder.CloseComponent();
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			else if (Decision.DecisionType == "PlaceCardsIntoBins")
			{
				__builder.OpenComponent<CaptionBox>(373);
				__builder.AddComponentParameter(374, "Source", RuntimeHelpers.TypeCheck(WithChooser(Decision.SourceCardShortName ?? "Place cards")));
				__builder.AddComponentParameter(375, "Text", RuntimeHelpers.TypeCheck(Decision.Prompt));
				__builder.AddComponentParameter(376, "Hint", RuntimeHelpers.TypeCheck(BinHint));
				__builder.AddAttribute(377, "Actions", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.OpenComponent<Button>(378);
					renderTreeBuilder.AddComponentParameter(379, "Weight", "primary");
					renderTreeBuilder.AddComponentParameter(380, "Disabled", RuntimeHelpers.TypeCheck(!AllPlaced));
					renderTreeBuilder.AddComponentParameter(381, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)ConfirmBins)));
					renderTreeBuilder.AddAttribute(382, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
					{
						renderTreeBuilder2.AddContent(383, "Place them");
					}));
					renderTreeBuilder.CloseComponent();
				}));
				__builder.CloseComponent();
				__builder.AddMarkupContent(384, "\n    ");
				__builder.OpenElement(385, "div");
				__builder.AddAttribute(386, "class", "bins");
				__builder.OpenElement(387, "div");
				__builder.AddAttribute(388, "class", "bins__pool");
				__builder.AddMarkupContent(389, "<div class=\"t-label\">To place</div>\n            ");
				__builder.OpenElement(390, "div");
				__builder.AddAttribute(391, "class", "bins__cards");
				foreach (CardDto c4 in Unplaced)
				{
					__builder.OpenComponent<Card>(392);
					__builder.AddComponentParameter(393, "Art", RuntimeHelpers.TypeCheck(c4.ImageUrl));
					__builder.AddComponentParameter(394, "Name", RuntimeHelpers.TypeCheck(c4.Name));
					__builder.AddComponentParameter(395, "Size", "mini");
					__builder.AddComponentParameter(396, "ShowName", RuntimeHelpers.TypeCheck(value: true));
					__builder.AddComponentParameter(397, "Wide", RuntimeHelpers.TypeCheck(CardShape.IsWide(c4.Type)));
					__builder.AddComponentParameter(398, "AriaLabel", RuntimeHelpers.TypeCheck(c4.Name));
					__builder.AddComponentParameter(399, "Targetable", RuntimeHelpers.TypeCheck(value: true));
					__builder.AddComponentParameter(400, "Targeted", RuntimeHelpers.TypeCheck(_heldCard == c4.UniqueId.ToString()));
					__builder.AddComponentParameter(401, "Grabbable", RuntimeHelpers.TypeCheck(value: true));
					__builder.AddComponentParameter(402, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
					{
						_heldCard = c4.UniqueId.ToString();
					})));
					__builder.CloseComponent();
				}
				if (!Unplaced.Any())
				{
					__builder.AddMarkupContent(403, "<span class=\"t-small t-ink-3\">All placed.</span>");
				}
				__builder.CloseElement();
				__builder.CloseElement();
				foreach (BinOptionDto item4 in Decision.Bins ?? new List<BinOptionDto>())
				{
					string id = item4.Id;
					bool ordered = IsDeckBin(id);
					List<CardDto> list4 = InBin(id).ToList();
					__builder.OpenElement(404, "button");
					__builder.AddAttribute(405, "type", "button");
					__builder.AddAttribute(406, "class", "bins__bin " + ((_heldCard != null) ? "is-open" : ""));
					__builder.AddAttribute(407, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						DropInBin(id);
					}));
					__builder.OpenElement(408, "span");
					__builder.AddAttribute(409, "class", "t-label");
					__builder.AddContent(410, item4.Label);
					__builder.CloseElement();
					if (id == "bottom" && list4.Count > 0)
					{
						__builder.AddMarkupContent(411, "<span class=\"bins__edge t-small t-ink-3\">after the rest of the deck</span>");
					}
					__builder.OpenElement(412, "span");
					__builder.AddAttribute(413, "class", "bins__cards");
					for (int num5 = 0; num5 < list4.Count; num5++)
					{
						CardDto c5 = list4[num5];
						int n = num5 + 1;
						__builder.OpenComponent<Card>(414);
						__builder.AddComponentParameter(415, "Art", RuntimeHelpers.TypeCheck(c5.ImageUrl));
						__builder.AddComponentParameter(416, "Name", RuntimeHelpers.TypeCheck(c5.Name));
						__builder.AddComponentParameter(417, "Size", "mini");
						__builder.AddComponentParameter(418, "ShowName", RuntimeHelpers.TypeCheck(value: true));
						__builder.AddComponentParameter(419, "Wide", RuntimeHelpers.TypeCheck(CardShape.IsWide(c5.Type)));
						__builder.AddComponentParameter(420, "AriaLabel", RuntimeHelpers.TypeCheck(ordered ? $"{n}. {c5.Name}" : c5.Name));
						__builder.AddComponentParameter(421, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
						{
							Unplace(c5.UniqueId.ToString());
						})));
						__builder.AddAttribute(422, "Badge", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							if (ordered)
							{
								renderTreeBuilder.OpenElement(423, "span");
								renderTreeBuilder.AddAttribute(424, "class", "bins__order");
								renderTreeBuilder.AddAttribute(425, "title", "Drawn " + Ordinal(n));
								renderTreeBuilder.AddContent(426, n);
								renderTreeBuilder.CloseElement();
							}
						}));
						__builder.CloseComponent();
					}
					__builder.CloseElement();
					if (id == "top" && list4.Count > 0)
					{
						__builder.AddMarkupContent(427, "<span class=\"bins__edge t-small t-ink-3\">then the rest of the deck</span>");
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			else if (Decision.DecisionType == "VillainPhaseStep")
			{
				VillainLedgerDto ledger = Ledger;
				if (ledger != null)
				{
					List<VillainLedgerEntryDto> entries = ledger.Entries;
					if (entries != null && entries.Count > 0)
					{
						__builder.OpenElement(428, "div");
						__builder.AddAttribute(429, "class", "prompt__ledger");
						__builder.OpenComponent<VillainLedger>(430);
						__builder.AddComponentParameter(431, "Ledger", RuntimeHelpers.TypeCheck(Ledger));
						__builder.CloseComponent();
						__builder.AddMarkupContent(432, "\n            ");
						__builder.OpenElement(433, "div");
						__builder.AddAttribute(434, "class", "prompt__ledgeractions");
						__builder.OpenComponent<Button>(435);
						__builder.AddComponentParameter(436, "Weight", "primary");
						__builder.AddComponentParameter(437, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnContinue)));
						__builder.AddAttribute(438, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(439, "Continue");
						}));
						__builder.CloseComponent();
						__builder.CloseElement();
						__builder.CloseElement();
						goto IL_3a23;
					}
				}
				__builder.OpenComponent<CaptionBox>(440);
				__builder.AddComponentParameter(441, "Source", RuntimeHelpers.TypeCheck(StepSource));
				__builder.AddComponentParameter(442, "Text", RuntimeHelpers.TypeCheck(StepText));
				__builder.AddComponentParameter(443, "Hint", RuntimeHelpers.TypeCheck(Decision.VillainPhaseStepDetails));
				__builder.AddAttribute(444, "Actions", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.OpenComponent<Button>(445);
					renderTreeBuilder.AddComponentParameter(446, "Weight", "primary");
					renderTreeBuilder.AddComponentParameter(447, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnContinue)));
					renderTreeBuilder.AddAttribute(448, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
					{
						renderTreeBuilder2.AddContent(449, "Continue");
					}));
					renderTreeBuilder.CloseComponent();
				}));
				__builder.CloseComponent();
				List<EncounterCardDto> revealedEncounterCards = Decision.RevealedEncounterCards;
				if (revealedEncounterCards != null && revealedEncounterCards.Count > 0)
				{
					__builder.OpenElement(450, "div");
					__builder.AddAttribute(451, "class", "prompt__cards");
					foreach (EncounterCardDto revealedEncounterCard in Decision.RevealedEncounterCards)
					{
						__builder.OpenComponent<Card>(452);
						__builder.AddComponentParameter(453, "Art", RuntimeHelpers.TypeCheck(revealedEncounterCard.ImageUrl));
						__builder.AddComponentParameter(454, "Name", RuntimeHelpers.TypeCheck(revealedEncounterCard.Name));
						__builder.AddComponentParameter(455, "Size", "mini");
						__builder.AddComponentParameter(456, "ShowName", RuntimeHelpers.TypeCheck(value: true));
						__builder.AddComponentParameter(457, "Wide", RuntimeHelpers.TypeCheck(CardShape.IsWide(revealedEncounterCard.CardType)));
						__builder.AddComponentParameter(458, "AriaLabel", RuntimeHelpers.TypeCheck(revealedEncounterCard.Name));
						__builder.AddComponentParameter(459, "TapToZoom", RuntimeHelpers.TypeCheck(value: true));
						__builder.CloseComponent();
					}
					__builder.CloseElement();
				}
			}
			else
			{
				__builder.OpenComponent<CaptionBox>(460);
				__builder.AddComponentParameter(461, "Source", RuntimeHelpers.TypeCheck(WithChooser(Decision.SourceCardShortName ?? Decision.SourceCard?.Name)));
				__builder.AddComponentParameter(462, "Text", RuntimeHelpers.TypeCheck(Decision.Prompt));
				__builder.AddComponentParameter(463, "Hint", RuntimeHelpers.TypeCheck(MultiHint));
				__builder.AddAttribute(464, "Actions", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					if (Multi)
					{
						renderTreeBuilder.OpenComponent<Button>(465);
						renderTreeBuilder.AddComponentParameter(466, "Weight", "primary");
						renderTreeBuilder.AddComponentParameter(467, "Disabled", RuntimeHelpers.TypeCheck(PayingResources ? (!CostCovered) : (_pickedIds.Count < Decision.MinSelections)));
						renderTreeBuilder.AddComponentParameter(468, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)ConfirmMulti)));
						renderTreeBuilder.AddAttribute(469, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
						{
							renderTreeBuilder2.AddContent(470, ConfirmLabel);
						}));
						renderTreeBuilder.CloseComponent();
					}
					if (Decision.AllowPass)
					{
						renderTreeBuilder.OpenComponent<Button>(471);
						renderTreeBuilder.AddComponentParameter(472, "Weight", "quiet");
						renderTreeBuilder.AddComponentParameter(473, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => OnChoice.InvokeAsync("pass"))));
						renderTreeBuilder.AddAttribute(474, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
						{
							renderTreeBuilder2.AddContent(475, "Pass");
						}));
						renderTreeBuilder.CloseComponent();
					}
					if (Decision.AllowCancel)
					{
						renderTreeBuilder.OpenComponent<Button>(476);
						renderTreeBuilder.AddComponentParameter(477, "Weight", "quiet");
						renderTreeBuilder.AddComponentParameter(478, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => OnChoice.InvokeAsync("cancel"))));
						renderTreeBuilder.AddAttribute(479, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
						{
							renderTreeBuilder2.AddContent(480, PricedPicks ? "Spend none" : "Cancel");
						}));
						renderTreeBuilder.CloseComponent();
					}
					if (CanGoBack)
					{
						renderTreeBuilder.OpenComponent<Button>(481);
						renderTreeBuilder.AddComponentParameter(482, "Weight", "quiet");
						renderTreeBuilder.AddComponentParameter(483, "Icon", "undo");
						renderTreeBuilder.AddComponentParameter(484, "Title", RuntimeHelpers.TypeCheck(BackTitle));
						renderTreeBuilder.AddComponentParameter(485, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnBack)));
						renderTreeBuilder.AddAttribute(486, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
						{
							renderTreeBuilder2.AddContent(487, "Undo");
						}));
						renderTreeBuilder.CloseComponent();
					}
				}));
				__builder.CloseComponent();
				CardDto sourceCard = Decision.SourceCard;
				if (sourceCard != null && sourceCard.ImageUrl != null && !Decision.CardChoiceOptions.Any((CardChoiceOptionDto x) => x.Card != null))
				{
					__builder.OpenElement(488, "div");
					__builder.AddAttribute(489, "class", "prompt__cards prompt__cards--source");
					__builder.OpenComponent<Card>(490);
					__builder.AddComponentParameter(491, "Art", RuntimeHelpers.TypeCheck(sourceCard.ImageUrl));
					__builder.AddComponentParameter(492, "Name", RuntimeHelpers.TypeCheck(Decision.SourceCardShortName ?? sourceCard.Name));
					__builder.AddComponentParameter(493, "Size", "mini");
					__builder.AddComponentParameter(494, "ShowName", RuntimeHelpers.TypeCheck(value: true));
					__builder.AddComponentParameter(495, "Wide", RuntimeHelpers.TypeCheck(CardShape.IsWide(sourceCard.Type)));
					__builder.AddComponentParameter(496, "AriaLabel", RuntimeHelpers.TypeCheck(sourceCard.Name));
					__builder.CloseComponent();
					__builder.CloseElement();
				}
				List<CardChoiceOptionDto> cardChoiceOptions = Decision.CardChoiceOptions;
				if (cardChoiceOptions != null && cardChoiceOptions.Count > 0)
				{
					__builder.OpenElement(497, "div");
					__builder.AddAttribute(498, "class", "prompt__cards");
					foreach (var (o3, _) in Decision.CardChoiceOptions.Select((CardChoiceOptionDto item3, int i) => (o: item3, i: i)))
					{
						if (o3.Card == null)
						{
							continue;
						}
						bool value = _pickedIds.Contains(o3.ChoiceId);
						List<TokenDto> counters = (o3.Card.Tokens ?? new List<TokenDto>()).Where((TokenDto tokenDto) => tokenDto.Count > 0).ToList();
						Guid uid = o3.Card.UniqueId;
						string text = EngagedWith?.Invoke(uid.ToString());
						__builder.OpenComponent<Card>(499);
						__builder.AddComponentParameter(500, "Art", RuntimeHelpers.TypeCheck(o3.Card.ImageUrl));
						__builder.AddComponentParameter(501, "Name", RuntimeHelpers.TypeCheck(o3.Card.Name));
						__builder.AddComponentParameter(502, "Size", "mini");
						__builder.AddComponentParameter(503, "ShowName", RuntimeHelpers.TypeCheck(value: true));
						__builder.AddComponentParameter(504, "Wide", RuntimeHelpers.TypeCheck(CardShape.IsWide(o3.Card.Type)));
						object value2;
						if (o3.SourcePile == null)
						{
							string ownerName = o3.Card.OwnerName;
							if (ownerName != null && ownerName.Length > 0)
							{
								value2 = ownerName + "'s card";
							}
							else
							{
								value2 = ((text != null) ? ("Engaged with " + text) : null);
							}
						}
						else
						{
							value2 = "From " + o3.SourcePile.ToLowerInvariant();
						}
						__builder.AddComponentParameter(505, "NameNote", RuntimeHelpers.TypeCheck((string)value2));
						__builder.AddComponentParameter(506, "Tough", RuntimeHelpers.TypeCheck(o3.Card.Tough));
						__builder.AddComponentParameter(507, "Stunned", RuntimeHelpers.TypeCheck(o3.Card.Stunned));
						__builder.AddComponentParameter(508, "Confused", RuntimeHelpers.TypeCheck(o3.Card.Confused));
						__builder.AddComponentParameter(509, "AriaLabel", RuntimeHelpers.TypeCheck(OptionLabel(o3) + ((text == null) ? "" : (" Engaged with " + text + "."))));
						__builder.AddComponentParameter(510, "Targetable", RuntimeHelpers.TypeCheck(value: true));
						__builder.AddComponentParameter(511, "Targeted", RuntimeHelpers.TypeCheck(value));
						__builder.AddComponentParameter(512, "Grabbable", RuntimeHelpers.TypeCheck(value: true));
						__builder.AddComponentParameter(513, "OnHover", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (bool on) => Light(on ? uid : Guid.Empty))));
						__builder.AddComponentParameter(514, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
						{
							PickOption(o3.ChoiceId);
						})));
						__builder.AddAttribute(515, "Badge", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							foreach (TokenDto item5 in counters)
							{
								renderTreeBuilder.OpenComponent<Token>(516);
								renderTreeBuilder.AddComponentParameter(517, "Icon", "threat");
								renderTreeBuilder.AddComponentParameter(518, "Count", RuntimeHelpers.TypeCheck(item5.Count));
								renderTreeBuilder.AddComponentParameter(519, "Tooltip", RuntimeHelpers.TypeCheck(CounterLabel(item5)));
								renderTreeBuilder.CloseComponent();
							}
						}));
						__builder.CloseComponent();
					}
					__builder.CloseElement();
					__builder.AddMarkupContent(520, "\n        ");
					__builder.OpenElement(521, "div");
					__builder.AddAttribute(522, "class", "prompt__options");
					foreach (var item6 in Decision.CardChoiceOptions.Where((CardChoiceOptionDto x) => x.Card == null).Select((CardChoiceOptionDto item3, int i) => (o: item3, i: i)))
					{
						CardChoiceOptionDto o4 = item6.o;
						int item2 = item6.i;
						int num6 = ((NumberKeys && item2 < 9 && !Decision.CardChoiceOptions.Any((CardChoiceOptionDto x) => x.Card != null)) ? (item2 + 1) : 0);
						__builder.OpenElement(523, "button");
						__builder.AddAttribute(524, "type", "button");
						__builder.AddAttribute(525, "class", "prompt__option " + (_pickedIds.Contains(o4.ChoiceId) ? "is-selected" : ""));
						__builder.AddAttribute(526, "data-spot-key", (num6 > 0) ? num6.ToString() : null);
						__builder.AddAttribute(527, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							PickOption(o4.ChoiceId);
						}));
						if (num6 > 0)
						{
							__builder.OpenElement(528, "kbd");
							__builder.AddAttribute(529, "class", "spot-key");
							__builder.AddContent(530, num6);
							__builder.CloseElement();
						}
						__builder.OpenElement(531, "span");
						__builder.AddContent(532, o4.Description);
						__builder.CloseElement();
						int? incomingDamage = o4.Amount;
						if (incomingDamage.HasValue && incomingDamage.GetValueOrDefault() > 0)
						{
							__builder.OpenElement(533, "small");
							__builder.AddContent(534, o4.Amount);
							__builder.CloseElement();
						}
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
			}
		}
		goto IL_3a23;
		IL_3a23:
		if (ShowLiveLedger)
		{
			__builder.OpenElement(535, "div");
			__builder.AddAttribute(536, "class", "prompt__ledger prompt__ledger--live");
			__builder.OpenComponent<VillainLedger>(537);
			__builder.AddComponentParameter(538, "Ledger", RuntimeHelpers.TypeCheck(Ledger));
			__builder.CloseComponent();
			__builder.CloseElement();
		}
	}

	private static string AckLabel(AcknowledgmentCardDto c)
	{
		List<string> list = new List<string> { c.Name };
		int? boostIcons = c.BoostIcons;
		if (boostIcons.HasValue && boostIcons.GetValueOrDefault() > 0)
		{
			list.Add($"{c.BoostIcons} boost");
		}
		if (!string.IsNullOrEmpty(c.ResultText))
		{
			list.Add(c.ResultText);
		}
		return string.Join(", ", list);
	}

	private string? WithChooser(string? source)
	{
		if (Seats.Count < 2 || Decision == null)
		{
			return source;
		}
		string text = Seats.FirstOrDefault((PlayerStateDto s) => s.PlayerNumber == Decision.OwnerPlayerNumber)?.HeroName;
		if (string.IsNullOrEmpty(text))
		{
			return source;
		}
		if (!string.IsNullOrEmpty(source))
		{
			return text + " · " + source;
		}
		return text;
	}

	private Task Light(string? id)
	{
		if (!OnLightCard.HasDelegate)
		{
			return Task.CompletedTask;
		}
		return OnLightCard.InvokeAsync(id);
	}

	private Task Light(Guid id)
	{
		return Light((id == Guid.Empty) ? null : id.ToString());
	}

	private static string DiscardLabel(CardDto c, bool picked)
	{
		if (!picked)
		{
			return c.Name;
		}
		return c.Name + ", marked to discard";
	}

	private Task ConfirmDiscard()
	{
		return OnDiscard.InvokeAsync((from c in Hand
			where _picked.Contains(c.UniqueId)
			select c.UniqueId.ToString()).ToList());
	}

	private string PayCardLabel(CardDto c)
	{
		return $"{c.Name}, pays {_pp.Value(c)}";
	}

	private static string CounterLabel(TokenDto t)
	{
		return $"{t.Count} {t.Type?.ToLowerInvariant()} counter{((t.Count == 1) ? "" : "s")}";
	}

	private static string OptionLabel(CardChoiceOptionDto o)
	{
		List<string> list = (o.Card?.Tokens ?? new List<TokenDto>()).Where((TokenDto t) => t.Count > 0).Select(CounterLabel).ToList();
		string value = ((list.Count > 0) ? (" (" + string.Join(", ", list) + ")") : "");
		string value2;
		if (o.SourcePile == null)
		{
			value2 = "";
		}
		else
		{
			value2 = (o.SourcePile.StartsWith("Encounter", StringComparison.OrdinalIgnoreCase) ? (", from the " + o.SourcePile.ToLowerInvariant()) : (", from your " + o.SourcePile.ToLowerInvariant()));
		}
		string text = o.Card?.OwnerName;
		string value3 = ((text != null && text.Length > 0) ? (", " + text + "'s card") : "");
		return $"{o.Card?.Name}{value}{value2}{value3}. {o.Description}";
	}

	private static string MulliganLabel(CardDto c, bool picked)
	{
		if (!picked)
		{
			return c.Name;
		}
		return c.Name + ", marked for mulligan";
	}

	private Task PassInterrupt()
	{
		return OnInterrupt.InvokeAsync(new InterruptDecision());
	}

	private Task PickInterrupt(InterruptOptionDto o)
	{
		return OnInterrupt.InvokeAsync(new InterruptDecision
		{
			InterruptId = o.InterruptId,
			SourceCardId = o.SourceCardId
		});
	}

	private void Assign(IndirectDamageTargetDto t, int delta)
	{
		int num = _damage.GetValueOrDefault(t.TargetId) + delta;
		if (num <= 0)
		{
			_damage.Remove(t.TargetId);
		}
		else
		{
			_damage[t.TargetId] = Math.Min(num, t.MaxAssignable);
		}
	}

	private string SplitLabel(IndirectDamageTargetDto t, int got, int left)
	{
		if (!IsThreatSplit)
		{
			if (!IsCounterSplit)
			{
				if (!IsHealSplit)
				{
					return $"{t.TargetName}, {got} assigned, would be left on {left} of {t.MaxHealth}" + (t.HasTough ? ", tough" : "");
				}
				return $"{t.TargetName}, {got} healed, would be on {Math.Min(t.MaxHealth, t.CurrentHealth + got)} of {t.MaxHealth}";
			}
			return $"{t.TargetName}, {got} assigned, would have {t.CurrentHealth + got} counters";
		}
		return $"{t.TargetName}, {got} assigned, would be left on {left} threat";
	}

	private Task ConfirmIndirect()
	{
		return OnChoice.InvokeAsync(JsonSerializer.Serialize(_damage));
	}

	private bool IsPlaced(string card)
	{
		return _bins.Any(((string Card, string Bin) p) => p.Card == card);
	}

	private IEnumerable<CardDto> InBin(string bin)
	{
		return (from p in _bins
			where p.Bin == bin
			select Placeable.FirstOrDefault((CardDto c) => c.UniqueId.ToString() == p.Card)).OfType<CardDto>();
	}

	private static bool IsDeckBin(string bin)
	{
		if (bin == "top" || bin == "bottom")
		{
			return true;
		}
		return false;
	}

	private static string Ordinal(int n)
	{
		return n switch
		{
			1 => "first",
			2 => "second",
			3 => "third",
			_ => $"{n}th",
		};
	}

	private void Unplace(string card)
	{
		_bins.RemoveAll(((string Card, string Bin) p) => p.Card == card);
	}

	private void DropInBin(string bin)
	{
		if (_heldCard != null)
		{
			Unplace(_heldCard);
			_bins.Add((_heldCard, bin));
			_heldCard = null;
		}
	}

	private Task ConfirmBins()
	{
		return OnChoice.InvokeAsync(string.Join("|", _bins.Select(((string Card, string Bin) p) => p.Card + "=" + p.Bin)));
	}

	private RenderFragment RenderPayment(Guid exclude)
	{
		return (RenderTreeBuilder __builder2) =>
		{
			__builder2.OpenElement(539, "div");
			__builder2.AddAttribute(540, "class", "pay");
			__builder2.OpenElement(541, "div");
			__builder2.AddAttribute(542, "class", "pay__group");
			__builder2.AddMarkupContent(543, "<div class=\"pay__label t-label\">Your hand</div>\n            ");
			__builder2.OpenElement(544, "div");
			__builder2.AddAttribute(545, "class", "prompt__cards");
			foreach (CardDto c in Hand.Where((CardDto cardDto) => cardDto.UniqueId != exclude && !cardDto.IsPhantom))
			{
				bool value = _pp.IsPicked(c.UniqueId);
				string text = _pp.Why(c);
				bool flag = text != null;
				__builder2.OpenComponent<Card>(546);
				__builder2.AddComponentParameter(547, "Art", RuntimeHelpers.TypeCheck(c.ImageUrl));
				__builder2.AddComponentParameter(548, "Name", RuntimeHelpers.TypeCheck(c.Name));
				__builder2.AddComponentParameter(549, "Size", "mini");
				__builder2.AddComponentParameter(550, "ShowName", RuntimeHelpers.TypeCheck(value: true));
				__builder2.AddComponentParameter(551, "Wide", RuntimeHelpers.TypeCheck(CardShape.IsWide(c.Type)));
				__builder2.AddComponentParameter(552, "AriaLabel", RuntimeHelpers.TypeCheck(flag ? (c.Name + ", " + text) : PayCardLabel(c)));
				__builder2.AddComponentParameter(553, "Targetable", RuntimeHelpers.TypeCheck(!flag));
				__builder2.AddComponentParameter(554, "Targeted", RuntimeHelpers.TypeCheck(value));
				__builder2.AddComponentParameter(555, "Grabbable", RuntimeHelpers.TypeCheck(!flag));
				__builder2.AddComponentParameter(556, "Dimmed", RuntimeHelpers.TypeCheck(flag));
				__builder2.AddComponentParameter(557, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, flag ? default(EventCallback) : EventCallback.Factory.Create(this, () =>
				{
					_pp.Toggle(c.UniqueId);
				}))));
				__builder2.AddAttribute(558, "Badge", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.OpenElement(559, "span");
					renderTreeBuilder.AddAttribute(560, "class", "pay__worth " + (_pp.IsBoosted(c) ? "is-boosted" : ""));
					renderTreeBuilder.AddContent(561, _pp.Value(c));
					renderTreeBuilder.CloseElement();
				}));
				__builder2.CloseComponent();
			}
			__builder2.CloseElement();
			__builder2.CloseElement();
			__builder2.AddMarkupContent(562, "\n\n        ");
			__builder2.OpenElement(563, "div");
			__builder2.AddAttribute(564, "class", "pay__group");
			__builder2.AddMarkupContent(565, "<div class=\"pay__label t-label\">Resource abilities in play</div>\n            ");
			__builder2.OpenElement(566, "div");
			__builder2.AddAttribute(567, "class", "prompt__cards pay__inplay");
			if (PayAbilities.Any())
			{
				foreach (ResourceAbilityDto payAbility in PayAbilities)
				{
					ResourceAbilityDto ability = payAbility;
					bool flag2 = _pp.CanUse(ability);
					bool value2 = _pp.IsPicked(ability);
					__builder2.OpenElement(568, "div");
					__builder2.AddAttribute(569, "class", "pay__ability");
					__builder2.OpenComponent<Card>(570);
					__builder2.AddComponentParameter(571, "Art", RuntimeHelpers.TypeCheck(ability.ImageUrl));
					__builder2.AddComponentParameter(572, "Name", RuntimeHelpers.TypeCheck(ability.SourceCardName));
					__builder2.AddComponentParameter(573, "Size", "mini");
					__builder2.AddComponentParameter(574, "ShowName", RuntimeHelpers.TypeCheck(value: true));
					__builder2.AddComponentParameter(575, "AriaLabel", RuntimeHelpers.TypeCheck(ability.SourceCardName + ", " + HandPayment.Detail(ability)));
					__builder2.AddComponentParameter(576, "Targetable", RuntimeHelpers.TypeCheck(flag2));
					__builder2.AddComponentParameter(577, "Targeted", RuntimeHelpers.TypeCheck(value2));
					__builder2.AddComponentParameter(578, "Grabbable", RuntimeHelpers.TypeCheck(flag2));
					__builder2.AddComponentParameter(579, "Dimmed", RuntimeHelpers.TypeCheck(!flag2));
					__builder2.AddComponentParameter(580, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, flag2 ? EventCallback.Factory.Create(this, () =>
					{
						_pp.Toggle(ability);
					}) : default(EventCallback))));
					__builder2.AddAttribute(581, "Badge", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.OpenElement(582, "span");
						renderTreeBuilder.AddAttribute(583, "class", "pay__worth " + (_pp.IsBoosted(ability) ? "is-boosted" : ""));
						renderTreeBuilder.AddContent(584, _pp.Value(ability));
						renderTreeBuilder.CloseElement();
					}));
					__builder2.CloseComponent();
					__builder2.AddMarkupContent(585, "\n                            ");
					__builder2.OpenElement(586, "small");
					__builder2.AddAttribute(587, "class", "pay__why");
					__builder2.AddContent(588, HandPayment.Detail(ability));
					__builder2.CloseElement();
					__builder2.CloseElement();
				}
			}
			else
			{
				__builder2.AddMarkupContent(589, "<p class=\"pay__none\">None on the table. This one is paid from your hand.</p>");
			}
			__builder2.CloseElement();
			__builder2.CloseElement();
			__builder2.CloseElement();
		};
	}

	private RenderFragment PayFoot(string label, bool ready, Func<Task> confirm, string backLabel, Func<Task> back)
	{
		return (RenderTreeBuilder __builder2) =>
		{
			__builder2.OpenElement(590, "div");
			__builder2.AddAttribute(591, "class", "prompt__foot");
			__builder2.OpenElement(592, "div");
			__builder2.AddAttribute(593, "class", "prompt__tally");
			__builder2.OpenComponent<ResourceChips>(594);
			__builder2.AddComponentParameter(595, "Items", RuntimeHelpers.TypeCheck(_pp.PaidByType));
			__builder2.AddComponentParameter(596, "Bonus", RuntimeHelpers.TypeCheck(_pp.PaidBonus));
			__builder2.CloseComponent();
			__builder2.AddMarkupContent(597, "\n            ");
			__builder2.AddContent(598, PayTally);
			string requirementNote = _pp.RequirementNote;
			if (requirementNote != null)
			{
				__builder2.OpenElement(599, "span");
				__builder2.AddAttribute(600, "class", "rchips__needs " + (_pp.RequirementMet ? "is-met" : ""));
				__builder2.AddContent(601, requirementNote);
				__builder2.CloseElement();
			}
			__builder2.CloseElement();
			__builder2.AddMarkupContent(602, "\n        ");
			__builder2.OpenElement(603, "div");
			__builder2.AddAttribute(604, "class", "prompt__acts");
			__builder2.OpenComponent<Button>(605);
			__builder2.AddComponentParameter(606, "Weight", "primary");
			__builder2.AddComponentParameter(607, "Class", "prompt__go");
			__builder2.AddComponentParameter(608, "Disabled", RuntimeHelpers.TypeCheck(!ready));
			__builder2.AddComponentParameter(609, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, EventCallback.Factory.Create(this, confirm))));
			__builder2.AddAttribute(610, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(611, label);
			}));
			__builder2.CloseComponent();
			__builder2.AddMarkupContent(612, "\n            ");
			__builder2.OpenComponent<Button>(613);
			__builder2.AddComponentParameter(614, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, EventCallback.Factory.Create(this, back))));
			__builder2.AddAttribute(615, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(616, backLabel);
			}));
			__builder2.CloseComponent();
			__builder2.CloseElement();
			__builder2.CloseElement();
		};
	}

	private RenderFragment RenderPayment(Guid? exclude)
	{
		return RenderPayment(exclude ?? Guid.Empty);
	}

	private void SyncPay()
	{
		string text;
		if (_interrupt != null)
		{
			text = "int:" + _interrupt.InterruptId;
		}
		else
		{
			text = ((Payment != null) ? ("pay:" + Payment.CardUniqueId) : "");
		}
		if (text != _payKey)
		{
			_payKey = text;
			_pp = new HandPayment
			{
				Key = text,
				IsCardCost = (_interrupt == null)
			};
		}
		if (_interrupt != null)
		{
			_pp.Sync(Hand, PayAbilities, InterruptSource);
			_pp.Need = _interrupt.Cost.GetValueOrDefault();
			_pp.Requirement = _interrupt.Requirement ?? new List<string>();
		}
		else if (Payment != null)
		{
			_pp.Sync(Hand, ResourceAbilities, PaymentSubject, Payment);
		}
	}

	private Task BackFromInterrupt()
	{
		_interrupt = null;
		SyncPay();
		return Task.CompletedTask;
	}

	private static string ResponseMeta(InterruptOptionDto o)
	{
		List<string> list = new List<string> { o.SourceCardName };
		if (string.Equals(o.SourceLocation, "Hand", StringComparison.OrdinalIgnoreCase))
		{
			list.Add("from hand");
		}
		if (!string.IsNullOrEmpty(o.Counters))
		{
			list.Add(o.Counters);
		}
		if (o.IsForced)
		{
			list.Add("forced");
		}
		else if (o.IsFree || o.Cost.GetValueOrDefault() == 0)
		{
			list.Add("free");
		}
		else
		{
			list.Add($"cost {o.Cost}");
		}
		return string.Join(" · ", list);
	}

	private static string InterruptDetail(InterruptOptionDto o)
	{
		List<string> list = new List<string>();
		if (!string.IsNullOrEmpty(o.Counters))
		{
			list.Add(o.Counters);
		}
		if (!string.IsNullOrEmpty(o.Description))
		{
			list.Add(o.Description);
		}
		else if (!string.IsNullOrEmpty(o.AbilityText))
		{
			list.Add(o.AbilityText);
		}
		string text = ((o.PrintedCost > o.Cost.GetValueOrDefault()) ? $" ({o.PrintedCost - o.Cost.GetValueOrDefault()} less than printed)" : "");
		if (o.IsForced)
		{
			list.Add("forced");
		}
		else if (o.IsFree || o.Cost.GetValueOrDefault() == 0)
		{
			list.Add("free" + text);
		}
		else
		{
			list.Add($"costs {o.Cost}{text}");
		}
		string text2 = o.SourceLocation?.ToLowerInvariant();
		if (text2 == "tucked")
		{
			list.Add("tucked under your identity");
		}
		else if (!string.IsNullOrEmpty(text2) && text2 != "unknown")
		{
			list.Add("from " + text2);
		}
		return string.Join(" · ", list);
	}

	private RenderFragment Remember(InterruptOptionDto o)
	{
		string now = Prefs.Get(o);
		string label = "Next time for " + o.SourceCardName;
		return (RenderTreeBuilder __builder2) =>
		{
			__builder2.OpenElement(617, "span");
			__builder2.AddAttribute(618, "class", "resp__remember");
			__builder2.AddMarkupContent(619, "<span class=\"t-small t-ink-3\">Next time</span>\n            ");
			__builder2.OpenElement(620, "span");
			__builder2.AddAttribute(621, "class", "seg");
			__builder2.AddAttribute(622, "role", "group");
			__builder2.AddAttribute(623, "aria-label", label);
			(string, string)[] array = new (string, string)[3]
			{
				("ask", "Ask"),
				("always", "Always"),
				("never", "Never")
			};
			for (int i = 0; i < array.Length; i++)
			{
				(string, string) tuple = array[i];
				string item = tuple.Item1;
				string item2 = tuple.Item2;
				string val = item;
				__builder2.OpenElement(624, "button");
				__builder2.AddAttribute(625, "type", "button");
				__builder2.AddAttribute(626, "class", "seg__btn " + ((now == val) ? "is-on" : ""));
				__builder2.AddAttribute(627, "aria-pressed", (now == val) ? "true" : "false");
				__builder2.AddAttribute(628, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Prefs.SetAsync(o, val)));
				__builder2.AddContent(629, item2);
				__builder2.CloseElement();
			}
			__builder2.CloseElement();
			__builder2.CloseElement();
		};
	}

	private Task ChooseInterrupt(InterruptOptionDto o)
	{
		if (o.IsFree || o.Cost.GetValueOrDefault() == 0)
		{
			return OnInterrupt.InvokeAsync(new InterruptDecision
			{
				InterruptId = o.InterruptId,
				SourceCardId = o.SourceCardId,
				ResourceCardIds = new List<string>(),
				ResourceAbilityIds = new List<string>()
			});
		}
		_picked.Clear();
		_interrupt = o;
		SyncPay();
		return Task.CompletedTask;
	}

	private Task ConfirmInterrupt()
	{
		InterruptOptionDto interrupt = _interrupt;
		List<string> resourceCardIds = _pp.PickedCards.Select((CardDto c) => c.UniqueId.ToString()).ToList();
		List<string> pickedAbilityIds = _pp.PickedAbilityIds;
		_interrupt = null;
		SyncPay();
		return OnInterrupt.InvokeAsync(new InterruptDecision
		{
			InterruptId = interrupt.InterruptId,
			SourceCardId = interrupt.SourceCardId,
			ResourceCardIds = resourceCardIds,
			ResourceAbilityIds = pickedAbilityIds
		});
	}

	protected override void OnParametersSet()
	{
		string text = (DiscardPhase ? "discard" : null) ?? Decision?.DecisionId ?? Payment?.CardUniqueId ?? "";
		if (text != _forDecision)
		{
			_forDecision = text;
			_picked.Clear();
			_pickedIds.Clear();
			_damage.Clear();
			_bins.Clear();
			_heldCard = null;
			_interrupt = null;
		}
		SyncPay();
	}

	private (int Mental, int Physical, int Energy, int Wild) Counted()
	{
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		foreach (string id in _pickedIds)
		{
			CardChoiceOptionDto cardChoiceOptionDto = Decision?.CardChoiceOptions?.FirstOrDefault((CardChoiceOptionDto o) => o.ChoiceId == id);
			Dictionary<string, int> dictionary = cardChoiceOptionDto?.ResourceValues;
			string key;
			int value;
			if (dictionary != null && dictionary.Count > 0)
			{
				foreach (KeyValuePair<string, int> item in dictionary)
				{
					item.Deconstruct(out key, out value);
					string text = key;
					int num5 = value;
					switch (text)
					{
					case "Mental":
						num += num5;
						break;
					case "Physical":
						num2 += num5;
						break;
					case "Energy":
						num3 += num5;
						break;
					case "Wild":
						num4 += num5;
						break;
					}
				}
				continue;
			}
			string text2;
			if (!id.Contains('_'))
			{
				text2 = id;
			}
			else
			{
				key = id;
				value = id.LastIndexOf('_') + 1;
				text2 = key.Substring(value, key.Length - value);
			}
			string text3 = text2;
			int num6 = Math.Max(1, cardChoiceOptionDto?.Amount ?? 1);
			switch (text3)
			{
			case "Mental":
				num += num6;
				break;
			case "Physical":
				num2 += num6;
				break;
			case "Energy":
				num3 += num6;
				break;
			case "Wild":
				num4 += num6;
				break;
			}
		}
		return (Mental: num, Physical: num2, Energy: num3, Wild: num4);
	}

	private int DistinctTypes()
	{
		var (num, num2, num3, num4) = Counted();
		return ((num > 0) ? 1 : 0) + ((num2 > 0) ? 1 : 0) + ((num3 > 0) ? 1 : 0) + num4;
	}

	private void Toggle(Guid id)
	{
		if (!_picked.Remove(id))
		{
			_picked.Add(id);
		}
	}

	private void PickOption(string id)
	{
		if (Multi)
		{
			if (!_pickedIds.Remove(id) && _pickedIds.Count < PayCap && (!PayingResources || Decision.ResourceRequirements.Total <= 0 || !CostCovered))
			{
				_pickedIds.Add(id);
			}
		}
		else
		{
			OnChoice.InvokeAsync(id);
		}
	}

	private Task ConfirmMulti()
	{
		return OnChoice.InvokeAsync((_pickedIds.Count == 0) ? "none" : string.Join(",", _pickedIds));
	}

	private Task ConfirmMulligan()
	{
		return OnMulligan.InvokeAsync((from c in Hand
			where _picked.Contains(c.UniqueId)
			select c.UniqueId.ToString()).ToList());
	}

	private Task ConfirmPayment()
	{
		return OnPay.InvokeAsync(_pp.Answer());
	}

	private static string DefenderId(DefenderOptionDto o)
	{
		if (string.IsNullOrEmpty(o.Id))
		{
			return o.DefenderId;
		}
		return o.Id;
	}

	private string DefenderName(DefenderOptionDto o)
	{
		PlayerStateDto playerStateDto = ((Seats.Count > 1) ? Seats.FirstOrDefault((PlayerStateDto s) => s.PlayerNumber == Decision?.OwnerPlayerNumber) : null);
		if (o.Type.Equals("None", StringComparison.OrdinalIgnoreCase) && playerStateDto != null)
		{
			return playerStateDto.HeroName + " takes it undefended";
		}
		string text;
		if (string.IsNullOrEmpty(o.Name))
		{
			text = ((!string.IsNullOrEmpty(o.DefenderName)) ? o.DefenderName : "Take it undefended");
		}
		else
		{
			text = o.Name;
		}
		if (!o.IsOtherPlayer || string.IsNullOrEmpty(o.OwnerName))
		{
			return text;
		}
		if (!o.Type.Equals("Identity", StringComparison.OrdinalIgnoreCase) && !(text == o.OwnerName))
		{
			return text + " (" + o.OwnerName + ") steps in";
		}
		return o.OwnerName + " steps in";
	}

	private Task PickDefender(DefenderOptionDto o)
	{
		return OnDefender.InvokeAsync(DefenderId(o));
	}

	private async Task DefenderEnter(MouseEventArgs e, DefenderOptionDto o)
	{
		if (Peek != null)
		{
			await Peek.HoverAt(JS, e.ClientX, e.ClientY, o.ImageUrl, DefenderName(o), wide: false);
		}
		await Light(DefenderId(o));
	}

	private Task DefenderLeave()
	{
		Peek?.Clear();
		return Light(null);
	}

	private string Consequence(DefenderOptionDto o)
	{
		if (!string.IsNullOrEmpty(o.Consequence))
		{
			return o.Consequence;
		}
		int valueOrDefault = (Decision?.IncomingDamage).GetValueOrDefault();
		(int, int)? boostSwing = BoostSwing;
		bool flag = (Decision?.PendingBoostCount ?? 0) > 0;
		string text = DefenderId(o);
		bool flag2 = ((text == "no_defend" || (text != null && text.Length == 0)) ? true : false);
		bool flag3 = flag2;
		int num = ((!flag3) ? ((o.Defense > 0) ? o.Defense : o.DefenseValue) : 0);
		int num2 = ((o.Health > 0) ? o.Health : o.CurrentHealth);
		bool flag4 = valueOrDefault + (boostSwing?.Item2 ?? 0) - num > 0 || (flag && !boostSwing.HasValue);
		bool flag5 = Decision?.AttackPiercing ?? false;
		if ((o.HasTough & flag4) && !flag5)
		{
			if (!flag3)
			{
				return $"defense {num}, tough prevents it{Left($", left on {num2} of {o.MaxHealth}")}";
			}
			return "tough prevents all of it";
		}
		string text2 = ((o.HasTough & flag4 & flag5) ? ", piercing discards tough" : "");
		if (flag3)
		{
			if (boostSwing.HasValue)
			{
				(int, int) valueOrDefault2 = boostSwing.GetValueOrDefault();
				return $"takes {valueOrDefault + valueOrDefault2.Item1}–{valueOrDefault + valueOrDefault2.Item2}{text2}";
			}
			return (flag ? $"takes all {valueOrDefault} plus boost" : $"takes all {valueOrDefault}") + text2;
		}
		if (boostSwing.HasValue)
		{
			(int, int) valueOrDefault3 = boostSwing.GetValueOrDefault();
			int num3 = Math.Max(0, valueOrDefault + valueOrDefault3.Item1 - num);
			int num4 = Math.Max(0, valueOrDefault + valueOrDefault3.Item2 - num);
			int num5 = Math.Max(0, num2 - num4);
			int num6 = Math.Max(0, num2 - num3);
			string value = ((num3 == num4) ? $"{num3}" : $"{num3}–{num4}");
			string value2 = ((num5 == num6) ? $"{num6}" : $"{num5}–{num6}");
			return $"defense {num}, takes {value}{Left($", leaves {value2} of {o.MaxHealth}")}{text2}";
		}
		int num7 = Math.Max(0, valueOrDefault - num);
		int value3 = Math.Max(0, num2 - num7);
		return (flag ? $"defense {num}, takes {num7} plus boost{Left($", {value3} of {o.MaxHealth} at best")}" : $"defense {num}, takes {num7}{Left($", left on {value3} of {o.MaxHealth}")}") + text2;
		string Left(string result)
		{
			if (o.MaxHealth != int.MaxValue)
			{
				return result;
			}
			return "";
		}
	}

	private static string BoostLabel(BoostCardDto b)
	{
		if (b.HasSurge)
		{
			return $"{b.Name}, {b.BoostIcons} boost, surge";
		}
		return $"{b.Name}, {b.BoostIcons} boost";
	}

	private static string Boosts(int n)
	{
		if (n != 1)
		{
			return $"{n} boost cards";
		}
		return "1 boost card";
	}
}
