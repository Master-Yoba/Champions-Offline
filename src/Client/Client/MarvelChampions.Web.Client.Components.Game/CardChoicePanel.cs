using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.Game.V2;
using MarvelChampions.Web.Client.Components.UI;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Game;

public class CardChoicePanel : ComponentBase
{
	private string? selectedChoiceId;

	private List<string> selectedResourceIds = new List<string>();

	private List<string> selectedCardIds = new List<string>();

	private bool ShowResourcePaymentModal;

	private bool isMinimized;

	private Dictionary<string, int> damageAllocation = new Dictionary<string, int>();

	private Dictionary<string, string> cardAssignments = new Dictionary<string, string>();

	private string? draggingCardId;

	private string? selectedCardId;

	private string? _shownDecisionId;

	private CardDto? hoveredCard;

	[Parameter]
	public PendingDecisionDto? PendingDecision { get; set; }

	[Parameter]
	public EventCallback<string> OnChoiceSelected { get; set; }

	[Parameter]
	public GameStateSnapshot? GameState { get; set; }

	private string? SeatHueClass
	{
		get
		{
			Dictionary<string, PlayerStateDto> dictionary = GameState?.Players;
			if (dictionary == null || dictionary.Count <= 1 || PendingDecision == null)
			{
				return null;
			}
			int n = ((PendingDecision.OwnerPlayerNumber > 0) ? PendingDecision.OwnerPlayerNumber : GameState.CurrentPlayerNumber);
			PlayerStateDto playerStateDto = dictionary.Values.FirstOrDefault((PlayerStateDto p) => p.PlayerNumber == n);
			if (playerStateDto != null)
			{
				return "seat-hue " + SeatHue.Css(playerStateDto.Aspect);
			}
			return null;
		}
	}

	private int MaxAssignableTotal => (PendingDecision?.IndirectDamageTargets?.Sum((IndirectDamageTargetDto t) => t.MaxAssignable)).GetValueOrDefault();

	private int AssignableDamage => Math.Min((PendingDecision?.TotalIndirectDamage).GetValueOrDefault(), MaxAssignableTotal);

	private int IgnoredDamage => (PendingDecision?.TotalIndirectDamage).GetValueOrDefault() - AssignableDamage;

	private int RemainingDamageToAssign => AssignableDamage - damageAllocation.Values.Sum();

	private bool AllPlaced
	{
		get
		{
			if (PendingDecision?.PlaceableCards != null)
			{
				return PendingDecision.PlaceableCards.All((CardDto c) => cardAssignments.ContainsKey(c.UniqueId.ToString()));
			}
			return false;
		}
	}

	private bool IsResourcePayment => PendingDecision?.CardChoiceOptions?.All((CardChoiceOptionDto o) => o.EffectType == "Resource") == true;

	private bool IsMultipleSelection
	{
		get
		{
			if ((PendingDecision?.MaxSelections ?? 1) <= 1)
			{
				return (PendingDecision?.MinSelections ?? 1) == 0;
			}
			return true;
		}
	}

	private bool IsRevealCards => PendingDecision?.CardChoiceOptions?.Any((CardChoiceOptionDto o) => o.EffectType == "Continue") == true;

	private bool IsEffectChoice => PendingDecision?.CardChoiceOptions?.Any((CardChoiceOptionDto o) => o.EffectType == "Effect") == true;

	private bool IsCardSelection
	{
		get
		{
			if (!IsResourcePayment && !IsRevealCards && !IsEffectChoice)
			{
				return PendingDecision?.CardChoiceOptions?.Any((CardChoiceOptionDto o) => o.Card != null && !string.IsNullOrEmpty(o.Card.ImageUrl)) == true;
			}
			return false;
		}
	}

	private bool CanConfirm
	{
		get
		{
			if (IsRevealCards)
			{
				return true;
			}
			if (IsResourcePayment)
			{
				return selectedResourceIds.Count > 0;
			}
			if (IsMultipleSelection)
			{
				int num = PendingDecision?.MinSelections ?? 1;
				return selectedCardIds.Count >= num;
			}
			return !string.IsNullOrEmpty(selectedChoiceId);
		}
	}

	private bool ShowBoostIcons => PendingDecision?.ShowBoostIcons ?? false;

	private int? TotalBoostDamage => PendingDecision?.TotalBoostDamage;

	private CardDto? CardBeingPaidFor => GetCardBeingPaidFor();

	private List<CardDto> AvailableResourceCards => GetAvailableResourceCards();

	private List<ResourceAbilityDto> AvailableResourceAbilities => new List<ResourceAbilityDto>();

	private int TotalResourcesSelected => (PendingDecision?.CardChoiceOptions?.Where((CardChoiceOptionDto o) => selectedResourceIds.Contains(o.ChoiceId)).Sum((CardChoiceOptionDto o) => o.Amount ?? 1)).GetValueOrDefault();

