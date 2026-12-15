using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Game;

public class InterruptSelectionPanel : ComponentBase
{
	private string? selectedInterruptId;

	private string? selectedInterruptName;

	private Guid? selectedInterruptSourceCardUniqueId;

	private int requiredCost;

	private bool showResourceSelection;

	private List<string> selectedResourceCards = new List<string>();

	private List<ResourceAbilityDto> selectedResourceAbilities = new List<ResourceAbilityDto>();

	private string? hoveredCardImageUrl;

	private string? hoveredCardName;

	[Parameter]
	public PendingDecisionDto? PendingDecision { get; set; }

	[Parameter]
	public List<CardDto>? AvailableCards { get; set; }

	[Parameter]
	public List<ResourceAbilityDto>? ResourceAbilities { get; set; }

	[Parameter]
	public EventCallback<InterruptDecision> OnInterruptSelected { get; set; }

	private int TotalResourcesSelected => selectedResourceCards.Sum((string cardId) => GetCardResourceCount(cardId)) + selectedResourceAbilities.Sum((ResourceAbilityDto a) => a.Amount);

	private string? SelectedInterruptAspect => PendingDecision?.InterruptOptions?.FirstOrDefault((InterruptOptionDto o) => o.InterruptId == selectedInterruptId)?.Aspect;

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (PendingDecision != null && PendingDecision.DecisionType == "InterruptSelection")
		{
			__builder.OpenElement(0, "div");
			__builder.AddAttribute(1, "class", "interrupt-overlay");
			if (!string.IsNullOrEmpty(hoveredCardImageUrl))
			{
				__builder.OpenElement(2, "div");
				__builder.AddAttribute(3, "class", "card-preview-overlay");
				__builder.OpenElement(4, "img");
				__builder.AddAttribute(5, "src", hoveredCardImageUrl);
				__builder.AddAttribute(6, "alt", hoveredCardName);
				__builder.AddAttribute(7, "class", "preview-image");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.OpenElement(8, "div");
			__builder.AddAttribute(9, "class", "interrupt-panel bg-dark border border-info rounded p-4");
			__builder.OpenElement(10, "div");
			__builder.AddAttribute(11, "class", "interrupt-header text-center mb-4");
			__builder.AddMarkupContent(12, "<h3 class=\"text-info mb-2\"><span class=\"interrupt-icon\">&#x26A1;</span> INTERRUPT WINDOW\n                </h3>\n                ");
			__builder.OpenElement(13, "div");
			__builder.AddAttribute(14, "class", "trigger-info");
			__builder.AddMarkupContent(15, "<span class=\"text-muted\">Trigger:</span>\n                    ");
			__builder.OpenElement(16, "span");
			__builder.AddAttribute(17, "class", "trigger-description text-warning fs-5");
			__builder.AddContent(18, PendingDecision.TriggerDescription);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			if (PendingDecision.TriggerSourceCard != null)
			{
				__builder.OpenElement(19, "div");
				__builder.AddAttribute(20, "class", "trigger-source-card text-center mb-4");
				__builder.OpenElement(21, "div");
				__builder.AddAttribute(22, "class", "source-card-display hoverable-trigger-card");
				__builder.AddAttribute(23, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					ShowCardPreview(PendingDecision.TriggerSourceCard.ImageUrl, PendingDecision.TriggerSourceCard.Name);
				}));
				__builder.AddAttribute(24, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)HideCardPreview));
				if (!string.IsNullOrEmpty(PendingDecision.TriggerSourceCard.ImageUrl))
				{
					__builder.OpenElement(25, "img");
					__builder.AddAttribute(26, "src", PendingDecision.TriggerSourceCard.ImageUrl);
					__builder.AddAttribute(27, "alt", PendingDecision.TriggerSourceCard.Name);
					__builder.AddAttribute(28, "class", "source-card-image");
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(29, "div");
					__builder.AddAttribute(30, "class", "source-card-placeholder");
					__builder.OpenElement(31, "span");
					__builder.AddContent(32, PendingDecision.TriggerSourceCard.Name);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (PendingDecision.TriggerTargetCard != null)
			{
				__builder.OpenElement(33, "div");
				__builder.AddAttribute(34, "class", "trigger-target-card text-center mb-4");
				__builder.AddMarkupContent(35, "<h5 class=\"text-light mb-2\">Boost Card:</h5>\n                    ");
				__builder.OpenElement(36, "div");
				__builder.AddAttribute(37, "class", "target-card-display hoverable-trigger-card");
				__builder.AddAttribute(38, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					ShowCardPreview(PendingDecision.TriggerTargetCard.ImageUrl, PendingDecision.TriggerTargetCard.Name);
				}));
				__builder.AddAttribute(39, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)HideCardPreview));
				if (!string.IsNullOrEmpty(PendingDecision.TriggerTargetCard.ImageUrl))
				{
					__builder.OpenElement(40, "img");
					__builder.AddAttribute(41, "src", PendingDecision.TriggerTargetCard.ImageUrl);
					__builder.AddAttribute(42, "alt", PendingDecision.TriggerTargetCard.Name);
					__builder.AddAttribute(43, "class", "target-card-image");
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(44, "div");
					__builder.AddAttribute(45, "class", "target-card-placeholder");
					__builder.OpenElement(46, "span");
					__builder.AddContent(47, PendingDecision.TriggerTargetCard.Name);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.OpenElement(48, "div");
				__builder.AddAttribute(49, "class", "target-card-info");
				__builder.OpenElement(50, "span");
				__builder.AddAttribute(51, "class", "target-card-name");
				__builder.AddContent(52, PendingDecision.TriggerTargetCard.Name);
				__builder.CloseElement();
				if (PendingDecision.TriggerTargetCard.BoostIcons.HasValue)
				{
					__builder.OpenElement(53, "span");
					__builder.AddAttribute(54, "class", "boost-icons-badge");
					__builder.AddContent(55, new string('★', PendingDecision.TriggerTargetCard.BoostIcons.Value));
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (!showResourceSelection)
			{
				__builder.OpenElement(56, "div");
				__builder.AddAttribute(57, "class", "interrupt-options");
				__builder.AddMarkupContent(58, "<h5 class=\"text-light mb-3\">Available Interrupts:</h5>");
				if (PendingDecision.InterruptOptions != null && PendingDecision.InterruptOptions.Count > 0)
				{
					__builder.OpenElement(59, "div");
					__builder.AddAttribute(60, "class", "options-grid");
					foreach (InterruptOptionDto option in PendingDecision.InterruptOptions)
					{
						__builder.OpenElement(61, "div");
						__builder.AddAttribute(62, "class", "interrupt-option " + ((selectedInterruptId == option.InterruptId) ? "selected" : ""));
						__builder.AddAttribute(63, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							SelectInterrupt(option);
						}));
						__builder.AddAttribute(64, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							ShowCardPreview(option.ImageUrl, option.SourceCardName);
						}));
						__builder.AddAttribute(65, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)HideCardPreview));
						if (!string.IsNullOrEmpty(option.ImageUrl))
						{
							__builder.OpenElement(66, "img");
							__builder.AddAttribute(67, "src", option.ImageUrl);
							__builder.AddAttribute(68, "alt", option.SourceCardName);
							__builder.AddAttribute(69, "class", "interrupt-image");
							__builder.AddAttribute(70, "onerror", "this.style.display=\\'none\\';");
							__builder.CloseElement();
						}
						__builder.OpenElement(71, "div");
						__builder.AddAttribute(72, "class", "interrupt-info");
						__builder.OpenElement(73, "span");
						__builder.AddAttribute(74, "class", "interrupt-name");
						__builder.AddContent(75, option.SourceCardName);
						__builder.CloseElement();
						__builder.AddMarkupContent(76, "\n                                        ");
						__builder.OpenElement(77, "span");
						__builder.AddAttribute(78, "class", "interrupt-location badge " + GetLocationBadgeClass(option.SourceLocation));
						__builder.AddContent(79, option.SourceLocation);
						__builder.CloseElement();
						__builder.CloseElement();
						if (!string.IsNullOrEmpty(option.AbilityText))
						{
							__builder.OpenElement(80, "div");
							__builder.AddAttribute(81, "class", "ability-text");
							__builder.OpenElement(82, "small");
							__builder.AddAttribute(83, "class", "text-muted");
							__builder.AddContent(84, option.AbilityText);
							__builder.CloseElement();
							__builder.CloseElement();
						}
						__builder.OpenElement(85, "div");
						__builder.AddAttribute(86, "class", "interrupt-cost");
						if (option.IsFree)
						{
							__builder.AddMarkupContent(87, "<span class=\"badge bg-success\">FREE</span>");
						}
						else if (option.Cost.HasValue && option.Cost > 0)
						{
							__builder.OpenElement(88, "span");
							__builder.AddAttribute(89, "class", "cost-value");
							__builder.AddContent(90, "Cost: ");
							__builder.AddContent(91, option.Cost);
							__builder.CloseElement();
						}
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				else
				{
					__builder.AddMarkupContent(92, "<p class=\"text-muted text-center\">No interrupts available</p>");
				}
				__builder.CloseElement();
				__builder.OpenElement(93, "div");
				__builder.AddAttribute(94, "class", "action-section mt-auto pt-3 d-flex justify-content-center gap-3");
				__builder.AddAttribute(95, "style", "position: sticky; bottom: 0; background: var(--surface-base); padding-bottom: 16px; z-index: 1;");
				__builder.OpenElement(96, "button");
				__builder.AddAttribute(97, "class", "btn btn-lg btn-secondary px-4");
				__builder.AddAttribute(98, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)SkipInterrupt));
				__builder.AddMarkupContent(99, "\n                        Skip\n                    ");
				__builder.CloseElement();
				__builder.AddMarkupContent(100, "\n\n                    ");
				__builder.OpenElement(101, "button");
				__builder.AddAttribute(102, "class", "btn btn-lg btn-info px-4");
				__builder.AddAttribute(103, "disabled", string.IsNullOrEmpty(selectedInterruptId));
				__builder.AddAttribute(104, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ProceedWithInterrupt));
				if (string.IsNullOrEmpty(selectedInterruptId))
				{
					__builder.AddMarkupContent(105, "<span>Select an Interrupt</span>");
				}
				else
				{
					__builder.AddMarkupContent(106, "<span>Use Interrupt</span>");
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(107, "div");
				__builder.AddAttribute(108, "class", "resource-selection");
				__builder.OpenElement(109, "h5");
				__builder.AddAttribute(110, "class", "text-light mb-3");
				__builder.AddMarkupContent(111, "\n                        Select ");
				__builder.AddContent(112, requiredCost);
				__builder.AddContent(113, " resource(s) to pay for ");
				__builder.AddContent(114, selectedInterruptName);
				__builder.AddMarkupContent(115, ":\n                    ");
				__builder.CloseElement();
				__builder.AddMarkupContent(116, "\n                    ");
				__builder.OpenElement(117, "div");
				__builder.AddAttribute(118, "class", "selected-count mb-3");
				__builder.OpenElement(119, "span");
				__builder.AddAttribute(120, "class", "badge " + ((TotalResourcesSelected >= requiredCost) ? "bg-success" : "bg-warning"));
				__builder.AddContent(121, TotalResourcesSelected);
				__builder.AddContent(122, " / ");
				__builder.AddContent(123, requiredCost);
				__builder.AddMarkupContent(124, " selected\n                        ");
				__builder.CloseElement();
				__builder.CloseElement();
				if (ResourceAbilities != null && ResourceAbilities.Any((ResourceAbilityDto a) => a.Available))
				{
					__builder.AddMarkupContent(125, "<h6 class=\"text-info mb-2\">Resource Abilities</h6>\n                        ");
					__builder.OpenElement(126, "div");
					__builder.AddAttribute(127, "class", "resource-abilities-grid mb-3");
					foreach (ResourceAbilityDto ability in ResourceAbilities.Where((ResourceAbilityDto a) => a.Available))
					{
						bool flag = selectedResourceAbilities.Contains(ability);
						__builder.OpenElement(128, "div");
						__builder.AddAttribute(129, "class", "resource-ability " + (flag ? "selected" : ""));
						__builder.AddAttribute(130, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							ToggleResourceAbility(ability);
						}));
						if (!string.IsNullOrEmpty(ability.ImageUrl))
						{
							__builder.OpenElement(131, "img");
							__builder.AddAttribute(132, "src", ability.ImageUrl);
							__builder.AddAttribute(133, "alt", ability.SourceCardName);
							__builder.AddAttribute(134, "class", "resource-ability-image");
							__builder.CloseElement();
						}
						__builder.OpenElement(135, "div");
						__builder.AddAttribute(136, "class", "ability-name");
						__builder.AddContent(137, ability.SourceCardName);
						__builder.CloseElement();
						__builder.AddMarkupContent(138, "\n                                    ");
						__builder.OpenElement(139, "div");
						__builder.AddAttribute(140, "class", "ability-info");
						__builder.OpenElement(141, "span");
						__builder.AddAttribute(142, "class", "badge " + GetResourceBadgeClass(ability.ResourceType));
						__builder.AddContent(143, ability.Amount);
						__builder.AddContent(144, " ");
						__builder.AddContent(145, ability.ResourceType);
						__builder.CloseElement();
						__builder.AddMarkupContent(146, "\n                                        ");
						__builder.OpenElement(147, "small");
						__builder.AddAttribute(148, "class", "text-muted");
						__builder.AddContent(149, ability.SourceCardType);
						__builder.CloseElement();
						__builder.CloseElement();
						if (flag)
						{
							__builder.AddMarkupContent(150, "<div class=\"selected-check\">✓</div>");
						}
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.AddMarkupContent(151, "<h6 class=\"text-light mb-2\">Hand Cards</h6>\n                    ");
				__builder.OpenElement(152, "div");
				__builder.AddAttribute(153, "class", "resource-cards-grid");
				if (AvailableCards != null)
				{
					foreach (CardDto card in AvailableCards.Where((CardDto c) =>
					{
						Guid uniqueId = c.UniqueId;
						Guid? guid = selectedInterruptSourceCardUniqueId;
						return uniqueId != guid;
					}))
					{
						string item = card.UniqueId.ToString();
						bool flag2 = selectedResourceCards.Contains(item);
						__builder.OpenElement(154, "div");
						__builder.AddAttribute(155, "class", "resource-card " + (flag2 ? "selected" : ""));
						__builder.AddAttribute(156, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							ToggleResourceCard(card);
						}));
						if (!string.IsNullOrEmpty(card.ImageUrl))
						{
							__builder.OpenElement(157, "img");
							__builder.AddAttribute(158, "src", card.ImageUrl);
							__builder.AddAttribute(159, "alt", card.Name);
							__builder.AddAttribute(160, "class", "resource-card-image");
							__builder.CloseElement();
						}
						else
						{
							__builder.OpenElement(161, "div");
							__builder.AddAttribute(162, "class", "resource-card-placeholder");
							__builder.OpenElement(163, "span");
							__builder.AddContent(164, card.Name);
							__builder.CloseElement();
							__builder.CloseElement();
						}
						__builder.OpenElement(165, "div");
						__builder.AddAttribute(166, "class", "resource-info");
						__builder.OpenElement(167, "span");
						__builder.AddAttribute(168, "class", "resource-name");
						__builder.AddContent(169, card.Name);
						__builder.CloseElement();
						List<CardResourceDto> resources = card.Resources;
						if (resources != null && resources.Count > 0)
						{
							__builder.OpenElement(170, "span");
							__builder.AddAttribute(171, "class", "resource-icons");
							foreach (CardResourceDto resource in card.Resources)
							{
								__builder.OpenElement(172, "span");
								__builder.AddAttribute(173, "class", "resource-icon " + resource.Symbol.ToLower());
								__builder.AddContent(174, GetResourceIcon(resource.Symbol));
								__builder.CloseElement();
							}
							__builder.CloseElement();
						}
						__builder.CloseElement();
						if (flag2)
						{
							__builder.AddMarkupContent(175, "<div class=\"selected-check\">✓</div>");
						}
						__builder.CloseElement();
					}
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(176, "\n\n                    ");
				__builder.OpenElement(177, "div");
				__builder.AddAttribute(178, "class", "action-section mt-4 d-flex justify-content-center gap-3");
				__builder.OpenElement(179, "button");
				__builder.AddAttribute(180, "class", "btn btn-lg btn-secondary px-4");
				__builder.AddAttribute(181, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CancelResourceSelection));
				__builder.AddMarkupContent(182, "\n                            Back\n                        ");
				__builder.CloseElement();
				__builder.AddMarkupContent(183, "\n\n                        ");
				__builder.OpenElement(184, "button");
				__builder.AddAttribute(185, "class", "btn btn-lg btn-success px-4");
				__builder.AddAttribute(186, "disabled", TotalResourcesSelected < requiredCost);
				__builder.AddAttribute(187, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ConfirmWithResources));
				__builder.AddMarkupContent(188, "\n                            Confirm Payment\n                        ");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(189, "<style>\n    .interrupt-overlay {\n        position: fixed;\n        top: 0;\n        left: 0;\n        right: 0;\n        bottom: 0;\n        background: rgba(0, 0, 0, 0.3);\n        display: flex;\n        justify-content: flex-end;\n        align-items: stretch;\n        z-index: 1300;\n        animation: fadeIn 0.2s ease-out;\n    }\n\n    /* Card preview on hover */\n    .card-preview-overlay {\n        position: fixed;\n        top: 50%;\n        left: 20px;\n        transform: translateY(-50%);\n        z-index: 1400;\n        width: 300px;\n        max-width: 90vw;\n        animation: previewIn 0.2s ease-out;\n    }\n\n    .preview-image {\n        width: 100%;\n        height: auto;\n        border-radius: var(--radius-lg);\n        box-shadow: var(--shadow-panel);\n    }\n\n    @keyframes previewIn {\n        from {\n            transform: translateY(-50%) translateX(-20px);\n            opacity: 0;\n        }\n        to {\n            transform: translateY(-50%) translateX(0);\n            opacity: 1;\n        }\n    }\n\n    .interrupt-panel {\n        background: var(--surface-base);\n        border-left: 1px solid var(--border-default);\n        border-radius: 0;\n        box-shadow: -8px 0 24px rgba(0, 0, 0, 0.3);\n        font-family: var(--font-system);\n        width: 480px;\n        max-width: 100vw;\n        height: 100%;\n        overflow-y: auto;\n        display: flex;\n        flex-direction: column;\n        animation: slideInRight 0.25s cubic-bezier(0.32, 0.72, 0, 1);\n    }\n\n    .interrupt-icon {\n        font-size: 2rem;\n    }\n\n    .trigger-description {\n        display: block;\n        margin-top: 8px;\n    }\n\n    /* Trigger Source Card (Treachery, etc.) Display */\n    .trigger-source-card {\n        background: var(--color-danger-bg);\n        border: 0.5px solid var(--color-danger-border);\n        border-radius: var(--radius-md);\n        padding: 15px;\n    }\n\n    .source-card-display {\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        gap: 10px;\n    }\n\n    .source-card-image {\n        max-width: 180px;\n        max-height: 250px;\n        border-radius: var(--radius-md);\n        animation: cardReveal 0.25s ease-out;\n    }\n\n    .hoverable-trigger-card:hover .source-card-image {\n    }\n\n    .source-card-placeholder {\n        width: 180px;\n        height: 250px;\n        background: var(--surface-input);\n        border: 0.5px solid var(--color-danger-border);\n        border-radius: var(--radius-md);\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        padding: 10px;\n        color: var(--text-secondary);\n        font-size: 0.9rem;\n        text-align: center;\n    }\n\n    /* Trigger Target Card (Boost Card) Display */\n    .trigger-target-card {\n        background: var(--color-warning-bg);\n        border: 0.5px solid var(--color-warning-border);\n        border-radius: var(--radius-md);\n        padding: 15px;\n    }\n\n    .hoverable-trigger-card {\n        cursor: pointer;\n        transition: transform 0.15s ease;\n    }\n\n    .hoverable-trigger-card:hover {\n        transform: scale(1.03);\n    }\n\n    .hoverable-trigger-card:hover .target-card-image {\n    }\n\n    .target-card-display {\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        gap: 10px;\n    }\n\n    .target-card-image {\n        max-width: 140px;\n        max-height: 195px;\n        border-radius: var(--radius-md);\n        animation: cardReveal 0.25s ease-out;\n    }\n\n    .target-card-placeholder {\n        width: 140px;\n        height: 195px;\n        background: var(--surface-input);\n        border: 0.5px solid var(--color-warning-border);\n        border-radius: var(--radius-md);\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        padding: 10px;\n        color: var(--text-secondary);\n        font-size: 0.9rem;\n        text-align: center;\n    }\n\n    .target-card-info {\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        gap: 5px;\n    }\n\n    .target-card-name {\n        font-weight: 600;\n        font-size: 1rem;\n        color: var(--text-primary);\n    }\n\n    .boost-icons-badge {\n        background: var(--color-warning-bg);\n        color: var(--color-warning);\n        border: 0.5px solid var(--color-warning-border);\n        border-radius: var(--radius-md);\n        padding: 4px 12px;\n        font-size: 1.1rem;\n        font-weight: 600;\n        letter-spacing: 0.04em;\n    }\n\n    @keyframes cardReveal {\n        from {\n            opacity: 0;\n            transform: translateY(12px) scale(0.98);\n        }\n        to {\n            opacity: 1;\n            transform: none;\n        }\n    }\n\n    .options-grid {\n        display: flex;\n        flex-direction: column;\n        gap: 12px;\n    }\n\n    .interrupt-option {\n        background: var(--surface-input);\n        border: 0.5px solid var(--border-default);\n        border-radius: var(--radius-md);\n        padding: 15px;\n        cursor: pointer;\n        transition: background 0.15s ease, border-color 0.15s ease;\n        text-align: center;\n    }\n\n    .interrupt-option:hover {\n        background: var(--surface-hover);\n        border-color: var(--border-prominent);\n    }\n\n    .interrupt-option.selected {\n        background: var(--surface-active);\n        border-color: var(--color-success-border);\n    }\n\n    .interrupt-image {\n        max-width: 100px;\n        max-height: 140px;\n        border-radius: var(--radius-md);\n        margin-bottom: 10px;\n    }\n\n    .interrupt-name {\n        display: block;\n        font-weight: 600;\n        font-size: 1.1rem;\n        color: var(--text-primary);\n        margin-bottom: 5px;\n    }\n\n    .ability-text {\n        margin-top: 10px;\n        padding: 8px;\n        background: var(--surface-input);\n        border-radius: var(--radius-sm);\n        font-style: italic;\n    }\n\n    .interrupt-cost {\n        margin-top: 10px;\n    }\n\n    .cost-value {\n        color: var(--color-warning);\n        font-weight: 600;\n    }\n\n    /* Resource Selection Styles */\n    .resource-selection {\n        text-align: center;\n    }\n\n    .resource-abilities-grid {\n        display: flex;\n        flex-wrap: wrap;\n        gap: 10px;\n        justify-content: center;\n        padding: 10px;\n    }\n\n    .resource-ability {\n        position: relative;\n        border: 0.5px solid var(--color-info-border);\n        border-radius: var(--radius-md);\n        padding: 10px;\n        cursor: pointer;\n        transition: background 0.15s ease, border-color 0.15s ease;\n        background: var(--color-info-bg);\n        min-width: 120px;\n        text-align: center;\n    }\n\n    .resource-ability:hover {\n        background: var(--surface-hover);\n        border-color: var(--border-prominent);\n    }\n\n    .resource-ability.selected {\n        background: var(--surface-active);\n        border-color: var(--color-success-border);\n    }\n\n    .resource-ability-image {\n        width: 80px;\n        height: 112px;\n        object-fit: cover;\n        border-radius: var(--radius-sm);\n        margin-bottom: 8px;\n    }\n\n    .ability-name {\n        font-weight: 600;\n        font-size: 0.9rem;\n        color: var(--text-primary);\n        margin-bottom: 5px;\n    }\n\n    .ability-info {\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        gap: 3px;\n    }\n\n    .resource-cards-grid {\n        display: grid;\n        grid-template-columns: repeat(auto-fill, minmax(100px, 1fr));\n        gap: 12px;\n        max-height: 400px;\n        overflow-y: auto;\n        padding: 10px;\n    }\n\n    .resource-card {\n        position: relative;\n        border: 0.5px solid var(--border-default);\n        border-radius: var(--radius-md);\n        padding: 5px;\n        cursor: pointer;\n        transition: background 0.15s ease, border-color 0.15s ease;\n        background: var(--surface-input);\n    }\n\n    .resource-card:hover {\n        background: var(--surface-hover);\n        border-color: var(--border-prominent);\n    }\n\n    .resource-card.selected {\n        background: var(--surface-active);\n        border-color: var(--color-success-border);\n    }\n\n    .resource-card-image {\n        width: 100%;\n        height: 120px;\n        object-fit: cover;\n        border-radius: var(--radius-sm);\n    }\n\n    .resource-card-placeholder {\n        width: 100%;\n        height: 120px;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        background: var(--surface-input);\n        border-radius: var(--radius-sm);\n        font-size: 0.8rem;\n        text-align: center;\n        padding: 5px;\n    }\n\n    .resource-info {\n        margin-top: 5px;\n        text-align: center;\n    }\n\n    .resource-name {\n        display: block;\n        font-size: 0.75rem;\n        color: var(--text-primary);\n        white-space: nowrap;\n        overflow: hidden;\n        text-overflow: ellipsis;\n    }\n\n    .resource-icons {\n        display: flex;\n        justify-content: center;\n        gap: 3px;\n        margin-top: 3px;\n    }\n\n    .resource-icon {\n        font-size: 0.9rem;\n    }\n\n    .selected-check {\n        position: absolute;\n        top: 5px;\n        right: 5px;\n        background: var(--color-success);\n        color: white;\n        width: 24px;\n        height: 24px;\n        border-radius: 50%;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        font-weight: 600;\n    }\n\n    @keyframes fadeIn {\n        from { opacity: 0; }\n        to { opacity: 1; }\n    }\n\n    @keyframes panelIn {\n        from {\n            opacity: 0;\n            transform: translateY(12px) scale(0.98);\n        }\n        to {\n            opacity: 1;\n            transform: none;\n        }\n    }\n\n    @keyframes slideInRight {\n        from { transform: translateX(100%); }\n        to { transform: translateX(0); }\n    }\n</style>");
	}

	private void ShowCardPreview(string? imageUrl, string? cardName)
	{
		hoveredCardImageUrl = imageUrl;
		hoveredCardName = cardName;
	}

	private void HideCardPreview()
	{
		hoveredCardImageUrl = null;
		hoveredCardName = null;
	}

	private void SelectInterrupt(InterruptOptionDto option)
	{
		Console.WriteLine("[InterruptSelectionPanel] SelectInterrupt called for " + option.SourceCardName);
		selectedInterruptId = option.InterruptId;
		selectedInterruptName = option.SourceCardName;
		selectedInterruptSourceCardUniqueId = option.SourceCardUniqueId;
		requiredCost = option.Cost.GetValueOrDefault();
	}

	private int GetCardResourceCount(string cardUniqueId)
	{
		CardDto card = AvailableCards?.FirstOrDefault((CardDto c) => c.UniqueId.ToString() == cardUniqueId);
		if (card == null)
		{
			return 1;
		}
		CardDto cardDto = AvailableCards?.FirstOrDefault((CardDto c) =>
		{
			Guid uniqueId = c.UniqueId;
			Guid? guid = selectedInterruptSourceCardUniqueId;
			return uniqueId == guid;
		});
		if (!string.IsNullOrEmpty(card.ForOther) && card.OtherAmount > 0 && ((card.ForOther == "IdentitySpecific" && selectedInterruptId != null && string.IsNullOrEmpty(SelectedInterruptAspect)) || card.ForOther.Split('|').Any((string f) => f.Equals(SelectedInterruptAspect, StringComparison.OrdinalIgnoreCase)) || (cardDto != null && cardDto.Keywords?.Any((string k) => card.ForOther.Split('|').Any((string f) => k.Equals(f, StringComparison.OrdinalIgnoreCase))) == true)))
		{
			return card.OtherAmount;
		}
		return card.Resources?.Sum((CardResourceDto r) => r.Amount) ?? 1;
	}

	private void ProceedWithInterrupt()
	{
		if (!string.IsNullOrEmpty(selectedInterruptId))
		{
			InterruptOptionDto interruptOptionDto = PendingDecision?.InterruptOptions?.FirstOrDefault((InterruptOptionDto o) => o.InterruptId == selectedInterruptId);
			Console.WriteLine("[InterruptSelectionPanel] ProceedWithInterrupt called");
			Console.WriteLine("[InterruptSelectionPanel] selectedOption: " + (interruptOptionDto?.SourceCardName ?? "null"));
			Console.WriteLine($"[InterruptSelectionPanel] IsFree: {interruptOptionDto?.IsFree}, Cost: {interruptOptionDto?.Cost}, SourceLocation: {interruptOptionDto?.SourceLocation}");
			Console.WriteLine($"[InterruptSelectionPanel] AvailableCards count: {AvailableCards?.Count ?? 0}");
			Console.WriteLine($"[InterruptSelectionPanel] ResourceAbilities count: {ResourceAbilities?.Count ?? 0}, any available: {ResourceAbilities?.Any((ResourceAbilityDto a) => a.Available) ?? false}");
			List<CardDto> list = AvailableCards?.Where((CardDto c) =>
			{
				Guid uniqueId = c.UniqueId;
				Guid? guid = selectedInterruptSourceCardUniqueId;
				return uniqueId != guid;
			}).ToList();
			bool flag = (list != null && list.Count > 0) || (ResourceAbilities != null && ResourceAbilities.Any((ResourceAbilityDto a) => a.Available));
			Console.WriteLine($"[InterruptSelectionPanel] hasResources: {flag}, payableCards: {list?.Count ?? 0}");
			bool flag2 = (interruptOptionDto != null && !interruptOptionDto.IsFree && interruptOptionDto.Cost.HasValue && interruptOptionDto.Cost > 0) & flag;
			Console.WriteLine($"[InterruptSelectionPanel] shouldShowResourceSelection: {flag2}");
			if (flag2)
			{
				showResourceSelection = true;
				selectedResourceCards.Clear();
				selectedResourceAbilities.Clear();
			}
			else
			{
				ConfirmInterrupt();
			}
		}
	}

	private void ToggleResourceCard(CardDto card)
	{
		string item = card.UniqueId.ToString();
		if (selectedResourceCards.Contains(item))
		{
			selectedResourceCards.Remove(item);
		}
		else
		{
			selectedResourceCards.Add(item);
		}
	}

	private void ToggleResourceAbility(ResourceAbilityDto ability)
	{
		if (selectedResourceAbilities.Contains(ability))
		{
			selectedResourceAbilities.Remove(ability);
		}
		else
		{
			selectedResourceAbilities.Add(ability);
		}
	}

	private void CancelResourceSelection()
	{
		showResourceSelection = false;
		selectedResourceCards.Clear();
		selectedResourceAbilities.Clear();
	}

	private async Task ConfirmWithResources()
	{
		if (TotalResourcesSelected >= requiredCost && OnInterruptSelected.HasDelegate)
		{
			await OnInterruptSelected.InvokeAsync(new InterruptDecision
			{
				InterruptId = selectedInterruptId,
				ResourceCardIds = selectedResourceCards.ToList(),
				ResourceAbilityIds = selectedResourceAbilities.Select((ResourceAbilityDto a) => a.Key).ToList()
			});
			ResetState();
		}
	}

	private async Task ConfirmInterrupt()
	{
		if (!string.IsNullOrEmpty(selectedInterruptId) && OnInterruptSelected.HasDelegate)
		{
			await OnInterruptSelected.InvokeAsync(new InterruptDecision
			{
				InterruptId = selectedInterruptId,
				ResourceCardIds = null
			});
			ResetState();
		}
	}

	private async Task SkipInterrupt()
	{
		if (OnInterruptSelected.HasDelegate)
		{
			await OnInterruptSelected.InvokeAsync(new InterruptDecision
			{
				InterruptId = null,
				ResourceCardIds = null
			});
			ResetState();
		}
	}

	private void ResetState()
	{
		selectedInterruptId = null;
		selectedInterruptName = null;
		selectedInterruptSourceCardUniqueId = null;
		showResourceSelection = false;
		selectedResourceCards.Clear();
		selectedResourceAbilities.Clear();
	}

	private string GetLocationBadgeClass(string location)
	{
		return location switch
		{
			"Hand" => "bg-primary",
			"Identity" => "bg-danger",
			"Ally" => "bg-warning text-dark",
			"Upgrade" => "bg-info",
			"Support" => "bg-success",
			_ => "bg-secondary",
		};
	}

	private string GetResourceBadgeClass(string resourceType)
	{
		return resourceType?.ToLower() switch
		{
			"physical" => "bg-danger",
			"energy" => "bg-warning text-dark",
			"mental" => "bg-primary",
			"wild" => "bg-success",
			_ => "bg-secondary",
		};
	}

	private string GetResourceIcon(string symbol)
	{
		return symbol?.ToLower() switch
		{
			"physical" => "\ud83d\udcaa",
			"energy" => "⚡",
			"mental" => "\ud83e\udde0",
			"wild" => "\ud83c\udf1f",
			_ => "●",
		};
	}
}
