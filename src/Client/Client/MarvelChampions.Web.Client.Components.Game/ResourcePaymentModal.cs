using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.Game.V2;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Game;

public class ResourcePaymentModal : ComponentBase
{
	private CardDto? previewCard;

	private double previewX;

	private double previewY;

	[Parameter]
	public bool IsOpen { get; set; }

	[Parameter]
	public CardDto? CardToPlay { get; set; }

	[Parameter]
	public List<CardDto> AvailableCards { get; set; } = new List<CardDto>();

	[Parameter]
	public List<ResourceAbilityDto> ResourceAbilities { get; set; } = new List<ResourceAbilityDto>();

	[Parameter]
	public PendingDecisionDto? PendingDecision { get; set; }

	[Parameter]
	public EventCallback<PaymentSelection> OnConfirm { get; set; }

	[Parameter]
	public EventCallback OnCancel { get; set; }

	[Parameter]
	public bool PlayerIsStunned { get; set; }

	[Parameter]
	public bool PlayerIsConfused { get; set; }

	private bool ShowStunnedWarning
	{
		get
		{
			if (PlayerIsStunned)
			{
				CardDto? cardToPlay = CardToPlay;
				if (cardToPlay == null)
				{
					return false;
				}
				return cardToPlay.Keywords?.Contains("Attack") == true;
			}
			return false;
		}
	}

	private bool ShowConfusedWarning
	{
		get
		{
			if (PlayerIsConfused)
			{
				CardDto? cardToPlay = CardToPlay;
				if (cardToPlay == null)
				{
					return false;
				}
				return cardToPlay.Keywords?.Contains("Thwart") == true;
			}
			return false;
		}
	}

	private List<CardDto> SelectedCards { get; set; } = new List<CardDto>();

	private List<ResourceAbilityDto> SelectedAbilities { get; set; } = new List<ResourceAbilityDto>();

	private HashSet<string> DoubledSymbols
	{
		get
		{
			if (CardToPlay?.DoubleResourcesWhenPaying == null)
			{
				return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			}
			return new HashSet<string>(CardToPlay.DoubleResourcesWhenPaying, StringComparer.OrdinalIgnoreCase);
		}
	}

	private bool HasDoubling => DoubledSymbols.Count > 0;

	private int TotalResourcesSelected
	{
		get
		{
			int num = 0;
			foreach (CardDto card in SelectedCards)
			{
				if (PendingDecision?.CardChoiceOptions != null)
				{
					CardChoiceOptionDto cardChoiceOptionDto = PendingDecision.CardChoiceOptions.FirstOrDefault((CardChoiceOptionDto o) => o.ChoiceId == card.UniqueId.ToString());
					if (cardChoiceOptionDto != null && cardChoiceOptionDto.Amount.HasValue)
					{
						num += cardChoiceOptionDto.Amount.Value;
						continue;
					}
				}
				num = ((!ForOtherBonusApplies(card)) ? (num + card.Resources.Sum((CardResourceDto r) => DoubledCount(r.Symbol, r.Amount))) : (num + card.OtherAmount));
			}
			return num + SelectedAbilities.Sum((ResourceAbilityDto a) => DoubledCount(a.ResourceType, a.Amount));
		}
	}

	private int BaseResourcesSelected => TotalResourcesSelected - SelectedAbilities.Where((ResourceAbilityDto a) => a.OverpayOnly).Sum((ResourceAbilityDto a) => a.Amount);

	private bool CanPay
	{
		get
		{
			if (CardToPlay != null)
			{
				if (!(BaseResourcesSelected >= CardToPlay.Cost) && !HasPaymentGeneratingResourceCard)
				{
					return CardToPlay.VariableCost;
				}
				return true;
			}
			return false;
		}
	}

	private bool IsOverpayCard => CardToPlay?.CanOverpay ?? false;