	[Inject]
	private IJSRuntime JSRuntime { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (PendingDecision != null && PendingDecision.DecisionType == "IndirectDamage")
		{
			__builder.OpenElement(0, "div");
			__builder.AddAttribute(1, "class", "choice-overlay");
			__builder.OpenElement(2, "div");
			__builder.AddAttribute(3, "class", "choice-panel bg-dark border border-danger rounded p-4 " + SeatHueClass);
			__builder.OpenElement(4, "div");
			__builder.AddAttribute(5, "class", "choice-header text-center mb-4");
			__builder.OpenElement(6, "h3");
			__builder.AddAttribute(7, "class", "text-danger mb-2");
			__builder.OpenElement(8, "span");
			__builder.AddAttribute(9, "class", "choice-icon");
			__builder.OpenComponent<Icon>(10);
			__builder.AddComponentParameter(11, "Name", "zap-off");
			__builder.AddComponentParameter(12, "Size", RuntimeHelpers.TypeCheck(22));
			__builder.CloseComponent();
			__builder.CloseElement();
			__builder.AddContent(13, " ");
			RenderTreeBuilder renderTreeBuilder = __builder;
			string textContent;
			if (PendingDecision.AllocationUnit == "threat")
			{
				textContent = "REMOVE THREAT";
			}
			else if (PendingDecision.AllocationUnit == "counters")
			{
				textContent = "PLACE COUNTERS";
			}
			else if (PendingDecision.AllocationUnit == "heal")
			{
				textContent = "HEAL DAMAGE";
			}
			else
			{
				textContent = ((PendingDecision.AllocationUnit == "damage") ? "DEAL DAMAGE" : "INDIRECT DAMAGE");
			}
			renderTreeBuilder.AddContent(14, textContent);
			__builder.CloseElement();
			__builder.AddMarkupContent(15, "\n                ");
			__builder.OpenElement(16, "div");
			__builder.AddAttribute(17, "class", "damage-info");
			__builder.OpenElement(18, "span");
			__builder.AddAttribute(19, "class", "text-light fs-5");
			__builder.AddContent(20, PendingDecision.Prompt);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(21, "\n\n            \n            ");
			__builder.OpenElement(22, "div");
			__builder.AddAttribute(23, "class", "damage-counter-section text-center mb-4");
			__builder.OpenElement(24, "div");
			__builder.AddAttribute(25, "class", "damage-remaining " + ((RemainingDamageToAssign == 0) ? "complete" : ""));
			__builder.OpenElement(26, "span");
			__builder.AddAttribute(27, "class", "damage-label");
			RenderTreeBuilder renderTreeBuilder2 = __builder;
			string textContent2;
			if (PendingDecision.AllocationUnit == "threat")
			{
				textContent2 = "Threat";
			}
			else if (PendingDecision.AllocationUnit == "counters")
			{
				textContent2 = "Counters";
			}
			else
			{
				textContent2 = ((PendingDecision.AllocationUnit == "heal") ? "Healing" : "Damage");
			}
			renderTreeBuilder2.AddContent(28, textContent2);
			__builder.AddContent(29, " to assign:");
			__builder.CloseElement();
			__builder.AddMarkupContent(30, "\n                    ");
			__builder.OpenElement(31, "span");
			__builder.AddAttribute(32, "class", "damage-value");
			__builder.AddContent(33, RemainingDamageToAssign);
			__builder.AddContent(34, " / ");
			__builder.AddContent(35, AssignableDamage);
			__builder.CloseElement();
			__builder.CloseElement();
			if (IgnoredDamage > 0)
			{
				__builder.OpenElement(36, "div");
				__builder.AddAttribute(37, "class", "damage-ignored text-muted mt-2");
				__builder.AddContent(38, IgnoredDamage);
				__builder.AddContent(39, " of ");
				__builder.AddContent(40, PendingDecision.TotalIndirectDamage.GetValueOrDefault());
				__builder.AddMarkupContent(41, " ignored — no character has hit points left to take it.\n                    ");
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(42, "\n\n            \n            ");
			__builder.OpenElement(43, "div");
			__builder.AddAttribute(44, "class", "indirect-damage-targets");
			if (PendingDecision.IndirectDamageTargets != null)
			{
				foreach (IndirectDamageTargetDto target in PendingDecision.IndirectDamageTargets)
				{
					int assignedDamage = GetAssignedDamage(target.TargetId);
					bool flag = assignedDamage < target.MaxAssignable && RemainingDamageToAssign > 0;
					bool flag2 = assignedDamage > 0;
					int num = target.CurrentHealth - assignedDamage;
					__builder.OpenElement(45, "div");
					__builder.AddAttribute(46, "class", "damage-target-row " + (target.IsIdentity ? "identity" : "ally") + " " + ((assignedDamage > 0) ? "has-damage" : ""));
					__builder.OpenElement(47, "div");
					__builder.AddAttribute(48, "class", "target-info");
					if (!string.IsNullOrEmpty(target.ImageUrl))
					{
						__builder.OpenElement(49, "img");
						__builder.AddAttribute(50, "src", target.ImageUrl);
						__builder.AddAttribute(51, "alt", target.TargetName);
						__builder.AddAttribute(52, "class", "target-image");
						__builder.AddAttribute(53, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							ShowPreview(target.TargetName, target.ImageUrl);
						}));
						__builder.AddAttribute(54, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)HidePreview));
						__builder.CloseElement();
					}
					__builder.OpenElement(55, "div");
					__builder.AddAttribute(56, "class", "target-details");
					__builder.OpenElement(57, "span");
					__builder.AddAttribute(58, "class", "target-name");
					__builder.AddContent(59, target.TargetName);
					__builder.CloseElement();
					__builder.AddMarkupContent(60, "\n                                    ");
					__builder.OpenElement(61, "span");
					__builder.AddAttribute(62, "class", "target-health " + ((num < target.CurrentHealth) ? "taking-damage" : ""));
					if (PendingDecision.AllocationUnit == "threat")
					{
						__builder.AddContent(63, num);
						__builder.AddContent(64, " threat");
					}
					else if (PendingDecision.AllocationUnit == "counters")
					{
						__builder.AddContent(65, target.CurrentHealth + (target.CurrentHealth - num));
						__builder.AddContent(66, " counters");
					}
					else if (PendingDecision.AllocationUnit == "heal")
					{
						__builder.AddContent(67, Math.Min(target.MaxHealth, target.CurrentHealth + (target.CurrentHealth - num)));
						__builder.AddContent(68, "/");
						__builder.AddContent(69, target.MaxHealth);
						__builder.AddContent(70, " HP");
					}
					else
					{
						__builder.AddContent(71, num);
						__builder.AddContent(72, "/");
						__builder.AddContent(73, target.MaxHealth);
						__builder.AddContent(74, " HP");
					}
					if (target.HasTough)
					{
						__builder.OpenComponent<StatusChip>(75);
						__builder.AddComponentParameter(76, "Type", "tough");
						__builder.CloseComponent();
					}
					__builder.CloseElement();
					__builder.AddMarkupContent(77, "\n                                    ");
					__builder.OpenElement(78, "span");
					__builder.AddAttribute(79, "class", "max-assignable text-muted");
					__builder.AddContent(80, "(max: ");
					__builder.AddContent(81, target.MaxAssignable);
					__builder.AddContent(82, ")");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(83, "\n\n                            \n                            ");
					__builder.OpenElement(84, "div");
					__builder.AddAttribute(85, "class", "damage-counter-controls");
					__builder.OpenElement(86, "button");
					__builder.AddAttribute(87, "class", "btn btn-outline-secondary btn-sm counter-btn");
					__builder.AddAttribute(88, "disabled", !flag2);
					__builder.AddAttribute(89, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						DecrementDamage(target.TargetId);
					}));
					__builder.AddMarkupContent(90, "<span>−</span>");
					__builder.CloseElement();
					__builder.AddMarkupContent(91, "\n                                ");
					__builder.OpenElement(92, "span");
					__builder.AddAttribute(93, "class", "damage-assigned " + ((assignedDamage > 0) ? "has-value" : ""));
					__builder.AddContent(94, assignedDamage);
					__builder.CloseElement();
					__builder.AddMarkupContent(95, "\n                                ");
					__builder.OpenElement(96, "button");
					__builder.AddAttribute(97, "class", "btn btn-outline-danger btn-sm counter-btn");
					__builder.AddAttribute(98, "disabled", !flag);
					__builder.AddAttribute(99, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						IncrementDamage(target.TargetId);
					}));
					__builder.AddMarkupContent(100, "<span>+</span>");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
				}
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(101, "\n\n            \n            ");
			__builder.OpenElement(102, "div");
			__builder.AddAttribute(103, "class", "quick-actions " + (string.IsNullOrEmpty(PendingDecision.AllocationUnit) ? "" : "d-none") + " mt-3 mb-3 d-flex justify-content-center gap-2");
			__builder.OpenElement(104, "button");
			__builder.AddAttribute(105, "class", "btn btn-sm btn-outline-warning");
			__builder.AddAttribute(106, "disabled", RemainingDamageToAssign == 0);
			__builder.AddAttribute(107, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)AssignAllToIdentity));
			__builder.AddMarkupContent(108, "\n                    All to Hero\n                ");
			__builder.CloseElement();
			__builder.AddMarkupContent(109, "\n                ");
			__builder.OpenElement(110, "button");
			__builder.AddAttribute(111, "class", "btn btn-sm btn-outline-secondary");
			__builder.AddAttribute(112, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ResetDamageAssignment));
			__builder.AddMarkupContent(113, "\n                    Reset\n                ");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(114, "\n\n            \n            ");
			__builder.OpenElement(115, "div");
			__builder.AddAttribute(116, "class", "action-section mt-4 d-flex justify-content-center");
			__builder.OpenElement(117, "button");
			__builder.AddAttribute(118, "class", "btn btn-lg btn-danger px-5");
			__builder.AddAttribute(119, "disabled", RemainingDamageToAssign != 0);
			__builder.AddAttribute(120, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ConfirmIndirectDamage));
			if (RemainingDamageToAssign != 0)
			{
				__builder.OpenElement(121, "span");
				__builder.AddContent(122, "Assign ");
				__builder.AddContent(123, RemainingDamageToAssign);
				__builder.AddContent(124, " more ");
				RenderTreeBuilder renderTreeBuilder3 = __builder;
				string textContent3;
				if (PendingDecision.AllocationUnit == "threat")
				{
					textContent3 = "threat";
				}
				else if (PendingDecision.AllocationUnit == "counters")
				{
					textContent3 = "counters";
				}
				else
				{
					textContent3 = ((PendingDecision.AllocationUnit == "heal") ? "healing" : "damage");
				}
				renderTreeBuilder3.AddContent(125, textContent3);
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(126, "span");
				__builder.AddAttribute(127, "class", "d-inline-flex align-items-center gap-2");
				__builder.OpenComponent<Icon>(128);
				__builder.AddComponentParameter(129, "Name", "check");
				__builder.AddComponentParameter(130, "Size", RuntimeHelpers.TypeCheck(18));
				__builder.CloseComponent();
				__builder.AddContent(131, " ");
				RenderTreeBuilder renderTreeBuilder4 = __builder;
				string textContent4;
				if (PendingDecision.AllocationUnit == "threat" || PendingDecision.AllocationUnit == "counters")
				{
					textContent4 = "Confirm";
				}
				else
				{
					textContent4 = ((PendingDecision.AllocationUnit == "heal") ? "Confirm healing" : "Confirm Damage");
				}
				renderTreeBuilder4.AddContent(132, textContent4);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		else if (PendingDecision != null && PendingDecision.DecisionType == "PlaceCardsIntoBins")
		{
			__builder.OpenElement(133, "div");
			__builder.AddAttribute(134, "class", "choice-overlay");
			__builder.OpenElement(135, "div");
			__builder.AddAttribute(136, "class", "choice-panel place-cards-panel bg-dark border border-info rounded p-4 " + SeatHueClass);
			__builder.OpenElement(137, "div");
			__builder.AddAttribute(138, "class", "choice-header text-center mb-3");
			__builder.OpenElement(139, "h3");
			__builder.AddAttribute(140, "class", "text-info mb-2");
			__builder.OpenElement(141, "span");
			__builder.AddAttribute(142, "class", "choice-icon");
			__builder.OpenComponent<Icon>(143);
			__builder.AddComponentParameter(144, "Name", "layout");
			__builder.AddComponentParameter(145, "Size", RuntimeHelpers.TypeCheck(22));
			__builder.CloseComponent();
			__builder.CloseElement();
			__builder.AddMarkupContent(146, " PLACE CARDS\n                ");
			__builder.CloseElement();
			__builder.AddMarkupContent(147, "\n                ");
			__builder.OpenElement(148, "div");
			__builder.AddAttribute(149, "class", "card-info");
			__builder.OpenElement(150, "span");
			__builder.AddAttribute(151, "class", "text-light");
			__builder.AddContent(152, PendingDecision.Prompt);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(153, "\n\n            \n            ");
			__builder.OpenElement(154, "div");
			__builder.AddAttribute(155, "class", "placement-section");
			__builder.AddMarkupContent(156, "<h6 class=\"placement-section-title\">Drag cards into a destination, or tap a card then its destination</h6>\n                ");
			__builder.OpenElement(157, "div");
			__builder.AddAttribute(158, "class", "placement-pool");
			__builder.AddAttribute(159, "ondragover", EventCallback.Factory.Create((object)this, (Action<DragEventArgs>)OnDragOverNoop));
			__builder.AddEventPreventDefaultAttribute(160, "ondragover", value: true);
			__builder.AddAttribute(161, "ondragenter", EventCallback.Factory.Create((object)this, (Action<DragEventArgs>)OnDragOverNoop));
			__builder.AddEventPreventDefaultAttribute(162, "ondragenter", value: true);
			__builder.AddAttribute(163, "ondrop", EventCallback.Factory.Create<DragEventArgs>(this, () =>
			{
				DropOnPool();
			}));
			__builder.AddEventPreventDefaultAttribute(164, "ondrop", value: true);
			foreach (CardDto card in PendingDecision.PlaceableCards?.Where((CardDto c) => !cardAssignments.ContainsKey(c.UniqueId.ToString())) ?? Enumerable.Empty<CardDto>())
			{
				__builder.OpenElement(165, "div");
				__builder.AddAttribute(166, "class", "placement-card " + ((selectedCardId == card.UniqueId.ToString()) ? "selected" : ""));
				__builder.AddAttribute(167, "draggable", "true");
				__builder.AddAttribute(168, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					ShowPreview(card);
				}));
				__builder.AddAttribute(169, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)HidePreview));
				__builder.AddAttribute(170, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					ToggleSelectCard(card.UniqueId.ToString());
				}));
				__builder.AddAttribute(171, "ondragstart", EventCallback.Factory.Create<DragEventArgs>(this, () =>
				{
					HidePreview();
					StartDrag(card.UniqueId.ToString());
				}));
				if (!string.IsNullOrEmpty(card.ImageUrl))
				{
					__builder.OpenElement(172, "img");
					__builder.AddAttribute(173, "src", card.ImageUrl);
					__builder.AddAttribute(174, "alt", card.Name);
					__builder.AddAttribute(175, "class", "placement-card-image");
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(176, "div");
					__builder.AddAttribute(177, "class", "placement-card-fallback");
					__builder.AddContent(178, card.Name);
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			List<CardDto>? placeableCards = PendingDecision.PlaceableCards;
			if (placeableCards != null && placeableCards.All((CardDto c) => cardAssignments.ContainsKey(c.UniqueId.ToString())))
			{
				__builder.AddMarkupContent(179, "<div class=\"placement-empty\">All cards placed</div>");
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(180, "\n\n            \n            ");
			__builder.OpenElement(181, "div");
			__builder.AddAttribute(182, "class", "placement-bins");
			IEnumerable<BinOptionDto> bins = PendingDecision.Bins;
			foreach (BinOptionDto item in bins ?? Enumerable.Empty<BinOptionDto>())
			{
				string binId = item.Id;
				__builder.OpenElement(183, "div");
				__builder.AddAttribute(184, "class", "placement-bin");
				__builder.AddAttribute(185, "ondragover", EventCallback.Factory.Create((object)this, (Action<DragEventArgs>)OnDragOverNoop));
				__builder.AddEventPreventDefaultAttribute(186, "ondragover", value: true);
				__builder.AddAttribute(187, "ondragenter", EventCallback.Factory.Create((object)this, (Action<DragEventArgs>)OnDragOverNoop));
				__builder.AddEventPreventDefaultAttribute(188, "ondragenter", value: true);
				__builder.AddAttribute(189, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					TapBin(binId);
				}));
				__builder.AddAttribute(190, "ondrop", EventCallback.Factory.Create<DragEventArgs>(this, () =>
				{
					DropOnBin(binId);
				}));
				__builder.AddEventPreventDefaultAttribute(191, "ondrop", value: true);
				__builder.OpenElement(192, "div");
				__builder.AddAttribute(193, "class", "placement-bin-label");
				__builder.AddContent(194, item.Label);
				__builder.CloseElement();
				__builder.AddMarkupContent(195, "\n                        ");
				__builder.OpenElement(196, "div");
				__builder.AddAttribute(197, "class", "placement-bin-content");
				foreach (CardDto card2 in GetCardsInBin(binId))
				{
					__builder.OpenElement(198, "div");
					__builder.AddAttribute(199, "class", "placement-card");
					__builder.AddAttribute(200, "draggable", "true");
					__builder.AddAttribute(201, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						ShowPreview(card2);
					}));
					__builder.AddAttribute(202, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)HidePreview));
					__builder.AddAttribute(203, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						TapAssignedCard(card2.UniqueId.ToString());
					}));
					__builder.AddEventStopPropagationAttribute(204, "onclick", value: true);
					__builder.AddAttribute(205, "ondragstart", EventCallback.Factory.Create<DragEventArgs>(this, () =>
					{
						HidePreview();
						StartDrag(card2.UniqueId.ToString());
					}));
					if (!string.IsNullOrEmpty(card2.ImageUrl))
					{
						__builder.OpenElement(206, "img");
						__builder.AddAttribute(207, "src", card2.ImageUrl);
						__builder.AddAttribute(208, "alt", card2.Name);
						__builder.AddAttribute(209, "class", "placement-card-image");
						__builder.CloseElement();
					}
					else
					{
						__builder.OpenElement(210, "div");
						__builder.AddAttribute(211, "class", "placement-card-fallback");
						__builder.AddContent(212, card2.Name);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(213, "\n\n            ");
			__builder.OpenElement(214, "div");
			__builder.AddAttribute(215, "class", "d-flex justify-content-center mt-3 gap-2");
			__builder.OpenElement(216, "button");
			__builder.AddAttribute(217, "class", "btn btn-outline-secondary");
			__builder.AddAttribute(218, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ResetPlacements));
			__builder.AddContent(219, "Reset");
			__builder.CloseElement();
			__builder.AddMarkupContent(220, "\n                ");
			__builder.OpenElement(221, "button");
			__builder.AddAttribute(222, "class", "btn btn-success");
			__builder.AddAttribute(223, "disabled", !AllPlaced);
			__builder.AddAttribute(224, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ConfirmPlacements));
			__builder.OpenElement(225, "span");
			__builder.AddAttribute(226, "class", "d-inline-flex align-items-center gap-2");
			__builder.OpenComponent<Icon>(227);
			__builder.AddComponentParameter(228, "Name", "check");
			__builder.AddComponentParameter(229, "Size", RuntimeHelpers.TypeCheck(18));
			__builder.CloseComponent();
			__builder.AddContent(230, " Confirm");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		else if (PendingDecision != null && PendingDecision.DecisionType == "CardChoice")
		{
			if (isMinimized)
			{
				__builder.OpenElement(239, "div");
				__builder.AddAttribute(240, "class", "choice-minimized");
				__builder.AddAttribute(241, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)RestorePanel));
				__builder.OpenElement(242, "span");
				__builder.AddAttribute(243, "class", "minimized-icon");
				__builder.OpenComponent<Icon>(244);
				__builder.AddComponentParameter(245, "Name", "sparkles");
				__builder.AddComponentParameter(246, "Size", RuntimeHelpers.TypeCheck(16));
				__builder.CloseComponent();
				__builder.CloseElement();
				__builder.AddMarkupContent(247, "\n            ");
				__builder.OpenElement(248, "span");
				__builder.AddAttribute(249, "class", "minimized-text");
				__builder.AddContent(250, PendingDecision.SourceCardShortName ?? PendingDecision.SourceCard?.Name ?? "Choice Pending");
				__builder.CloseElement();
				__builder.AddMarkupContent(251, "\n            ");
				__builder.OpenElement(252, "span");
				__builder.AddAttribute(253, "class", "minimized-expand");
				__builder.OpenComponent<Icon>(254);
				__builder.AddComponentParameter(255, "Name", "chevron-up");
				__builder.AddComponentParameter(256, "Size", RuntimeHelpers.TypeCheck(12));
				__builder.CloseComponent();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(257, "div");
				__builder.AddAttribute(258, "class", "choice-overlay");
				__builder.OpenElement(259, "div");
				__builder.AddAttribute(260, "class", "choice-panel bg-dark border border-warning rounded " + (IsCardSelection ? "p-3" : "p-4") + " " + SeatHueClass);
				__builder.OpenElement(261, "div");
				__builder.AddAttribute(262, "class", "choice-header " + (IsCardSelection ? "compact mb-3" : "text-center mb-4"));
				__builder.OpenElement(263, "button");
				__builder.AddAttribute(264, "class", "btn-minimize");
				__builder.AddAttribute(265, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)MinimizePanel));
				__builder.AddAttribute(266, "title", "Hide to view board");
				__builder.OpenComponent<Icon>(267);
				__builder.AddComponentParameter(268, "Name", "chevron-down");
				__builder.AddComponentParameter(269, "Size", RuntimeHelpers.TypeCheck(12));
				__builder.CloseComponent();
				__builder.AddMarkupContent(270, " Hide\n                ");
				__builder.CloseElement();
				if (IsCardSelection)
				{
					__builder.OpenElement(271, "h4");
					__builder.AddAttribute(272, "class", "text-warning mb-1 d-flex align-items-center gap-2");
					__builder.OpenComponent<Icon>(273);
					__builder.AddComponentParameter(274, "Name", "sparkles");
					__builder.AddComponentParameter(275, "Size", RuntimeHelpers.TypeCheck(18));
					__builder.CloseComponent();
					__builder.AddMarkupContent(276, "\n                        ");
					__builder.OpenElement(277, "span");
					__builder.AddContent(278, string.IsNullOrWhiteSpace(PendingDecision.Prompt) ? "Choose a card" : PendingDecision.Prompt);
					__builder.CloseElement();
					__builder.CloseElement();
					if (!string.IsNullOrWhiteSpace(PendingDecision.SourceCardShortName))
					{
						__builder.OpenElement(279, "div");
						__builder.AddAttribute(280, "class", "source-chip text-muted small");
						__builder.AddContent(281, "from ");
						__builder.AddContent(282, PendingDecision.SourceCardShortName);
						__builder.CloseElement();
					}
				}
				else
				{
					__builder.OpenElement(283, "h3");
					__builder.AddAttribute(284, "class", "text-warning mb-2");
					__builder.OpenElement(285, "span");
					__builder.AddAttribute(286, "class", "choice-icon");
					__builder.OpenComponent<Icon>(287);
					__builder.AddComponentParameter(288, "Name", "sparkles");
					__builder.AddComponentParameter(289, "Size", RuntimeHelpers.TypeCheck(22));
					__builder.CloseComponent();
					__builder.CloseElement();
					__builder.AddContent(290, " ");
					__builder.AddContent(291, IsRevealCards ? "REVEALED CARDS" : "CHOOSE AN EFFECT");
					__builder.CloseElement();
					__builder.AddMarkupContent(292, "\n                    ");
					__builder.OpenElement(293, "div");
					__builder.AddAttribute(294, "class", "card-info");
					if (PendingDecision.SourceCard != null)
					{
						__builder.OpenElement(295, "span");
						__builder.AddAttribute(296, "class", "card-name text-light fs-5");
						__builder.AddAttribute(297, "style", "white-space: normal; overflow: visible; text-overflow: clip; word-break: break-word; display: inline-block; max-width: 100%;");
						__builder.AddContent(298, PendingDecision.SourceCard.Name);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
				if (PendingDecision.SourceCard?.ImageUrl != null && !IsCardSelection && !IsRevealCards)
				{
					__builder.OpenElement(299, "div");
					__builder.AddAttribute(300, "class", "card-image-container text-center mb-4");
					__builder.OpenElement(301, "img");
					__builder.AddAttribute(302, "src", PendingDecision.SourceCard.ImageUrl);
					__builder.AddAttribute(303, "alt", PendingDecision.SourceCard.Name);
					__builder.AddAttribute(304, "class", "choice-card-image");
					__builder.AddAttribute(305, "onerror", "this.style.display='none';");
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.OpenElement(306, "div");
				__builder.AddAttribute(307, "class", "choice-options");
				if (!IsCardSelection)
				{
					__builder.OpenElement(308, "h5");
					__builder.AddAttribute(309, "class", "text-light mb-3");
					if (IsRevealCards)
					{
						__builder.OpenElement(310, "span");
						__builder.AddContent(311, PendingDecision.Prompt);
						__builder.CloseElement();
					}
					else if (IsResourcePayment)
					{
						__builder.AddMarkupContent(312, "<span>Select resources to pay:</span>");
					}
					else
					{
						__builder.AddMarkupContent(313, "<span>Select an option:</span>");
					}
					__builder.CloseElement();
				}
				if (ShowBoostIcons && TotalBoostDamage.HasValue)
				{
					__builder.OpenElement(314, "div");
					__builder.AddAttribute(315, "class", "total-boost-damage-display mb-3 p-3 bg-danger bg-opacity-25 border border-danger rounded text-center");
					__builder.OpenElement(316, "span");
					__builder.AddAttribute(317, "class", "text-danger fs-4");
					__builder.OpenElement(318, "span");
					__builder.AddAttribute(319, "class", "boost-star me-2");
					__builder.OpenComponent<Icon>(320);
					__builder.AddComponentParameter(321, "Name", "star");
					__builder.AddComponentParameter(322, "Size", RuntimeHelpers.TypeCheck(18));
					__builder.CloseComponent();
					__builder.CloseElement();
					__builder.AddMarkupContent(323, "\n                            Total Damage: ");
					__builder.OpenElement(324, "strong");
					__builder.AddContent(325, TotalBoostDamage);
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
				}
				if (IsResourcePayment)
				{
					__builder.OpenElement(326, "div");
					__builder.AddAttribute(327, "class", "resource-total-display mb-3 p-2 bg-secondary rounded");
					__builder.OpenElement(328, "span");
					__builder.AddAttribute(329, "class", "text-warning");
					__builder.AddContent(330, "Resources Selected: ");
					__builder.AddContent(331, TotalResourcesSelected);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				if (PendingDecision.CardChoiceOptions != null && PendingDecision.CardChoiceOptions.Count > 0)
				{
					if (!IsEffectChoice && PendingDecision.CardChoiceOptions.Any((CardChoiceOptionDto o) => o.Card != null))
					{
						__builder.OpenElement(332, "div");
						__builder.AddAttribute(333, "class", "card-selection-grid");
						foreach (CardChoiceOptionDto option in PendingDecision.CardChoiceOptions.Where((CardChoiceOptionDto o) => o.EffectType != "Continue"))
						{
							bool flag3;
							if (IsResourcePayment)
							{
								flag3 = selectedResourceIds.Contains(option.ChoiceId);
							}
							else
							{
								flag3 = (IsMultipleSelection ? selectedCardIds.Contains(option.ChoiceId) : (selectedChoiceId == option.ChoiceId));
							}
							if (option.Card == null)
							{
								continue;
							}
							if (IsRevealCards)
							{
								__builder.OpenElement(334, "div");
								__builder.AddAttribute(335, "class", "card-selection-wrapper reveal-only");
								__builder.AddAttribute(336, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
								{
									ShowPreview(option.Card);
								}));
								__builder.AddAttribute(337, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)HidePreview));
								__builder.AddAttribute(338, "title", option.Card.Name);
								__builder.OpenElement(339, "img");
								__builder.AddAttribute(340, "src", option.Card.ImageUrl);
								__builder.AddAttribute(341, "alt", option.Card.Name);
								__builder.AddAttribute(342, "class", "card-choice-image");
								__builder.CloseElement();
								if (ShowBoostIcons && GetBoostIconCount(option.Card.UniqueId.ToString()) > 0)
								{
									__builder.OpenElement(343, "div");
									__builder.AddAttribute(344, "class", "boost-icon-badge");
									__builder.OpenElement(345, "span");
									__builder.AddAttribute(346, "class", "boost-star");
									__builder.OpenComponent<Icon>(347);
									__builder.AddComponentParameter(348, "Name", "star");
									__builder.AddComponentParameter(349, "Size", RuntimeHelpers.TypeCheck(13));
									__builder.CloseComponent();
									__builder.CloseElement();
									__builder.AddMarkupContent(350, "\n                                                    ");
									__builder.OpenElement(351, "span");
									__builder.AddAttribute(352, "class", "boost-count");
									__builder.AddContent(353, GetBoostIconCount(option.Card.UniqueId.ToString()));
									__builder.CloseElement();
									__builder.CloseElement();
								}
								else if (ShowBoostIcons)
								{
									__builder.OpenElement(354, "div");
									__builder.AddAttribute(355, "class", "boost-icon-badge zero-boost");
									__builder.OpenElement(356, "span");
									__builder.AddAttribute(357, "class", "boost-star");
									__builder.OpenComponent<Icon>(358);
									__builder.AddComponentParameter(359, "Name", "star");
									__builder.AddComponentParameter(360, "Size", RuntimeHelpers.TypeCheck(13));
									__builder.CloseComponent();
									__builder.CloseElement();
									__builder.AddMarkupContent(361, "\n                                                    ");
									__builder.AddMarkupContent(362, "<span class=\"boost-count\">0</span>");
									__builder.CloseElement();
								}
								__builder.CloseElement();
								continue;
							}
							__builder.OpenElement(363, "div");
							__builder.AddAttribute(364, "class", "card-selection-wrapper " + (flag3 ? "selected" : ""));
							__builder.AddAttribute(365, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
							{
								SelectChoice(option);
							}));
							__builder.AddAttribute(366, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
							{
								ShowPreview(option.Card);
							}));
							__builder.AddAttribute(367, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)HidePreview));
							__builder.AddAttribute(368, "title", option.Card.Name);
							__builder.OpenElement(369, "img");
							__builder.AddAttribute(370, "src", option.Card.ImageUrl);
							__builder.AddAttribute(371, "alt", option.Card.Name);
							__builder.AddAttribute(372, "class", "card-choice-image");
							__builder.CloseElement();
							if (option.Amount.HasValue && option.Amount > 0)
							{
								__builder.OpenElement(373, "span");
								__builder.AddAttribute(374, "class", "resource-amount-badge");
								__builder.AddContent(375, option.Amount);
								__builder.CloseElement();
							}
							if ((IsResourcePayment & flag3) && selectedResourceIds.Count > 1)
							{
								__builder.OpenElement(376, "span");
								__builder.AddAttribute(377, "class", "discard-order-badge");
								__builder.AddAttribute(378, "title", "Discarded " + (selectedResourceIds.IndexOf(option.ChoiceId) + 1) + " of " + selectedResourceIds.Count);
								__builder.AddContent(379, selectedResourceIds.IndexOf(option.ChoiceId) + 1);
								__builder.CloseElement();
							}
							if (option.Card.Health.HasValue && option.Card.MaxHealth.HasValue)
							{
								int value = option.Card.Health.Value;
								int value2 = option.Card.MaxHealth.Value;
								bool flag4 = value < value2;
								__builder.OpenElement(380, "div");
								__builder.AddAttribute(381, "class", "card-health-badge " + (flag4 ? "damaged" : ""));
								__builder.OpenElement(382, "span");
								__builder.AddAttribute(383, "class", "health-icon");
								__builder.OpenComponent<Icon>(384);
								__builder.AddComponentParameter(385, "Name", "heart");
								__builder.AddComponentParameter(386, "Size", RuntimeHelpers.TypeCheck(11));
								__builder.CloseComponent();
								__builder.CloseElement();
								__builder.AddMarkupContent(387, "\n                                                    ");
								__builder.OpenElement(388, "span");
								__builder.AddAttribute(389, "class", "health-value");
								__builder.AddContent(390, value);
								__builder.AddContent(391, "/");
								__builder.AddContent(392, value2);
								__builder.CloseElement();
								__builder.CloseElement();
							}
							if (option.Card.Threat.HasValue)
							{
								int value3 = option.Card.Threat.Value;
								int num2 = option.Card.ThreatLimit ?? option.Card.BaseThreat.GetValueOrDefault();
								__builder.OpenElement(393, "div");
								__builder.AddAttribute(394, "class", "card-threat-badge");
								__builder.OpenElement(395, "span");
								__builder.AddAttribute(396, "class", "threat-icon");
								__builder.OpenComponent<Icon>(397);
								__builder.AddComponentParameter(398, "Name", "crosshair");
								__builder.AddComponentParameter(399, "Size", RuntimeHelpers.TypeCheck(11));
								__builder.CloseComponent();
								__builder.CloseElement();
								__builder.AddMarkupContent(400, "\n                                                    ");
								__builder.OpenElement(401, "span");
								__builder.AddAttribute(402, "class", "threat-value");
								__builder.AddContent(403, value3);
								__builder.AddContent(404, (num2 > 0) ? $"/{num2}" : "");
								__builder.CloseElement();
								__builder.CloseElement();
							}
							if (option.Card.Tokens != null && option.Card.Tokens.Any())
							{
								__builder.OpenElement(405, "div");
								__builder.AddAttribute(406, "class", "card-tokens-container");
								foreach (TokenDto token in option.Card.Tokens)
								{
									__builder.OpenElement(407, "div");
									__builder.AddAttribute(408, "class", "card-token-badge token-" + token.Type.ToLower());
									__builder.OpenElement(409, "span");
									__builder.AddAttribute(410, "class", "token-icon");
									__builder.AddContent(411, GetTokenIcon(token.Type));
									__builder.CloseElement();
									__builder.AddMarkupContent(412, "\n                                                            ");
									__builder.OpenElement(413, "span");
									__builder.AddAttribute(414, "class", "token-count");
									__builder.AddContent(415, token.Count);
									__builder.CloseElement();
									__builder.CloseElement();
								}
								__builder.CloseElement();
							}
							if (option.Card.StunnedCount > 0 || option.Card.ConfusedCount > 0 || option.Card.Tough)
							{
								__builder.OpenElement(416, "div");
								__builder.AddAttribute(417, "class", "card-status-container");
								if (option.Card.StunnedCount > 0)
								{
									__builder.OpenComponent<StatusChip>(418);
									__builder.AddComponentParameter(419, "Type", "stunned");
									__builder.AddComponentParameter(420, "Count", RuntimeHelpers.TypeCheck(option.Card.StunnedCount));
									__builder.AddComponentParameter(421, "Active", RuntimeHelpers.TypeCheck(option.Card.Stunned));
									__builder.CloseComponent();
								}
								if (option.Card.ConfusedCount > 0)
								{
									__builder.OpenComponent<StatusChip>(422);
									__builder.AddComponentParameter(423, "Type", "confused");
									__builder.AddComponentParameter(424, "Count", RuntimeHelpers.TypeCheck(option.Card.ConfusedCount));
									__builder.AddComponentParameter(425, "Active", RuntimeHelpers.TypeCheck(option.Card.Confused));
									__builder.CloseComponent();
								}
								if (option.Card.Tough)
								{
									__builder.OpenComponent<StatusChip>(426);
									__builder.AddComponentParameter(427, "Type", "tough");
									__builder.CloseComponent();
								}
								__builder.CloseElement();
							}
							__builder.CloseElement();
						}
						__builder.CloseElement();
					}
					else
					{
						__builder.OpenElement(428, "div");
						__builder.AddAttribute(429, "class", "options-list");
						foreach (CardChoiceOptionDto option2 in PendingDecision.CardChoiceOptions)
						{
							bool flag5;
							if (IsResourcePayment)
							{
								flag5 = selectedResourceIds.Contains(option2.ChoiceId);
							}
							else
							{
								flag5 = (IsMultipleSelection ? selectedCardIds.Contains(option2.ChoiceId) : (selectedChoiceId == option2.ChoiceId));
							}
							__builder.OpenElement(430, "div");
							__builder.AddAttribute(431, "class", "choice-option " + (flag5 ? "selected" : ""));
							__builder.AddAttribute(432, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
							{
								SelectChoice(option2);
							}));
							__builder.OpenElement(433, "div");
							__builder.AddAttribute(434, "class", "option-content");
							__builder.OpenElement(435, "span");
							__builder.AddAttribute(436, "class", "option-icon");
							__builder.AddContent(437, (MarkupString)GetEffectIcon(option2.EffectType));
							__builder.CloseElement();
							__builder.AddMarkupContent(438, "\n                                        ");
							__builder.OpenElement(439, "span");
							__builder.AddAttribute(440, "class", "option-description");
							__builder.AddContent(441, option2.Description);
							__builder.CloseElement();
							__builder.CloseElement();
							if (option2.Amount.HasValue && option2.Amount.Value > 0)
							{
								__builder.OpenElement(442, "span");
								__builder.AddAttribute(443, "class", "option-amount badge bg-secondary");
								__builder.AddContent(444, option2.Amount);
								__builder.CloseElement();
							}
							__builder.CloseElement();
						}
						__builder.CloseElement();
					}
				}
				else
				{
					__builder.AddMarkupContent(445, "<p class=\"text-muted text-center\">No options available</p>");
				}
				__builder.CloseElement();
				if (IsResourcePayment && selectedResourceIds.Count > 1)
				{
					__builder.AddMarkupContent(446, "<div class=\"discard-order-hint text-secondary small text-center mt-2\">\n                    Cards are discarded in the order you select them &mdash; the last one ends up on top of your discard pile.\n                </div>");
				}
				__builder.OpenElement(447, "div");
				__builder.AddAttribute(448, "class", "action-section mt-4 d-flex justify-content-center gap-2");
				__builder.OpenElement(449, "button");
				__builder.AddAttribute(450, "class", "btn btn-lg btn-warning px-5");
				__builder.AddAttribute(451, "disabled", !CanConfirm);
				__builder.AddAttribute(452, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ConfirmChoice));
				if (IsRevealCards)
				{
					__builder.AddMarkupContent(453, "<span>Continue</span>");
				}
				else if (IsMultipleSelection)
				{
					__builder.OpenElement(454, "span");
					__builder.AddContent(455, "Confirm Selection (");
					__builder.AddContent(456, selectedCardIds.Count);
					__builder.AddContent(457, " / ");
					__builder.AddContent(458, PendingDecision?.MinSelections ?? 1);
					__builder.AddContent(459, " selected)");
					__builder.CloseElement();
				}
				else if (string.IsNullOrEmpty(selectedChoiceId) && !IsResourcePayment)
				{
					__builder.AddMarkupContent(460, "<span>Select an Option</span>");
				}
				else if (IsResourcePayment)
				{
					__builder.OpenElement(461, "span");
					__builder.AddContent(462, "Confirm Selection (");
					__builder.AddContent(463, selectedResourceIds.Count);
					__builder.AddContent(464, " resources)");
					__builder.CloseElement();
				}
				else
				{
					__builder.AddMarkupContent(465, "<span>Confirm Choice</span>");
				}
				__builder.CloseElement();
				PendingDecisionDto? pendingDecision = PendingDecision;
				if (pendingDecision != null && pendingDecision.AllowCancel)
				{
					__builder.OpenElement(466, "button");
					__builder.AddAttribute(467, "class", "btn btn-lg btn-outline-secondary px-4");
					__builder.AddAttribute(468, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)CancelChoice));
					__builder.AddMarkupContent(469, "<span>Cancel</span>");
					__builder.CloseElement();
				}
				PendingDecisionDto? pendingDecision2 = PendingDecision;
				if (pendingDecision2 != null && pendingDecision2.AllowPass)
				{
					__builder.OpenElement(470, "button");
					__builder.AddAttribute(471, "class", "btn btn-lg btn-secondary px-4");
					__builder.AddAttribute(472, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)PassChoice));
					__builder.AddMarkupContent(473, "<span>Pass / No Defend</span>");
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
		}
		__builder.OpenComponent<GameCardPreview>(474);
		__builder.AddComponentParameter(475, "Card", RuntimeHelpers.TypeCheck(hoveredCard));
		__builder.AddComponentParameter(476, "IsVisible", RuntimeHelpers.TypeCheck(hoveredCard != null));
		__builder.CloseComponent();
		__builder.AddMarkupContent(477, "\n\n\n");
		__builder.AddMarkupContent(478, "<style>\n    /* ===== Drag-and-drop Card Placement ===== */\n    .place-cards-panel {\n        max-width: 900px;\n        width: 92vw;\n    }\n\n    .placement-section-title {\n        color: var(--text-secondary);\n        font-size: 0.75rem;\n        margin: 0 0 4px 0;\n        text-transform: uppercase;\n        letter-spacing: 0.5px;\n        text-align: center;\n    }\n\n    .placement-pool {\n        min-height: 130px;\n        padding: 8px;\n        margin-bottom: 14px;\n        border: 2px dashed rgba(173, 216, 230, 0.5);\n        border-radius: 8px;\n        display: flex;\n        flex-wrap: wrap;\n        gap: 8px;\n        justify-content: center;\n        align-items: center;\n        background: rgba(13, 24, 33, 0.4);\n    }\n\n    .placement-empty {\n        color: #6e7681;\n        font-style: italic;\n    }\n\n    .placement-bins {\n        display: grid;\n        grid-template-columns: repeat(auto-fit, minmax(170px, 1fr));\n        gap: 10px;\n    }\n\n    .placement-bin {\n        min-height: 150px;\n        padding: 8px;\n        border: 2px dashed rgba(105, 192, 255, 0.55);\n        border-radius: 8px;\n        background: rgba(56, 139, 253, 0.06);\n        display: flex;\n        flex-direction: column;\n        gap: 6px;\n    }\n\n    .placement-bin-label {\n        color: #79c0ff;\n        font-size: 0.85rem;\n        font-weight: 600;\n        text-align: center;\n        text-transform: uppercase;\n        letter-spacing: 0.4px;\n    }\n\n    .placement-bin-content {\n        flex: 1;\n        display: flex;\n        flex-wrap: wrap;\n        gap: 6px;\n        justify-content: center;\n        align-content: flex-start;\n    }\n\n    .placement-card {\n        width: 80px;\n        height: 112px;\n        border-radius: 6px;\n        overflow: hidden;\n        cursor: grab;\n        border: 1px solid var(--border-default);\n        background: #1a1f24;\n        transition: transform 0.15s ease, box-shadow 0.15s ease;\n    }\n\n    .placement-card:hover {\n        transform: scale(1.05);\n        box-shadow: 0 4px 14px rgba(0,0,0,0.45);\n    }\n\n    .placement-card:active {\n        cursor: grabbing;\n    }\n\n    .placement-card.selected {\n        outline: 3px solid #17a2b8;\n        outline-offset: 2px;\n        transform: scale(1.05);\n    }\n\n    .placement-card-image {\n        width: 100%;\n        height: 100%;\n        object-fit: cover;\n        /* Block child element from intercepting drag events; let them bubble to the draggable parent. */\n        pointer-events: none;\n        -webkit-user-drag: none;\n        user-select: none;\n    }\n\n    .placement-card-fallback {\n        height: 100%;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        padding: 4px;\n        color: var(--text-primary);\n        font-size: 0.7rem;\n        text-align: center;\n        pointer-events: none;\n        user-select: none;\n    }\n\n    /* ===== Minimized State ===== */\n    .choice-minimized {\n        position: fixed;\n        bottom: 100px;\n        left: 50%;\n        transform: translateX(-50%);\n        background: var(--surface-base);\n        backdrop-filter: blur(20px);\n        -webkit-backdrop-filter: blur(20px);\n        color: var(--text-primary);\n        padding: 12px 24px;\n        border-radius: 30px;\n        cursor: pointer;\n        z-index: 1300;\n        display: flex;\n        align-items: center;\n        gap: 10px;\n        border: 0.5px solid var(--border-default);\n        box-shadow: var(--shadow-panel);\n        animation: bounceIn 0.3s ease-out;\n        font-family: var(--font-system);\n        font-weight: 600;\n        transition: all 0.2s ease;\n    }\n\n    .choice-minimized:hover {\n        transform: translateX(-50%) scale(1.03);\n        background: var(--surface-hover);\n        border-color: var(--border-prominent);\n    }\n\n    .minimized-icon {\n        font-size: 1.3rem;\n    }\n\n    .minimized-text {\n        max-width: 200px;\n        overflow: hidden;\n        text-overflow: ellipsis;\n        white-space: nowrap;\n        font-family: var(--font-text);\n    }\n\n    .minimized-expand {\n        font-size: 0.8rem;\n        opacity: 0.6;\n    }\n\n    /* ===== Minimize Button ===== */\n    .btn-minimize {\n        position: absolute;\n        top: 10px;\n        right: 10px;\n        background: var(--surface-input);\n        border: 0.5px solid var(--border-default);\n        color: var(--text-secondary);\n        padding: 6px 12px;\n        border-radius: var(--radius-sm);\n        cursor: pointer;\n        font-family: var(--font-system);\n        font-size: 0.85rem;\n        font-weight: 600;\n        transition: all 0.2s ease;\n    }\n\n    .btn-minimize:hover {\n        background: var(--surface-active);\n        border-color: var(--border-prominent);\n        color: var(--text-primary);\n    }\n\n    /* ===== Keyframes ===== */\n    @keyframes bounceIn {\n        0% { transform: translateX(-50%) translateY(12px) scale(0.98); opacity: 0; }\n        100% { transform: translateX(-50%) translateY(0) scale(1); opacity: 1; }\n    }\n\n    @keyframes fadeIn {\n        from { opacity: 0; }\n        to { opacity: 1; }\n    }\n\n    @keyframes slideUp {\n        from {\n            transform: translateY(12px) scale(0.98);\n            opacity: 0;\n        }\n        to {\n            transform: translateY(0) scale(1);\n            opacity: 1;\n        }\n    }\n\n    /* ===== Overlay (side sheet) ===== */\n    .choice-overlay {\n        position: fixed;\n        top: 0;\n        left: 0;\n        right: 0;\n        bottom: 200px;\n        background: rgba(0, 0, 0, 0.3);\n        display: flex;\n        justify-content: flex-end;\n        align-items: stretch;\n        z-index: 1300;\n        animation: fadeIn 0.2s ease-out;\n    }\n\n    /* ===== Panel (slides in from right) ===== */\n    .choice-panel {\n        width: 480px;\n        max-width: 100vw;\n        height: 100%;\n        overflow-y: auto;\n        animation: slideInRight 0.25s cubic-bezier(0.32, 0.72, 0, 1);\n        position: relative;\n        background: var(--surface-base);\n        border-left: 1px solid var(--border-default);\n        border-radius: 0;\n        box-shadow: -8px 0 24px rgba(0, 0, 0, 0.3);\n        padding: 24px;\n        font-family: var(--font-system);\n    }\n\n    /* Pin Confirm / Cancel to the bottom of the scrolling panel so the\n     * action buttons stay reachable when the option list is long enough\n     * to require scrolling. Extends to the panel edges and shows a subtle\n     * top border to separate it from the scrolling content. */\n    .choice-panel .action-section {\n        position: sticky;\n        bottom: -24px;\n        margin: 24px -24px -24px;\n        padding: 16px 24px 24px;\n        background: var(--surface-base);\n        border-top: 0.5px solid var(--border-default);\n        box-shadow: 0 -8px 16px -8px rgba(0, 0, 0, 0.4);\n        z-index: 10;\n    }\n\n    @keyframes slideInRight {\n        from { transform: translateX(100%); }\n        to { transform: translateX(0); }\n    }\n\n    /* ===== Header ===== */\n    .choice-icon {\n        font-size: 2rem;\n    }\n\n    .card-name {\n        display: block;\n        margin-top: 8px;\n        font-family: var(--font-text);\n    }\n\n    /* ===== Card Image ===== */\n    .card-image-container {\n        display: flex;\n        justify-content: center;\n    }\n\n    .choice-card-image {\n        max-width: 200px;\n        max-height: 280px;\n        border-radius: var(--radius-md);\n        box-shadow: 0 4px 16px rgba(0, 0, 0, 0.3);\n    }\n\n    /* ===== Options List (text-based) ===== */\n    .options-list {\n        display: flex;\n        flex-direction: column;\n        gap: 10px;\n    }\n\n    .choice-option {\n        background: var(--surface-input);\n        border: 0.5px solid var(--border-default);\n        border-radius: var(--radius-md);\n        padding: 14px 18px;\n        cursor: pointer;\n        transition: all 0.2s ease;\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        font-family: var(--font-text);\n    }\n\n    .choice-option:hover {\n        background: var(--surface-hover);\n        border-color: var(--border-prominent);\n    }\n\n    .choice-option.selected {\n        background: var(--surface-active);\n        border-color: var(--color-success-border);\n    }\n\n    .option-content {\n        display: flex;\n        align-items: center;\n        gap: 12px;\n    }\n\n    .option-icon {\n        font-size: 1.5rem;\n    }\n\n    .option-description {\n        font-size: 1.05rem;\n        color: var(--text-primary);\n        font-weight: 600;\n    }\n\n    .option-amount {\n        font-size: 0.9rem;\n        padding: 4px 12px;\n        background: var(--surface-input);\n        border: 0.5px solid var(--border-default);\n        border-radius: var(--radius-sm);\n        color: var(--text-secondary);\n        font-weight: 600;\n    }\n\n    /* ===== Compact header (card-selection layout) =====\n     * When the choice options are themselves cards with artwork, the source\n     * card preview is redundant — collapse the header to a single line so the\n     * cards get the vertical real estate. */\n    .choice-header.compact {\n        text-align: left;\n        position: relative;\n        padding-right: 76px; /* leave space for .btn-minimize */\n    }\n\n    .choice-header.compact h4 {\n        font-family: var(--font-system);\n        font-size: 1.05rem;\n        font-weight: 600;\n        line-height: 1.3;\n    }\n\n    .choice-header.compact .source-chip {\n        font-size: 0.78rem;\n        opacity: 0.7;\n    }\n\n    /* ===== Card Selection Grid ===== */\n    /* No max-height/overflow here on purpose. The panel itself scrolls and pins\n     * Confirm / Cancel with the sticky .action-section below, so capping the grid\n     * only nests a second scroller inside it — one with no visible affordance on\n     * touch. That trap cut the last row of a 5-option choice in half on phones and\n     * hid the option after it entirely. */\n    .card-selection-grid {\n        display: flex;\n        flex-wrap: wrap;\n        gap: 10px;\n        padding: 6px;\n        justify-content: center;\n    }\n\n    .card-selection-wrapper {\n        position: relative;\n        cursor: pointer;\n        transition: all 0.2s ease;\n        border-radius: var(--radius-md);\n        padding: 0;\n        background: transparent;\n        display: inline-block;\n        border: 0.5px solid transparent;\n    }\n\n    .card-selection-wrapper:hover {\n        transform: translateY(-3px);\n        box-shadow: 0 4px 12px rgba(0, 0, 0, 0.3);\n    }\n\n    .card-selection-wrapper.reveal-only {\n        cursor: default;\n        border: 0.5px solid var(--border-default);\n    }\n\n    .card-selection-wrapper.reveal-only:hover {\n        transform: none;\n        box-shadow: none;\n    }\n\n    .card-selection-wrapper.selected {\n        box-shadow: 0 0 0 2px rgba(52, 199, 89, 0.4);\n        border-color: var(--color-success-border);\n    }\n\n    .card-choice-image {\n        width: 120px;\n        height: auto;\n        border-radius: var(--radius-sm);\n        display: block;\n    }\n\n    /* ===== Resource Amount Badge ===== */\n    .resource-amount-badge {\n        position: absolute;\n        top: 5px;\n        right: 5px;\n        background: var(--color-warning-bg);\n        color: var(--color-warning);\n        border: 0.5px solid var(--color-warning-border);\n        border-radius: 50%;\n        width: 28px;\n        height: 28px;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        font-weight: 600;\n        font-size: 1rem;\n        backdrop-filter: blur(8px);\n        -webkit-backdrop-filter: blur(8px);\n    }\n\n    /* Discard position within this payment. Sits opposite the resource amount so the\n       two never overlap on a card that shows both. */\n    .discard-order-badge {\n        position: absolute;\n        top: 5px;\n        left: 5px;\n        background: var(--color-success-bg);\n        color: var(--color-success);\n        border: 0.5px solid var(--color-success-border);\n        border-radius: 50%;\n        width: 24px;\n        height: 24px;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        font-weight: 700;\n        font-size: 0.85rem;\n        backdrop-filter: blur(8px);\n        -webkit-backdrop-filter: blur(8px);\n    }\n\n    /* ===== Boost Icon Badge ===== */\n    .boost-icon-badge {\n        position: absolute;\n        bottom: 5px;\n        right: 5px;\n        background: var(--color-warning-bg);\n        color: var(--color-warning);\n        border: 0.5px solid var(--color-warning-border);\n        border-radius: var(--radius-sm);\n        padding: 4px 10px;\n        display: flex;\n        align-items: center;\n        gap: 5px;\n        font-size: 0.9rem;\n        font-weight: 600;\n        backdrop-filter: blur(8px);\n        -webkit-backdrop-filter: blur(8px);\n    }\n\n    .boost-icon-badge.zero-boost {\n        background: var(--surface-input);\n        color: var(--text-tertiary);\n        border-color: var(--border-default);\n    }\n\n    .boost-star {\n        font-size: 1.1rem;\n    }\n\n    .boost-count {\n        font-size: 1.1rem;\n    }\n\n    /* ===== Total Boost Damage Display ===== */\n    .total-boost-damage-display {\n        font-weight: 600;\n        background: var(--color-danger-bg) !important;\n        border-color: var(--color-danger-border) !important;\n        border-radius: var(--radius-md) !important;\n    }\n\n    /* ===== Health Badge ===== */\n    .card-health-badge {\n        position: absolute;\n        bottom: 5px;\n        left: 5px;\n        background: var(--color-success-bg);\n        color: var(--color-success);\n        border: 0.5px solid var(--color-success-border);\n        border-radius: var(--radius-sm);\n        padding: 3px 7px;\n        display: flex;\n        align-items: center;\n        gap: 4px;\n        font-size: 0.8rem;\n        font-weight: 600;\n        backdrop-filter: blur(8px);\n        -webkit-backdrop-filter: blur(8px);\n    }\n\n    .card-health-badge.damaged {\n        background: var(--color-danger-bg);\n        color: var(--color-danger);\n        border-color: var(--color-danger-border);\n    }\n\n    .health-icon {\n        font-size: 0.85rem;\n    }\n\n    /* ===== Threat Badge ===== */\n    .card-threat-badge {\n        position: absolute;\n        bottom: 5px;\n        right: 5px;\n        background: var(--color-danger-bg);\n        color: var(--color-danger);\n        border: 0.5px solid var(--color-danger-border);\n        border-radius: var(--radius-sm);\n        padding: 3px 7px;\n        display: flex;\n        align-items: center;\n        gap: 4px;\n        font-size: 0.8rem;\n        font-weight: 600;\n        backdrop-filter: blur(8px);\n        -webkit-backdrop-filter: blur(8px);\n    }\n\n    .threat-icon {\n        font-size: 0.85rem;\n    }\n\n    .threat-value {\n        font-size: 0.8rem;\n    }\n\n    /* ===== Token Badges ===== */\n    .card-tokens-container {\n        position: absolute;\n        top: 5px;\n        left: 5px;\n        display: flex;\n        flex-direction: column;\n        gap: 4px;\n    }\n\n    .card-token-badge {\n        background: var(--surface-input);\n        color: var(--text-secondary);\n        border: 0.5px solid var(--border-default);\n        border-radius: var(--radius-sm);\n        padding: 2px 6px;\n        display: flex;\n        align-items: center;\n        gap: 3px;\n        font-size: 0.75rem;\n        font-weight: 600;\n        backdrop-filter: blur(8px);\n        -webkit-backdrop-filter: blur(8px);\n    }\n\n    .card-token-badge.token-web {\n        background: rgba(224, 224, 224, 0.15);\n        color: rgba(224, 224, 224, 0.9);\n        border-color: rgba(224, 224, 224, 0.2);\n    }\n\n    .card-token-badge.token-snoop {\n        background: rgba(123, 31, 162, 0.2);\n        color: rgba(186, 130, 222, 0.9);\n        border-color: rgba(123, 31, 162, 0.3);\n    }\n\n    .card-token-badge.token-charge {\n        background: rgba(255, 143, 0, 0.15);\n        color: rgba(255, 179, 71, 0.9);\n        border-color: rgba(255, 143, 0, 0.25);\n    }\n\n    .card-token-badge.token-energy {\n        background: rgba(255, 214, 0, 0.15);\n        color: rgba(255, 225, 79, 0.9);\n        border-color: rgba(255, 214, 0, 0.25);\n    }\n\n    .card-token-badge.token-arrow {\n        background: rgba(67, 160, 71, 0.15);\n        color: rgba(129, 199, 132, 0.9);\n        border-color: rgba(67, 160, 71, 0.25);\n    }\n\n    .token-icon {\n        font-size: 0.8rem;\n    }\n\n    .token-count {\n        font-size: 0.7rem;\n    }\n\n    /* ===== Status Badges ===== */\n    .card-status-container {\n        position: absolute;\n        bottom: 5px;\n        right: 5px;\n        display: flex;\n        gap: 4px;\n    }\n\n    .card-status-badge {\n        width: 26px;\n        height: 26px;\n        border-radius: 50%;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        font-size: 0.85rem;\n        backdrop-filter: blur(8px);\n        -webkit-backdrop-filter: blur(8px);\n        border: 0.5px solid var(--border-default);\n    }\n\n    .status-stunned {\n        background: rgba(255, 193, 7, 0.2);\n        border-color: rgba(255, 193, 7, 0.3);\n    }\n\n    .status-confused {\n        background: rgba(111, 66, 193, 0.25);\n        border-color: rgba(111, 66, 193, 0.35);\n    }\n\n    .status-tough {\n        background: rgba(23, 162, 184, 0.2);\n        border-color: rgba(23, 162, 184, 0.3);\n    }\n\n    /* ===== Indirect Damage UI ===== */\n    .damage-counter-section {\n        background: var(--color-danger-bg);\n        border-radius: var(--radius-md);\n        padding: 16px;\n        border: 0.5px solid var(--color-danger-border);\n    }\n\n    .damage-remaining {\n        font-size: 1.4rem;\n        font-weight: 600;\n        color: var(--text-primary);\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        gap: 12px;\n        font-family: var(--font-system);\n    }\n\n    .damage-remaining.complete {\n        color: var(--color-success);\n    }\n\n    .damage-remaining.complete .damage-value {\n        color: var(--color-success);\n    }\n\n    .damage-ignored {\n        font-size: 0.9rem;\n        line-height: 1.3;\n        color: var(--text-secondary);\n        font-family: var(--font-system);\n    }\n\n    .damage-label {\n        color: var(--text-secondary);\n    }\n\n    .damage-value {\n        color: var(--color-danger);\n        font-size: 1.6rem;\n    }\n\n    .indirect-damage-targets {\n        display: flex;\n        flex-direction: column;\n        gap: 10px;\n        max-height: 350px;\n        overflow-y: auto;\n        padding: 8px;\n    }\n\n    .damage-target-row {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        background: var(--surface-input);\n        border: 0.5px solid var(--border-default);\n        border-radius: var(--radius-md);\n        padding: 12px 16px;\n        transition: all 0.2s ease;\n    }\n\n    .damage-target-row.identity {\n        border-color: var(--color-warning-border);\n        background: var(--color-warning-bg);\n    }\n\n    .damage-target-row.ally {\n        border-color: var(--color-info-border);\n    }\n\n    .damage-target-row.has-damage {\n        border-color: var(--color-danger-border);\n        background: var(--color-danger-bg);\n    }\n\n    .target-info {\n        display: flex;\n        align-items: center;\n        gap: 12px;\n    }\n\n    .target-image {\n        width: 50px;\n        height: 50px;\n        object-fit: cover;\n        border-radius: var(--radius-sm);\n        border: 0.5px solid var(--border-default);\n    }\n\n    .target-details {\n        display: flex;\n        flex-direction: column;\n        gap: 2px;\n    }\n\n    .target-name {\n        font-weight: 600;\n        color: var(--text-primary);\n        font-size: 1rem;\n        font-family: var(--font-text);\n    }\n\n    .target-health {\n        font-size: 0.9rem;\n        color: var(--color-success);\n        display: flex;\n        align-items: center;\n        gap: 6px;\n    }\n\n    .target-health.taking-damage {\n        color: var(--color-danger);\n        font-weight: 600;\n    }\n\n    .tough-badge {\n        font-size: 0.85rem;\n    }\n\n    .max-assignable {\n        font-size: 0.8rem;\n        color: var(--text-tertiary);\n    }\n\n    .damage-counter-controls {\n        display: flex;\n        align-items: center;\n        gap: 8px;\n    }\n\n    .counter-btn {\n        width: 36px;\n        height: 36px;\n        padding: 0;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        font-size: 1.4rem;\n        font-weight: 600;\n        border-radius: 50%;\n        transition: all 0.15s ease;\n    }\n\n    .counter-btn:not(:disabled):hover {\n        transform: scale(1.08);\n    }\n\n    .counter-btn:disabled {\n        opacity: 0.35;\n        cursor: not-allowed;\n    }\n\n    .damage-assigned {\n        font-size: 1.5rem;\n        font-weight: 600;\n        min-width: 40px;\n        text-align: center;\n        color: var(--text-tertiary);\n        font-family: var(--font-system);\n    }\n\n    .damage-assigned.has-value {\n        color: var(--color-danger);\n    }\n\n    .quick-actions {\n        border-top: 0.5px solid var(--border-default);\n        padding-top: 12px;\n    }\n\n    /* ===== Resource Total Display ===== */\n    .resource-total-display {\n        background: var(--surface-input) !important;\n        border: 0.5px solid var(--border-default);\n        border-radius: var(--radius-sm) !important;\n        font-weight: 600;\n    }\n\n    .resource-total-display .text-warning {\n        color: var(--color-warning) !important;\n    }\n\n    /* ===== Phase 4: mobile bottom-sheet treatment =====\n     *\n     * On phones the side-rail (480px from the right) covers most of the\n     * board AND forces awkward horizontal eye travel. Re-style the\n     * overlay/panel as a bottom sheet so the top half of the board stays\n     * visible while the player makes their choice.\n     *\n     * The DOM is identical to desktop — this is presentation only. */\n    /* Also covers a phone in landscape: a Pixel-class device is ~915px wide there, so it fell out\n       of the width-only breakpoint and inherited the desktop rules on a ~410px-tall viewport —\n       where `bottom: 200px` crushes the panel and puts the confirm button out of reach. */\n    @media (max-width: 767px), (max-height: 500px) and (pointer: coarse) {\n        .choice-overlay {\n            top: 0;\n            bottom: 0;\n            background: rgba(0, 0, 0, 0.55);\n            display: flex;\n            align-items: flex-end;\n            justify-content: stretch;\n            animation: choice-fade-mobile var(--dur-base) var(--ease-out);\n        }\n\n        .choice-panel {\n            width: 100%;\n            max-width: 100vw;\n            height: auto;\n            max-height: 75vh;\n            border-radius: 16px 16px 0 0;\n            border-left: none;\n            border-top: var(--hairline-strong);\n            box-shadow: var(--elev-sheet);\n            padding: 28px 16px 16px;\n            padding-bottom: calc(16px + var(--safe-bottom, 0px));\n            animation: choice-slide-up var(--dur-slow) var(--ease-out);\n        }\n\n        /* Grip handle — gives the sheet an iOS-style \"I'm draggable\" cue\n         * even though we're not yet wiring real drag gestures. */\n        .choice-panel::before {\n            content: '';\n            position: absolute;\n            top: 8px;\n            left: 50%;\n            transform: translateX(-50%);\n            width: 44px;\n            height: 4px;\n            border-radius: 2px;\n            background: rgba(255, 255, 255, 0.22);\n            pointer-events: none;\n        }\n\n        /* Sticky footer override — already sticky on desktop, here we\n         * extend it to the sheet edges and re-pad for safe-area. */\n        .choice-panel .action-section {\n            /* bottom must track the negative bottom margin (it is -24px on desktop to match\n               the -24px margin there); left at -24px the confirm button parks below the\n               scrollport on a short sheet. The safe-area term offsets the extra padding\n               added just below. */\n            bottom: calc(-16px - var(--safe-bottom, 0px));\n            margin: 16px -16px -16px;\n            padding: 12px 16px calc(12px + var(--safe-bottom, 0px));\n        }\n\n        /* Inline header — minimize button + title share a row instead of\n         * the title being centered with the minimize floating top-right\n         * (that overlaps the grip on the narrow sheet). */\n        .choice-header {\n            text-align: left !important;\n            position: relative;\n            padding-right: 80px; /* leave space for .btn-minimize */\n        }\n\n        .choice-header h3 {\n            font-size: 1.15rem !important;\n            margin-bottom: 4px !important;\n        }\n\n        .btn-minimize {\n            top: -18px !important;       /* into the grip zone */\n            right: 0 !important;\n            padding: 4px 10px !important;\n            font-size: 0.78rem !important;\n        }\n\n        /* Card grid: tighten to fit narrow sheet. Height is left to the sheet -\n         * see the base rule. */\n        .card-selection-grid {\n            gap: 10px;\n            padding: 6px;\n        }\n\n        .card-choice-image {\n            width: 110px;\n        }\n\n        /* Choice icon is huge in the header on desktop — scale down */\n        .choice-icon {\n            font-size: 1.4rem !important;\n        }\n\n        /* Indirect damage rows: keep them tap-friendly, bigger counter\n         * buttons so they hit the 44px touch target. */\n        .indirect-damage-targets {\n            gap: 8px;\n            padding: 4px 0;\n            max-height: 38vh;\n        }\n\n        .damage-target-row {\n            padding: 10px 12px;\n        }\n\n        .target-image {\n            width: 40px;\n            height: 40px;\n        }\n\n        .counter-btn {\n            width: var(--touch-min);\n            height: var(--touch-min);\n            font-size: 1.5rem;\n        }\n\n        .damage-assigned {\n            min-width: 36px;\n            font-size: 1.4rem;\n        }\n\n        /* The minimized chip floats above the new sheet position */\n        .choice-minimized {\n            bottom: calc(var(--command-deck-peek-h, 116px) + 14px + var(--safe-bottom, 0px));\n        }\n\n        @keyframes choice-fade-mobile {\n            from { background: rgba(0, 0, 0, 0); }\n            to   { background: rgba(0, 0, 0, 0.55); }\n        }\n\n        @keyframes choice-slide-up {\n            from { transform: translateY(100%); }\n            to   { transform: translateY(0); }\n        }\n\n        /* Override the desktop slideInRight animation completely */\n        .choice-panel {\n            animation: choice-slide-up var(--dur-slow) var(--ease-out) !important;\n        }\n    }\n</style>");
	}

	private IEnumerable<CardDto> GetCardsInBin(string binId)
	{
		if (PendingDecision?.PlaceableCards == null)
		{
			yield break;
		}
		foreach (CardDto placeableCard in PendingDecision.PlaceableCards)
		{
			if (cardAssignments.TryGetValue(placeableCard.UniqueId.ToString(), out string value) && value == binId)
			{
				yield return placeableCard;
			}
		}
	}

	private void StartDrag(string cardId)
	{
		draggingCardId = cardId;
	}

	private void OnDragOverNoop(DragEventArgs _)
	{
	}

	private void DropOnBin(string binId)
	{
		if (!string.IsNullOrEmpty(draggingCardId))
		{
			cardAssignments[draggingCardId] = binId;
			draggingCardId = null;
			StateHasChanged();
		}
	}

	private void DropOnPool()
	{
		if (!string.IsNullOrEmpty(draggingCardId))
		{
			cardAssignments.Remove(draggingCardId);
			draggingCardId = null;
			StateHasChanged();
		}
	}

	private void ToggleSelectCard(string cardId)
	{
		selectedCardId = ((selectedCardId == cardId) ? null : cardId);
		StateHasChanged();
	}

	private void TapBin(string binId)
	{
		if (!string.IsNullOrEmpty(selectedCardId))
		{
			cardAssignments[selectedCardId] = binId;
			selectedCardId = null;
			StateHasChanged();
		}
	}

	private void TapAssignedCard(string cardId)
	{
		cardAssignments.Remove(cardId);
		selectedCardId = null;
		StateHasChanged();
	}

	private void ResetPlacements()
	{
		cardAssignments.Clear();
		draggingCardId = null;
		selectedCardId = null;
		StateHasChanged();
	}

	private async Task ConfirmPlacements()
	{
		if (AllPlaced)
		{
			string arg = string.Join("|", cardAssignments.Select((KeyValuePair<string, string> kv) => kv.Key + "=" + kv.Value));
			await OnChoiceSelected.InvokeAsync(arg);
			cardAssignments.Clear();
		}
	}

	private int GetAssignedDamage(string targetId)
	{
		if (!damageAllocation.TryGetValue(targetId, out var value))
		{
			return 0;
		}
		return value;
	}

	private void IncrementDamage(string targetId)
	{
		if (RemainingDamageToAssign <= 0)
		{
			return;
		}
		IndirectDamageTargetDto indirectDamageTargetDto = PendingDecision?.IndirectDamageTargets?.FirstOrDefault((IndirectDamageTargetDto t) => t.TargetId == targetId);
		if (indirectDamageTargetDto != null)
		{
			int assignedDamage = GetAssignedDamage(targetId);
			if (assignedDamage < indirectDamageTargetDto.MaxAssignable)
			{
				damageAllocation[targetId] = assignedDamage + 1;
				StateHasChanged();
			}
		}
	}

	private void DecrementDamage(string targetId)
	{
		int assignedDamage = GetAssignedDamage(targetId);
		if (assignedDamage > 0)
		{
			damageAllocation[targetId] = assignedDamage - 1;
			if (damageAllocation[targetId] == 0)
			{
				damageAllocation.Remove(targetId);
			}
			StateHasChanged();
		}
	}

	private void AssignAllToIdentity()
	{
		IndirectDamageTargetDto indirectDamageTargetDto = PendingDecision?.IndirectDamageTargets?.FirstOrDefault((IndirectDamageTargetDto t) => t.IsIdentity);
		if (indirectDamageTargetDto != null)
		{
			damageAllocation.Clear();
			int value = Math.Min(AssignableDamage, indirectDamageTargetDto.MaxAssignable);
			damageAllocation[indirectDamageTargetDto.TargetId] = value;
			StateHasChanged();
		}
	}

	private void ResetDamageAssignment()
	{
		damageAllocation.Clear();
		StateHasChanged();
	}

	private async Task ConfirmIndirectDamage()
	{
		if (RemainingDamageToAssign == 0)
		{
			string arg = JsonSerializer.Serialize(damageAllocation);
			await OnChoiceSelected.InvokeAsync(arg);
			damageAllocation.Clear();
		}
	}

	private void MinimizePanel()
	{
		isMinimized = true;
	}

	private void RestorePanel()
	{
		isMinimized = false;
	}

	private int GetBoostIconCount(string uniqueId)
	{
		if (PendingDecision?.BoostIconCounts == null)
		{
			return 0;
		}
		if (!PendingDecision.BoostIconCounts.TryGetValue(uniqueId, out var value))
		{
			return 0;
		}
		return value;
	}

	private CardDto? GetCardBeingPaidFor()
	{
		if (PendingDecision?.SourceCard != null)
		{
			return PendingDecision.SourceCard;
		}
		return null;
	}

	private List<CardDto> GetAvailableResourceCards()
	{
		if (IsResourcePayment && PendingDecision?.CardChoiceOptions != null)
		{
			List<CardDto> list = new List<CardDto>();
			{
				foreach (CardChoiceOptionDto option in PendingDecision.CardChoiceOptions)
				{
					if (GameState?.Players == null || !GameState.Players.Any())
					{
						continue;
					}
					PlayerStateDto playerStateDto = GameState.Players.Values.FirstOrDefault();
					if (playerStateDto == null)
					{
						continue;
					}
					CardDto cardDto = playerStateDto.Hand?.FirstOrDefault((CardDto c) => c.UniqueId.ToString() == option.ChoiceId);
					if (cardDto != null)
					{
						list.Add(cardDto);
						continue;
					}
					CardDto cardDto2 = playerStateDto.Allies?.FirstOrDefault((CardDto a) => a.UniqueId.ToString() == option.ChoiceId);
					if (cardDto2 != null)
					{
						list.Add(cardDto2);
						continue;
					}
					CardDto cardDto3 = playerStateDto.Upgrades?.FirstOrDefault((CardDto u) => u.UniqueId.ToString() == option.ChoiceId);
					if (cardDto3 != null)
					{
						list.Add(cardDto3);
						continue;
					}
					CardDto cardDto4 = playerStateDto.Supports?.FirstOrDefault((CardDto s) => s.UniqueId.ToString() == option.ChoiceId);
					if (cardDto4 != null)
					{
						list.Add(cardDto4);
					}
				}
				return list;
			}
		}
		if (GameState?.Players != null && GameState.Players.Any())
		{
			return GameState.Players.Values.FirstOrDefault()?.Hand ?? new List<CardDto>();
		}
		return new List<CardDto>();
	}

	protected override void OnParametersSet()
	{
		string text = PendingDecision?.DecisionId;
		if (text != _shownDecisionId)
		{
			_shownDecisionId = text;
			isMinimized = false;
			selectedCardIds.Clear();
			selectedResourceIds.Clear();
			selectedChoiceId = null;
		}
		if (PendingDecision == null)
		{
			hoveredCard = null;
		}
		if (PendingDecision == null)
		{
			return;
		}
		Console.WriteLine($"[CardChoicePanel] Received PendingDecision: DecisionType={PendingDecision.DecisionType}, Options count={PendingDecision.CardChoiceOptions?.Count ?? 0}");
		Console.WriteLine($"[CardChoicePanel] IsResourcePayment={IsResourcePayment}");
		if (PendingDecision.CardChoiceOptions == null)
		{
			return;
		}
		bool value = PendingDecision.CardChoiceOptions.Any((CardChoiceOptionDto o) => o.Card != null);
		Console.WriteLine($"[CardChoicePanel] Has card data: {value}");
		foreach (CardChoiceOptionDto cardChoiceOption in PendingDecision.CardChoiceOptions)
		{
			Console.WriteLine($"[CardChoicePanel] Option: {cardChoiceOption.Description}, EffectType={cardChoiceOption.EffectType}, Has Card: {cardChoiceOption.Card != null}, Card Name: {cardChoiceOption.Card?.Name}");
		}
	}

	private void ShowPreview(CardDto? card)
	{
		if (card != null && !string.IsNullOrEmpty(card.ImageUrl))
		{
			hoveredCard = card;
		}
	}

	private void ShowPreview(string name, string? imageUrl)
	{
		if (!string.IsNullOrEmpty(imageUrl))
		{
			hoveredCard = new CardDto
			{
				Name = name,
				ImageUrl = imageUrl
			};
		}
	}

	private void HidePreview()
	{
		hoveredCard = null;
	}

	private void SelectChoice(CardChoiceOptionDto option)
	{
		if (IsResourcePayment)
		{
			if (selectedResourceIds.Contains(option.ChoiceId))
			{
				selectedResourceIds.Remove(option.ChoiceId);
			}
			else
			{
				if (SelectionAlreadyCoversCost())
				{
					return;
				}
				selectedResourceIds.Add(option.ChoiceId);
			}
			selectedChoiceId = string.Join(",", selectedResourceIds);
		}
		else if (IsMultipleSelection)
		{
			if (selectedCardIds.Contains(option.ChoiceId))
			{
				selectedCardIds.Remove(option.ChoiceId);
			}
			else
			{
				selectedCardIds.Add(option.ChoiceId);
			}
			selectedChoiceId = string.Join(",", selectedCardIds);
		}
		else
		{
			selectedChoiceId = option.ChoiceId;
		}
	}

	private bool SelectionAlreadyCoversCost()
	{
		ResourceRequirementsDto resourceRequirementsDto = PendingDecision?.ResourceRequirements;
		if (resourceRequirementsDto == null || resourceRequirementsDto.Total <= 0)
		{
			return false;
		}
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		foreach (string selectedResourceId in selectedResourceIds)
		{
			switch (selectedResourceId.Contains('_') ? selectedResourceId.Substring(selectedResourceId.LastIndexOf('_') + 1) : selectedResourceId)
			{
			case "Mental":
				num++;
				break;
			case "Physical":
				num2++;
				break;
			case "Energy":
				num3++;
				break;
			case "Wild":
				num4++;
				break;
			default:
				return false;
			}
		}
		int num5 = resourceRequirementsDto.TypedShortfall(num, num2, num3);
		if (num4 - resourceRequirementsDto.Wild < num5)
		{
			return false;
		}
		return num + num2 + num3 + num4 >= resourceRequirementsDto.Total;
	}

	private async Task ConfirmChoice()
	{
		hoveredCard = null;
		if (IsRevealCards)
		{
			await OnChoiceSelected.InvokeAsync("continue");
			selectedChoiceId = null;
		}
		else if (IsResourcePayment && selectedResourceIds.Any())
		{
			string arg = string.Join(",", selectedResourceIds);
			await OnChoiceSelected.InvokeAsync(arg);
			selectedResourceIds.Clear();
			selectedChoiceId = null;
		}
		else if (IsMultipleSelection)
		{
			string arg2 = (selectedCardIds.Any() ? string.Join(",", selectedCardIds) : "none");
			await OnChoiceSelected.InvokeAsync(arg2);
			selectedCardIds.Clear();
			selectedChoiceId = null;
		}
		else if (!string.IsNullOrEmpty(selectedChoiceId) && OnChoiceSelected.HasDelegate)
		{
			await OnChoiceSelected.InvokeAsync(selectedChoiceId);
			selectedChoiceId = null;
		}
	}

	private async Task PassChoice()
	{
		hoveredCard = null;
		if (OnChoiceSelected.HasDelegate)
		{
			await OnChoiceSelected.InvokeAsync("pass");
			selectedChoiceId = null;
			selectedResourceIds.Clear();
			selectedCardIds.Clear();
		}
	}

	private async Task CancelChoice()
	{
		hoveredCard = null;
		if (OnChoiceSelected.HasDelegate)
		{
			await OnChoiceSelected.InvokeAsync("cancel");
			selectedChoiceId = null;
			selectedResourceIds.Clear();
			selectedCardIds.Clear();
		}
	}

	private async Task OnResourcePaymentConfirmed(PaymentSelection payment)
	{
		List<string> list = new List<string>();
		foreach (CardDto card in payment.Cards)
		{
			CardChoiceOptionDto cardChoiceOptionDto = PendingDecision?.CardChoiceOptions?.FirstOrDefault((CardChoiceOptionDto o) => o.ChoiceId == card.UniqueId.ToString());
			if (cardChoiceOptionDto != null)
			{
				list.Add(cardChoiceOptionDto.ChoiceId);
			}
		}
		foreach (ResourceAbilityDto ability in payment.ResourceAbilities)
		{
			CardChoiceOptionDto cardChoiceOptionDto2 = PendingDecision?.CardChoiceOptions?.FirstOrDefault((CardChoiceOptionDto o) => o.Description?.Contains(ability.SourceCardName) ?? false);
			if (cardChoiceOptionDto2 != null)
			{
				list.Add(cardChoiceOptionDto2.ChoiceId);
			}
		}
		if (list.Any())
		{
			string arg = string.Join(",", list);
			await OnChoiceSelected.InvokeAsync(arg);
		}
		ShowResourcePaymentModal = false;
	}

	private void OnResourcePaymentCancelled()
	{
		ShowResourcePaymentModal = false;
	}

	private string GetEffectIcon(string effectType)
	{
		return effectType switch
		{
			"Damage" => "&#x2694;",
			"Thwart" => "&#x1F50D;",
			"Draw" => "&#x1F0CF;",
			"Heal" => "&#x2764;",
			"Resource" => "&#x1F4B0;",
			"Ready" => "&#x21BB;",
			_ => "&#x2728;",
		};
	}

	private MarkupString GetTokenIcon(string tokenType)
	{
		return tokenType.ToLower() switch
		{
			"acceleration" => (MarkupString)"&#x26A1;",
			"energy" => (MarkupString)"&#x2728;",
			"arrow" => (MarkupString)"&#x27A1;",
			"threat" => (MarkupString)"&#x1F534;",
			"damage" => (MarkupString)"&#x1F4A5;",
			"counter" => (MarkupString)"&#x1F518;",
			"web" => (MarkupString)"&#x1F578;",
			"snoop" => (MarkupString)"&#x1F50D;",
			"charge" => (MarkupString)"&#x26A1;",
			"target" => (MarkupString)"&#x1F3AF;",
			_ => (MarkupString)"&#x25CF;",
		};
	}
}