	private bool HasPaymentGeneratingResourceCard => SelectedCards.Any((CardDto c) =>
	{
		string name = c.Name;
		return (name == "Energy Siphon" || name == "Mystical Strength") ? true : false;
	});

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (IsOpen)
		{
			__builder.OpenElement(0, "div");
			__builder.AddAttribute(1, "class", "payment-modal-overlay");
			__builder.OpenElement(2, "div");
			__builder.AddAttribute(3, "class", "payment-modal bg-dark border border-info rounded p-4");
			__builder.OpenElement(4, "h4");
			__builder.AddAttribute(5, "class", "text-info mb-3");
			__builder.AddContent(6, "Pay for ");
			__builder.AddContent(7, CardToPlay?.Name);
			__builder.CloseElement();
			if (ShowStunnedWarning)
			{
				__builder.AddMarkupContent(8, "<div class=\"alert alert-danger d-flex align-items-center py-2 mb-3\" role=\"alert\"><span class=\"me-2\" style=\"font-size: 1.5rem;\">⚠\ufe0f</span>\n                    <div><strong>You are STUNNED!</strong> This Attack card will remove your Stunned status but deal no damage.\n                    </div></div>");
			}
			if (ShowConfusedWarning)
			{
				__builder.AddMarkupContent(9, "<div class=\"alert alert-warning d-flex align-items-center py-2 mb-3\" role=\"alert\"><span class=\"me-2\" style=\"font-size: 1.5rem;\">⚠\ufe0f</span>\n                    <div><strong>You are CONFUSED!</strong> This Thwart card will remove your Confused status but remove no threat.\n                    </div></div>");
			}
			__builder.OpenElement(10, "div");
			__builder.AddAttribute(11, "class", "cost-info mb-3");
			__builder.OpenElement(12, "span");
			__builder.AddAttribute(13, "class", "badge bg-secondary fs-6");
			__builder.AddContent(14, "Cost: ");
			__builder.AddContent(15, CardToPlay?.Cost);
			__builder.CloseElement();
			__builder.AddMarkupContent(16, "\n                ");
			__builder.OpenElement(17, "span");
			__builder.AddAttribute(18, "class", "ms-2 text-muted");
			__builder.AddContent(19, "Resources selected: ");
			__builder.AddContent(20, TotalResourcesSelected);
			__builder.CloseElement();
			CardDto? cardToPlay = CardToPlay;
			if (cardToPlay != null && cardToPlay.VariableCost)
			{
				__builder.AddMarkupContent(21, "<span class=\"ms-2 badge bg-info\">X cost — pay any amount</span>");
			}
			if (IsOverpayCard)
			{
				__builder.AddMarkupContent(22, "<span class=\"ms-2 badge bg-info\">Overpay with Energy for bonus effect</span>");
			}
			if (HasDoubling)
			{
				__builder.OpenElement(23, "span");
				__builder.AddAttribute(24, "class", "ms-2 badge bg-success");
				__builder.AddAttribute(25, "title", "This card declares that the listed resource symbol(s) count double when paying for it.");
				__builder.AddContent(26, string.Join("/", DoubledSymbols));
				__builder.AddMarkupContent(27, " counts double for this card\n                    ");
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(28, "\n\n            ");
			__builder.OpenElement(29, "p");
			__builder.AddAttribute(30, "class", "text-muted mb-3");
			__builder.AddContent(31, IsOverpayCard ? "Select cards to pay the cost. Spend extra Energy resources for bonus effects:" : "Select cards or use resource abilities to pay the cost:");
			__builder.CloseElement();
			if (GetAllAbilities().Any())
			{
				__builder.OpenElement(32, "div");
				__builder.AddAttribute(33, "class", "resource-abilities-section mb-3");
				__builder.AddMarkupContent(34, "<h6 class=\"text-info mb-2\">Resource Abilities</h6>\n                    ");
				__builder.OpenElement(35, "div");
				__builder.AddAttribute(36, "class", "ability-cards d-flex flex-wrap gap-2");
				foreach (ResourceAbilityDto ability in GetAllAbilities())
				{
					bool flag = SelectedAbilities.Contains(ability);
					bool isEligible = IsAbilityEligible(ability);
					string abilityUnavailableReason = GetAbilityUnavailableReason(ability);
					__builder.OpenElement(37, "div");
					__builder.AddAttribute(38, "class", "ability-card " + (flag ? "selected" : "") + " " + ((!isEligible) ? "unavailable" : ""));
					__builder.AddAttribute(39, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						if (isEligible)
						{
							ToggleAbility(ability);
						}
					}));
					__builder.AddAttribute(40, "title", isEligible ? "" : abilityUnavailableReason);
					if (!string.IsNullOrEmpty(ability.ImageUrl))
					{
						__builder.OpenElement(41, "img");
						__builder.AddAttribute(42, "src", ability.ImageUrl);
						__builder.AddAttribute(43, "alt", ability.SourceCardName);
						__builder.AddAttribute(44, "class", "ability-card-image");
						__builder.AddAttribute(45, "onerror", "this.style.display='none'; this.nextElementSibling.style.display='block';");
						__builder.CloseElement();
						__builder.AddMarkupContent(46, "\n                                    ");
						__builder.OpenElement(47, "div");
						__builder.AddAttribute(48, "class", "ability-card-fallback");
						__builder.AddAttribute(49, "style", "display: none;");
						__builder.OpenElement(50, "div");
						__builder.AddAttribute(51, "class", "card-name");
						__builder.AddContent(52, ability.SourceCardName);
						__builder.CloseElement();
						__builder.CloseElement();
					}
					else
					{
						__builder.OpenElement(53, "div");
						__builder.AddAttribute(54, "class", "ability-card-fallback");
						__builder.OpenElement(55, "div");
						__builder.AddAttribute(56, "class", "card-name");
						__builder.AddContent(57, ability.SourceCardName);
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.OpenElement(58, "div");
					__builder.AddAttribute(59, "class", "ability-info");
					__builder.OpenElement(60, "span");
					__builder.AddAttribute(61, "class", "badge " + GetResourceBadgeClass(ability.ResourceType));
					__builder.AddContent(62, ability.Amount);
					__builder.AddContent(63, " ");
					__builder.AddContent(64, ability.ResourceType);
					__builder.CloseElement();
					__builder.AddMarkupContent(65, "\n                                    ");
					__builder.OpenElement(66, "small");
					__builder.AddAttribute(67, "class", "d-block text-muted");
					__builder.AddContent(68, ability.SourceCardType);
					__builder.CloseElement();
					if (ability.UsesRemaining.HasValue)
					{
						__builder.OpenElement(69, "span");
						__builder.AddAttribute(70, "class", "badge bg-info mt-1");
						__builder.AddContent(71, ability.UsesRemaining);
						__builder.AddContent(72, " uses");
						__builder.CloseElement();
					}
					__builder.CloseElement();
					if (flag)
					{
						__builder.AddMarkupContent(73, "<div class=\"selected-indicator\"><span class=\"badge bg-success\">Selected</span></div>");
					}
					if (!isEligible)
					{
						__builder.OpenElement(74, "div");
						__builder.AddAttribute(75, "class", "unavailable-overlay");
						__builder.OpenElement(76, "span");
						__builder.AddAttribute(77, "class", "unavailable-reason");
						__builder.AddContent(78, abilityUnavailableReason);
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.AddMarkupContent(79, "<h6 class=\"text-light mb-2\">Hand Cards</h6>\n            ");
			__builder.OpenElement(80, "div");
			__builder.AddAttribute(81, "class", "hand-cards-payment d-flex flex-wrap gap-2 mb-3");
			__builder.AddAttribute(82, "style", "max-height: 300px; overflow-y: auto;");
			foreach (CardDto card in AvailableCards.Where((CardDto c) =>
			{
				Guid uniqueId = c.UniqueId;
				Guid? guid = CardToPlay?.UniqueId;
				return uniqueId != guid && !c.IsPhantom;
			}))
			{
				bool flag2 = SelectedCards.Contains(card);
				bool flag3 = ForOtherBonusApplies(card);
				int num = 0;
				CardChoiceOptionDto cardChoiceOptionDto = PendingDecision?.CardChoiceOptions?.FirstOrDefault((CardChoiceOptionDto o) => o.ChoiceId == card.UniqueId.ToString());
				if (cardChoiceOptionDto == null || !cardChoiceOptionDto.Amount.HasValue)
				{
					num = (flag3 ? card.OtherAmount : card.Resources.Sum((CardResourceDto r) => r.Amount));
				}
				else
				{
					num = cardChoiceOptionDto.Amount.Value;
				}
				List<string> resourceSymbols = GetResourceSymbols(card);
				__builder.OpenElement(83, "div");
				__builder.AddAttribute(84, "class", "payment-card " + (flag2 ? "selected" : ""));
				__builder.AddAttribute(85, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					ToggleCard(card);
				}));
				__builder.AddAttribute(86, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) =>
				{
					ShowPaymentPreview(card, e);
				}));
				__builder.AddAttribute(87, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)HidePaymentPreview));
				__builder.AddAttribute(88, "onfocusin", EventCallback.Factory.Create(this, (FocusEventArgs e) =>
				{
					ShowPaymentPreview(card, null);
				}));
				__builder.AddAttribute(89, "onfocusout", EventCallback.Factory.Create<FocusEventArgs>((object)this, (Action)HidePaymentPreview));
				__builder.AddAttribute(90, "tabindex", "0");
				__builder.AddAttribute(91, "title", card.Name);
				if (!string.IsNullOrEmpty(card.ImageUrl))
				{
					__builder.OpenElement(92, "img");
					__builder.AddAttribute(93, "src", card.ImageUrl);
					__builder.AddAttribute(94, "alt", card.Name);
					__builder.AddAttribute(95, "class", "payment-card-image");
					__builder.AddAttribute(96, "onerror", "this.style.display='none'; this.nextElementSibling.style.display='block';");
					__builder.CloseElement();
					__builder.AddMarkupContent(97, "\n                            ");
					__builder.OpenElement(98, "div");
					__builder.AddAttribute(99, "class", "payment-card-fallback");
					__builder.AddAttribute(100, "style", "display: none;");
					__builder.OpenElement(101, "div");
					__builder.AddAttribute(102, "class", "card-name");
					__builder.AddContent(103, card.Name);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(104, "div");
					__builder.AddAttribute(105, "class", "payment-card-fallback");
					__builder.OpenElement(106, "div");
					__builder.AddAttribute(107, "class", "card-name");
					__builder.AddContent(108, card.Name);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.OpenElement(109, "div");
				__builder.AddAttribute(110, "class", "resource-badges");
				if (flag3)
				{
					__builder.OpenElement(111, "span");
					__builder.AddAttribute(112, "class", "badge bg-warning text-dark");
					__builder.AddContent(113, num);
					__builder.AddContent(114, " ");
					__builder.AddContent(115, card.ForOther);
					__builder.CloseElement();
					__builder.AddMarkupContent(116, "\n                                ");
					__builder.AddMarkupContent(117, "<small class=\"text-success d-block\">Bonus!</small>");
				}
				else if (cardChoiceOptionDto != null && num > 0)
				{
					__builder.OpenElement(118, "span");
					__builder.AddAttribute(119, "class", "badge bg-primary");
					__builder.AddContent(120, num);
					__builder.AddContent(121, " Energy");
					__builder.CloseElement();
				}
				else
				{
					foreach (string item in resourceSymbols)
					{
						__builder.OpenElement(122, "span");
						__builder.AddAttribute(123, "class", "badge " + GetResourceBadgeClass(item));
						__builder.AddContent(124, item);
						__builder.CloseElement();
					}
				}
				__builder.CloseElement();
				if (card.Tokens != null && card.Tokens.Any((TokenDto t) => t.Count > 0))
				{
					__builder.OpenElement(125, "div");
					__builder.AddAttribute(126, "class", "token-badges");
					foreach (TokenDto item2 in card.Tokens.Where((TokenDto t) => t.Count > 0))
					{
						__builder.OpenElement(127, "span");
						__builder.AddAttribute(128, "class", "badge token-badge token-" + item2.Type.ToLower());
						__builder.AddAttribute(129, "title", item2.Type);
						__builder.AddContent(130, GetTokenIcon(item2.Type));
						__builder.AddContent(131, " ");
						__builder.AddContent(132, item2.Count);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				if (flag2)
				{
					__builder.OpenElement(133, "div");
					__builder.AddAttribute(134, "class", "selected-indicator");
					__builder.OpenElement(135, "span");
					__builder.AddAttribute(136, "class", "badge bg-success");
					__builder.AddAttribute(137, "title", "Discarded " + Ordinal(SelectedCards.IndexOf(card) + 1) + "; the last one ends up on top of your discard pile");
					__builder.AddContent(138, SelectedCards.IndexOf(card) + 1);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			if (SelectedCards.Count > 1)
			{
				__builder.OpenElement(139, "div");
				__builder.AddAttribute(140, "class", "discard-order-hint text-secondary small mb-2");
				if (string.Equals(CardToPlay?.Type, "Event", StringComparison.OrdinalIgnoreCase))
				{
					__builder.AddMarkupContent(141, "\n                            Discarded in the order you select them, then\n                            ");
					__builder.OpenElement(142, "strong");
					__builder.AddContent(143, CardToPlay?.Name);
					__builder.CloseElement();
					__builder.AddMarkupContent(144, " lands on top once it resolves.\n                        ");
				}
				else
				{
					__builder.AddMarkupContent(145, "\n                            Discarded in the order you select them &mdash;\n                            ");
					__builder.OpenElement(146, "strong");
					__builder.AddContent(147, SelectedCards.Last().Name);
					__builder.CloseElement();
					__builder.AddMarkupContent(148, " ends up on top of your discard pile.\n                        ");
				}
				__builder.CloseElement();
			}
			if (CanPay)
			{
				__builder.OpenElement(149, "div");
				__builder.AddAttribute(150, "class", "alert alert-success py-2 mb-3");
				if (IsOverpayCard && TotalResourcesSelected > CardToPlay?.Cost)
				{
					__builder.OpenElement(151, "span");
					__builder.AddContent(152, "Overpaying with ");
					__builder.AddContent(153, TotalResourcesSelected - CardToPlay?.Cost);
					__builder.AddContent(154, " extra resource(s) for bonus effect.");
					__builder.CloseElement();
				}
				else if (IsOverpayCard)
				{
					__builder.AddMarkupContent(155, "<span>Cost met. Select additional Energy resources for bonus effect, or play now.</span>");
				}
				else
				{
					__builder.AddMarkupContent(156, "<span>You have enough resources to pay for this card.</span>");
				}
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(157, "div");
				__builder.AddAttribute(158, "class", "alert alert-warning py-2 mb-3");
				__builder.AddMarkupContent(159, "\n                    Select more cards (need ");
				__builder.AddContent(160, CardToPlay?.Cost - BaseResourcesSelected);
				__builder.AddMarkupContent(161, " more resources)\n                ");
				__builder.CloseElement();
			}
			__builder.OpenElement(162, "div");
			__builder.AddAttribute(163, "class", "d-flex justify-content-between payment-actions");
			__builder.OpenElement(164, "button");
			__builder.AddAttribute(165, "class", "btn btn-secondary");
			__builder.AddAttribute(166, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Cancel));
			__builder.AddContent(167, "Cancel");
			__builder.CloseElement();
			__builder.AddMarkupContent(168, "\n                ");
			__builder.OpenElement(169, "button");
			__builder.AddAttribute(170, "class", "btn btn-success");
			__builder.AddAttribute(171, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ConfirmPayment));
			__builder.AddAttribute(172, "disabled", !CanPay);
			__builder.AddMarkupContent(173, "\n                    Pay and Play\n                ");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.OpenComponent<GameCardPreview>(174);
		__builder.AddComponentParameter(175, "Card", RuntimeHelpers.TypeCheck(previewCard));
		__builder.AddComponentParameter(176, "IsVisible", RuntimeHelpers.TypeCheck(previewCard != null));
		__builder.AddComponentParameter(177, "PositionX", RuntimeHelpers.TypeCheck(previewX));
		__builder.AddComponentParameter(178, "PositionY", RuntimeHelpers.TypeCheck(previewY));
		__builder.CloseComponent();
		__builder.AddMarkupContent(179, "\n\n\n");
		__builder.AddMarkupContent(180, "<style>\n    .payment-modal-overlay {\n        position: fixed;\n        top: 0;\n        left: 0;\n        right: 0;\n        bottom: 0;\n        background: rgba(0, 0, 0, 0.3);\n        display: flex;\n        justify-content: flex-end;\n        align-items: stretch;\n        z-index: 1000;\n        animation: fadeIn 0.2s ease-out;\n    }\n\n    @keyframes fadeIn {\n        from { opacity: 0; }\n        to { opacity: 1; }\n    }\n\n    .payment-modal {\n        background: var(--surface-base);\n        border-left: 1px solid var(--border-default);\n        border-radius: 0;\n        box-shadow: -8px 0 24px rgba(0, 0, 0, 0.3);\n        font-family: var(--font-system);\n        width: 480px;\n        max-width: 100vw;\n        height: 100%;\n        overflow-y: auto;\n        animation: slideInRight 0.25s cubic-bezier(0.32, 0.72, 0, 1);\n    }\n\n    /* Pin Cancel / Pay-and-Play to the bottom of the scrolling modal so\n     * the buttons stay reachable on shorter screens / long card lists. */\n    .payment-modal .payment-actions {\n        position: sticky;\n        bottom: -1rem;\n        margin: 1rem -1rem -1rem;\n        padding: 0.75rem 1rem 1rem;\n        background: var(--surface-base);\n        border-top: 0.5px solid var(--border-default);\n        box-shadow: 0 -8px 16px -8px rgba(0, 0, 0, 0.4);\n        z-index: 10;\n    }\n\n    @keyframes slideInRight {\n        from { transform: translateX(100%); }\n        to { transform: translateX(0); }\n    }\n\n    .payment-card {\n        width: 100px;\n        background: var(--surface-input);\n        border: 0.5px solid var(--border-default);\n        border-radius: var(--radius-md);\n        padding: 4px;\n        cursor: pointer;\n        transition: background 0.15s ease, border-color 0.15s ease;\n        position: relative;\n    }\n\n    .payment-card:hover {\n        background: var(--surface-hover);\n        border-color: var(--border-prominent);\n    }\n\n    .payment-card.selected {\n        background: var(--surface-active);\n        border-color: var(--color-success-border);\n    }\n\n    .payment-card-image {\n        width: 100%;\n        height: 120px;\n        object-fit: contain;\n        border-radius: var(--radius-sm);\n    }\n\n    .payment-card-fallback {\n        height: 120px;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        text-align: center;\n        background: var(--surface-input);\n        border-radius: var(--radius-sm);\n        padding: 4px;\n    }\n\n    .payment-card-fallback .card-name {\n        font-size: 0.75rem;\n        font-weight: 600;\n        word-wrap: break-word;\n    }\n\n    .resource-badges {\n        display: flex;\n        flex-wrap: wrap;\n        gap: 2px;\n        justify-content: center;\n        margin-top: 4px;\n    }\n\n    .resource-badges .badge {\n        font-size: 0.6rem;\n        padding: 2px 4px;\n    }\n\n    .token-badges {\n        display: flex;\n        flex-wrap: wrap;\n        gap: 2px;\n        justify-content: center;\n        margin-top: 2px;\n    }\n\n    .token-badge {\n        font-size: 0.55rem;\n        padding: 1px 4px;\n    }\n\n    .token-badge.token-growth {\n        background: rgba(34, 139, 34, 0.9) !important;\n    }\n\n    .token-badge.token-arrow {\n        background: rgba(139, 69, 19, 0.9) !important;\n    }\n\n    .token-badge.token-web {\n        background: rgba(169, 169, 169, 0.9) !important;\n    }\n\n    .token-badge.token-charge {\n        background: rgba(255, 215, 0, 0.9) !important;\n        color: #000 !important;\n    }\n\n    .token-badge.token-energy {\n        background: rgba(255, 165, 0, 0.9) !important;\n        color: #000 !important;\n    }\n\n    .selected-indicator {\n        position: absolute;\n        top: 50%;\n        left: 50%;\n        transform: translate(-50%, -50%);\n    }\n\n    .ability-card {\n        width: 100px;\n        background: var(--surface-input);\n        border: 0.5px solid var(--border-default);\n        border-radius: var(--radius-md);\n        padding: 4px;\n        cursor: pointer;\n        transition: background 0.15s ease, border-color 0.15s ease;\n        position: relative;\n        text-align: center;\n    }\n\n    .ability-card:hover {\n        background: var(--surface-hover);\n        border-color: var(--border-prominent);\n    }\n\n    .ability-card.selected {\n        background: var(--surface-active);\n        border-color: var(--color-success-border);\n    }\n\n    .ability-card.unavailable {\n        opacity: 0.5;\n        filter: grayscale(70%);\n        cursor: not-allowed;\n        position: relative;\n    }\n\n    .ability-card.unavailable:hover {\n        background: var(--surface-input);\n        border-color: var(--border-default);\n    }\n\n    .unavailable-overlay {\n        position: absolute;\n        top: 0;\n        left: 0;\n        right: 0;\n        bottom: 0;\n        background: rgba(0, 0, 0, 0.6);\n        border-radius: var(--radius-md);\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        padding: 4px;\n    }\n\n    .unavailable-reason {\n        font-size: 0.65rem;\n        color: var(--color-warning);\n        text-align: center;\n        font-weight: 600;\n    }\n\n    .ability-card-image {\n        width: 100%;\n        height: 80px;\n        object-fit: contain;\n        border-radius: var(--radius-sm);\n    }\n\n    .ability-card-fallback {\n        height: 80px;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        text-align: center;\n        background: var(--surface-input);\n        border-radius: var(--radius-sm);\n        padding: 4px;\n    }\n\n    .ability-info {\n        margin-top: 4px;\n    }\n\n    @keyframes panelIn {\n        from {\n            opacity: 0;\n            transform: translateY(12px) scale(0.98);\n        }\n        to {\n            opacity: 1;\n            transform: none;\n        }\n    }\n</style>");
	}

	private void ShowPaymentPreview(CardDto card, MouseEventArgs? e)
	{
		previewCard = card;
		if (e != null)
		{
			previewX = e.ClientX;
			previewY = e.ClientY;
		}
	}

	private void HidePaymentPreview()
	{
		previewCard = null;
	}

	private int DoubledCount(string symbol, int amount)
	{
		if (!DoubledSymbols.Contains(symbol))
		{
			return amount;
		}
		return amount * 2;
	}

	private bool ForOtherBonusApplies(CardDto card)
	{
		if (!string.IsNullOrEmpty(card.ForOther) && card.OtherAmount > 0 && CardToPlay != null)
		{
			return ResourceValue.Matches(CardToPlay, card.ForOther);
		}
		return false;
	}

	private void ToggleCard(CardDto card)
	{
		if (SelectedCards.Contains(card))
		{
			SelectedCards.Remove(card);
		}
		else
		{
			SelectedCards.Add(card);
		}
	}

	private static string Ordinal(int n)
	{
		int num = n % 100;
		if (num >= 11 && num <= 13)
		{
			return $"{n}th";
		}
		return (n % 10) switch
		{
			1 => $"{n}st",
			2 => $"{n}nd",
			3 => $"{n}rd",
			_ => $"{n}th",
		};
	}

	private void ToggleAbility(ResourceAbilityDto ability)
	{
		if (SelectedAbilities.Contains(ability))
		{
			SelectedAbilities.Remove(ability);
		}
		else
		{
			SelectedAbilities.Add(ability);
		}
	}

	private List<string> GetResourceSymbols(CardDto card)
	{
		List<string> list = new List<string>();
		foreach (CardResourceDto resource in card.Resources)
		{
			for (int i = 0; i < resource.Amount; i++)
			{
				list.Add(resource.Symbol);
			}
		}
		return list;
	}

	private List<ResourceAbilityDto> GetAllAbilities()
	{
		return ResourceAbilities.Where((ResourceAbilityDto a) => !a.OverpayOnly || IsOverpayCard).ToList();
	}

	private bool IsAbilityEligible(ResourceAbilityDto ability)
	{
		if (!ability.Available)
		{
			return false;
		}
		if (CardToPlay == null)
		{
			return true;
		}
		if (!string.IsNullOrEmpty(ability.RequiredCardType) && !CardToPlay.Type.Equals(ability.RequiredCardType, StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		if (!string.IsNullOrEmpty(ability.RequiredKeyword) && (CardToPlay.Keywords == null || !CardToPlay.Keywords.Contains(ability.RequiredKeyword, StringComparer.OrdinalIgnoreCase)))
		{
			return false;
		}
		if (ability.RequiresIdentitySpecific && !string.IsNullOrEmpty(CardToPlay.Aspect))
		{
			return false;
		}
		if (ability.RequiresAspectCard && (string.IsNullOrEmpty(CardToPlay.Aspect) || !(CardToPlay.Aspect != "Basic")))
		{
			return false;
		}
		return true;
	}

	private string? GetAbilityUnavailableReason(ResourceAbilityDto ability)
	{
		if (!string.IsNullOrEmpty(ability.UnavailableReason))
		{
			return ability.UnavailableReason;
		}
		if (CardToPlay != null)
		{
			if (!string.IsNullOrEmpty(ability.RequiredCardType) && !CardToPlay.Type.Equals(ability.RequiredCardType, StringComparison.OrdinalIgnoreCase))
			{
				return ability.RequiredCardType + "s only";
			}
			if (!string.IsNullOrEmpty(ability.RequiredKeyword) && (CardToPlay.Keywords == null || !CardToPlay.Keywords.Contains(ability.RequiredKeyword, StringComparer.OrdinalIgnoreCase)))
			{
				return "Requires " + ability.RequiredKeyword + " keyword";
			}
		}
		if (ability.IsExhausted)
		{
			return "Exhausted";
		}
		if (ability.RequiresAspectCard)
		{
			if (CardToPlay != null)
			{
				if (string.IsNullOrEmpty(CardToPlay.Aspect) || !(CardToPlay.Aspect != "Basic"))
				{
					return "Aspect cards only";
				}
				return null;
			}
			return null;
		}
		return "Not available";
	}

	private string GetResourceBadgeClass(string symbol)
	{
		return symbol switch
		{
			"Physical" => "bg-danger",
			"Mental" => "bg-primary",
			"Energy" => "bg-warning text-dark",
			"Wild" => "bg-success",
			_ => "bg-secondary",
		};
	}

	private string GetTokenIcon(string tokenType)
	{
		return tokenType?.ToLower() switch
		{
			"growth" => "\ud83c\udf31",
			"arrow" => "\ud83c\udff9",
			"web" => "\ud83d\udd78\ufe0f",
			"charge" => "⚡",
			"energy" => "\ud83d\udcab",
			"preparation" => "\ud83d\udccb",
			"snoop" => "\ud83d\udd0d",
			"psi-energy" => "\ud83e\udde0",
			"technique" => "\ud83e\udd4b",
			_ => "●",
		};
	}

	private async Task ConfirmPayment()
	{
		if (OnConfirm.HasDelegate && CanPay)
		{
			PaymentSelection arg = new PaymentSelection
			{
				Cards = SelectedCards.ToList(),
				ResourceAbilities = SelectedAbilities.ToList()
			};
			await OnConfirm.InvokeAsync(arg);
			SelectedCards = new List<CardDto>();
			SelectedAbilities = new List<ResourceAbilityDto>();
		}
	}

	private async Task Cancel()
	{
		SelectedCards = new List<CardDto>();
		SelectedAbilities = new List<ResourceAbilityDto>();
		if (OnCancel.HasDelegate)
		{
			await OnCancel.InvokeAsync();
		}
	}

	public void Reset()
	{
		SelectedCards = new List<CardDto>();
		SelectedAbilities = new List<ResourceAbilityDto>();
	}
}
