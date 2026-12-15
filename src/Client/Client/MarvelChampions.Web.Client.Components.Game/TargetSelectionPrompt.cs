using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Game;

public class TargetSelectionPrompt : ComponentBase
{
	private string? hoveredCardImageUrl;

	private string? hoveredCardName;

	[Parameter]
	public bool IsActive { get; set; }

	[Parameter]
	public string Title { get; set; } = "Select Target";

	[Parameter]
	public string Description { get; set; } = "";

	[Parameter]
	public string Icon { get; set; } = "\ud83c\udfaf";

	[Parameter]
	public bool ShowSkipButton { get; set; }

	[Parameter]
	public string SkipButtonText { get; set; } = "Skip";

	[Parameter]
	public bool ShowCancelButton { get; set; } = true;

	[Parameter]
	public bool IsDefenderSelection { get; set; }

	[Parameter]
	public List<BoostCardDto>? BoostCards { get; set; }

	[Parameter]
	public List<DefenderOptionDto>? CrossSeatDefenders { get; set; }

	[Parameter]
	public EventCallback<string> OnDefenderPicked { get; set; }

	[Parameter]
	public EventCallback OnCancelClicked { get; set; }

	[Parameter]
	public EventCallback OnSkipClicked { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (IsActive)
		{
			List<BoostCardDto>? boostCards = BoostCards;
			if (boostCards != null && boostCards.Any() && ShowSkipButton && !ShowCancelButton)
			{
				__builder.OpenElement(0, "div");
				__builder.AddAttribute(1, "class", "attack-confirmation-overlay");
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
				__builder.AddAttribute(9, "class", "attack-confirmation-panel");
				__builder.OpenElement(10, "div");
				__builder.AddAttribute(11, "class", "attack-header");
				__builder.OpenElement(12, "span");
				__builder.AddAttribute(13, "class", "attack-icon");
				__builder.AddContent(14, Icon);
				__builder.CloseElement();
				__builder.AddMarkupContent(15, "\n                    ");
				__builder.OpenElement(16, "h2");
				__builder.AddAttribute(17, "class", "attack-title");
				__builder.AddContent(18, Title);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(19, "\n\n                ");
				__builder.OpenElement(20, "p");
				__builder.AddAttribute(21, "class", "attack-description");
				__builder.AddContent(22, Description);
				__builder.CloseElement();
				__builder.AddMarkupContent(23, "\n\n                ");
				__builder.OpenElement(24, "div");
				__builder.AddAttribute(25, "class", "boost-cards-section");
				__builder.AddMarkupContent(26, "<h4 class=\"boost-header\">Boost Cards Revealed:</h4>\n                    ");
				__builder.OpenElement(27, "div");
				__builder.AddAttribute(28, "class", "boost-cards-row");
				foreach (BoostCardDto boost in BoostCards)
				{
					__builder.OpenElement(29, "div");
					__builder.AddAttribute(30, "class", "boost-card-large");
					__builder.AddAttribute(31, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						ShowCardPreview(boost.ImageUrl, boost.Name);
					}));
					__builder.AddAttribute(32, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)HideCardPreview));
					if (!string.IsNullOrEmpty(boost.ImageUrl))
					{
						__builder.OpenElement(33, "img");
						__builder.AddAttribute(34, "src", boost.ImageUrl);
						__builder.AddAttribute(35, "alt", boost.Name);
						__builder.AddAttribute(36, "class", "boost-image-large");
						__builder.AddAttribute(37, "onerror", "this.style.display='none'; this.nextElementSibling.style.display='flex';");
						__builder.CloseElement();
						__builder.AddMarkupContent(38, "\n                                    ");
						__builder.OpenElement(39, "div");
						__builder.AddAttribute(40, "class", "boost-fallback-large");
						__builder.AddAttribute(41, "style", "display: none;");
						__builder.OpenElement(42, "span");
						__builder.AddAttribute(43, "class", "boost-name-large");
						__builder.AddContent(44, boost.Name);
						__builder.CloseElement();
						__builder.CloseElement();
					}
					else
					{
						__builder.OpenElement(45, "div");
						__builder.AddAttribute(46, "class", "boost-fallback-large");
						__builder.OpenElement(47, "span");
						__builder.AddAttribute(48, "class", "boost-name-large");
						__builder.AddContent(49, boost.Name);
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.OpenElement(50, "div");
					__builder.AddAttribute(51, "class", "boost-icons-large");
					for (int num = 0; num < boost.BoostIcons; num++)
					{
						__builder.AddMarkupContent(52, "<span class=\"boost-star-large\">★</span>");
					}
					if (boost.BoostIcons == 0)
					{
						__builder.AddMarkupContent(53, "<span class=\"no-boost-large\">No boost</span>");
					}
					__builder.CloseElement();
					if (boost.HasBoostAbility)
					{
						__builder.OpenElement(54, "div");
						__builder.AddAttribute(55, "class", "boost-ability-text");
						__builder.AddMarkupContent(56, "<strong>Boost:</strong> ");
						__builder.AddContent(57, boost.BoostAbilityText);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(58, "\n                    ");
				__builder.OpenElement(59, "div");
				__builder.AddAttribute(60, "class", "boost-total-large");
				__builder.AddMarkupContent(61, "\n                        Total Boost: +");
				__builder.AddContent(62, BoostCards.Sum((BoostCardDto b) => b.BoostIcons));
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(63, "\n\n                ");
				__builder.OpenElement(64, "button");
				__builder.AddAttribute(65, "class", "btn btn-danger btn-lg resolve-attack-button");
				__builder.AddAttribute(66, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)OnSkip));
				__builder.OpenElement(67, "span");
				__builder.AddAttribute(68, "class", "resolve-icon");
				__builder.OpenComponent<Icon>(69);
				__builder.AddComponentParameter(70, "Name", "swords");
				__builder.AddComponentParameter(71, "Size", RuntimeHelpers.TypeCheck(16));
				__builder.CloseComponent();
				__builder.CloseElement();
				__builder.AddContent(72, " ");
				__builder.AddContent(73, SkipButtonText);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(74, "div");
				List<BoostCardDto>? boostCards2 = BoostCards;
				__builder.AddAttribute(75, "class", "target-selection-prompt " + ((boostCards2 != null && boostCards2.Any()) ? "with-boost" : ""));
				__builder.OpenElement(76, "div");
				__builder.AddAttribute(77, "class", "prompt-content");
				__builder.OpenElement(78, "div");
				__builder.AddAttribute(79, "class", "prompt-icon");
				__builder.AddContent(80, Icon);
				__builder.CloseElement();
				__builder.AddMarkupContent(81, "\n                ");
				__builder.OpenElement(82, "div");
				__builder.AddAttribute(83, "class", "prompt-text");
				__builder.OpenElement(84, "span");
				__builder.AddAttribute(85, "class", "prompt-title");
				__builder.AddContent(86, Title);
				__builder.CloseElement();
				__builder.AddMarkupContent(87, "\n                    ");
				__builder.OpenElement(88, "span");
				__builder.AddAttribute(89, "class", "prompt-description");
				__builder.AddContent(90, Description);
				__builder.CloseElement();
				__builder.CloseElement();
				List<BoostCardDto>? boostCards3 = BoostCards;
				if (boostCards3 != null && boostCards3.Any())
				{
					__builder.OpenElement(91, "div");
					__builder.AddAttribute(92, "class", "boost-cards-display");
					foreach (BoostCardDto boostCard in BoostCards)
					{
						__builder.OpenElement(93, "div");
						__builder.AddAttribute(94, "class", "boost-card-mini");
						if (!string.IsNullOrEmpty(boostCard.ImageUrl))
						{
							__builder.OpenElement(95, "img");
							__builder.AddAttribute(96, "src", boostCard.ImageUrl);
							__builder.AddAttribute(97, "alt", boostCard.Name);
							__builder.AddAttribute(98, "class", "boost-image-mini");
							__builder.AddAttribute(99, "onerror", "this.style.display='none'; this.nextElementSibling.style.display='flex';");
							__builder.CloseElement();
							__builder.AddMarkupContent(100, "\n                                    ");
							__builder.OpenElement(101, "div");
							__builder.AddAttribute(102, "class", "boost-fallback-mini");
							__builder.AddAttribute(103, "style", "display: none;");
							__builder.OpenElement(104, "span");
							__builder.AddAttribute(105, "class", "boost-name-mini");
							__builder.AddContent(106, boostCard.Name);
							__builder.CloseElement();
							__builder.CloseElement();
						}
						else
						{
							__builder.OpenElement(107, "div");
							__builder.AddAttribute(108, "class", "boost-fallback-mini");
							__builder.OpenElement(109, "span");
							__builder.AddAttribute(110, "class", "boost-name-mini");
							__builder.AddContent(111, boostCard.Name);
							__builder.CloseElement();
							__builder.CloseElement();
						}
						__builder.OpenElement(112, "div");
						__builder.AddAttribute(113, "class", "boost-icons-mini");
						for (int num2 = 0; num2 < boostCard.BoostIcons; num2++)
						{
							__builder.AddMarkupContent(114, "<span class=\"boost-star\">★</span>");
						}
						if (boostCard.BoostIcons == 0)
						{
							__builder.AddMarkupContent(115, "<span class=\"no-boost\">0</span>");
						}
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.OpenElement(116, "div");
					__builder.AddAttribute(117, "class", "boost-total");
					__builder.AddMarkupContent(118, "\n                            +");
					__builder.AddContent(119, BoostCards.Sum((BoostCardDto b) => b.BoostIcons));
					__builder.AddMarkupContent(120, " boost\n                        ");
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.OpenElement(121, "div");
				__builder.AddAttribute(122, "class", "prompt-actions");
				if (ShowSkipButton)
				{
					if (IsDefenderSelection)
					{
						__builder.OpenElement(123, "button");
						__builder.AddAttribute(124, "class", "btn btn-danger undefended-button");
						__builder.AddAttribute(125, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)OnSkip));
						__builder.OpenElement(126, "span");
						__builder.AddAttribute(127, "class", "undefended-icon");
						__builder.OpenComponent<Icon>(128);
						__builder.AddComponentParameter(129, "Name", "zap-off");
						__builder.AddComponentParameter(130, "Size", RuntimeHelpers.TypeCheck(16));
						__builder.CloseComponent();
						__builder.CloseElement();
						__builder.AddMarkupContent(131, "\n                                ");
						__builder.OpenElement(132, "span");
						__builder.AddAttribute(133, "class", "undefended-text");
						__builder.AddContent(134, SkipButtonText);
						__builder.CloseElement();
						__builder.CloseElement();
					}
					else
					{
						__builder.OpenElement(135, "button");
						__builder.AddAttribute(136, "class", "btn btn-warning btn-sm");
						__builder.AddAttribute(137, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)OnSkip));
						__builder.AddContent(138, SkipButtonText);
						__builder.CloseElement();
					}
				}
				if (ShowCancelButton)
				{
					__builder.OpenElement(139, "button");
					__builder.AddAttribute(140, "class", "btn btn-secondary btn-sm");
					__builder.AddAttribute(141, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)OnCancel));
					__builder.AddMarkupContent(142, "\n                            Cancel\n                        ");
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				List<DefenderOptionDto>? crossSeatDefenders = CrossSeatDefenders;
				if (crossSeatDefenders != null && crossSeatDefenders.Any())
				{
					__builder.OpenElement(143, "div");
					__builder.AddAttribute(144, "class", "cross-seat-defenders");
					__builder.AddMarkupContent(145, "<span class=\"cross-seat-label\">Or another hero defends:</span>");
					foreach (DefenderOptionDto defender in CrossSeatDefenders)
					{
						__builder.OpenElement(146, "button");
						__builder.AddAttribute(147, "class", "cross-seat-button");
						__builder.AddAttribute(148, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => PickDefender(defender.Id)));
						__builder.OpenElement(149, "span");
						__builder.AddAttribute(150, "class", "cross-seat-name");
						__builder.AddContent(151, defender.Name);
						__builder.CloseElement();
						__builder.AddMarkupContent(152, "\n                            ");
						__builder.OpenElement(153, "span");
						__builder.AddAttribute(154, "class", "cross-seat-meta");
						if (defender.Type == "Identity")
						{
							__builder.OpenElement(155, "span");
							__builder.AddContent(156, "DEF ");
							__builder.AddContent(157, defender.Defense);
							__builder.CloseElement();
						}
						else
						{
							__builder.OpenElement(158, "span");
							__builder.AddContent(159, defender.OwnerName);
							__builder.AddContent(160, "'s ally");
							__builder.CloseElement();
						}
						__builder.OpenElement(161, "span");
						__builder.AddAttribute(162, "class", "cross-seat-hp");
						__builder.AddContent(163, (defender.MaxHealth == int.MaxValue) ? "∞" : $"{defender.Health}/{defender.MaxHealth}");
						__builder.AddContent(164, " HP");
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
		}
		__builder.AddMarkupContent(165, "<style>\n    .target-selection-prompt {\n        /* Sticky, not fixed: this is the first child of the flex-column .board-main, so it\n           reserves its own height and pushes the villain row down. As a viewport-fixed\n           element it painted straight over the villain card the player had to click, with\n           no panel and (when the choice allows neither pass nor cancel) no buttons either. */\n        position: sticky;\n        top: 0;\n        z-index: 1050;\n        background: var(--surface-base);\n        border-bottom: 0.5px solid var(--border-default);\n        padding: 12px 20px;\n        box-shadow: var(--shadow-panel);\n        font-family: var(--font-system);\n        animation: slideDown 0.25s ease-out;\n    }\n\n    .prompt-content {\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        gap: 15px;\n        max-width: 900px;\n        margin: 0 auto;\n    }\n\n    .prompt-icon {\n        font-size: 2rem;\n    }\n\n    .cross-seat-defenders {\n        display: flex;\n        flex-wrap: wrap;\n        align-items: center;\n        justify-content: center;\n        gap: 8px;\n        max-width: 900px;\n        margin: 10px auto 0;\n        padding-top: 10px;\n        border-top: 0.5px solid var(--border-default);\n    }\n\n    .cross-seat-label {\n        color: var(--text-tertiary);\n        font-size: 0.85rem;\n    }\n\n    .cross-seat-button {\n        display: flex;\n        flex-direction: column;\n        align-items: flex-start;\n        gap: 2px;\n        background: var(--surface-input);\n        border: 0.5px solid var(--border-default);\n        border-radius: var(--radius-sm);\n        color: var(--text-primary);\n        padding: 6px 12px;\n        cursor: pointer;\n        transition: background 0.15s ease, border-color 0.15s ease;\n    }\n\n    .cross-seat-button:hover {\n        background: var(--surface-hover);\n        border-color: var(--border-prominent);\n    }\n\n    .cross-seat-name {\n        font-weight: 600;\n        font-size: 0.9rem;\n    }\n\n    .cross-seat-meta {\n        display: flex;\n        gap: 8px;\n        color: var(--text-tertiary);\n        font-size: 0.75rem;\n    }\n\n    .prompt-text {\n        display: flex;\n        flex-direction: column;\n        color: var(--text-primary);\n    }\n\n    .prompt-title {\n        font-size: 1.15rem;\n        font-weight: 600;\n        letter-spacing: -0.01em;\n    }\n\n    .prompt-description {\n        font-size: 0.9rem;\n        color: var(--text-secondary);\n    }\n\n    .prompt-actions {\n        display: flex;\n        gap: 10px;\n        margin-left: 20px;\n    }\n\n    .boost-cards-display {\n        display: flex;\n        align-items: center;\n        gap: 8px;\n        padding: 6px 12px;\n        background: var(--surface-input);\n        border-radius: var(--radius-md);\n        border: 0.5px solid var(--color-warning-border);\n    }\n\n    .boost-card-mini {\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        background: var(--surface-input);\n        border-radius: var(--radius-sm);\n        padding: 4px;\n        min-width: 60px;\n    }\n\n    .boost-image-mini {\n        width: 50px;\n        height: 70px;\n        object-fit: cover;\n        border-radius: 3px;\n    }\n\n    .boost-fallback-mini {\n        width: 50px;\n        height: 70px;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        background: var(--surface-input);\n        border-radius: 3px;\n        padding: 4px;\n    }\n\n    .boost-name-mini {\n        font-size: 0.6rem;\n        color: var(--text-tertiary);\n        text-align: center;\n        word-break: break-word;\n    }\n\n    .boost-icons-mini {\n        display: flex;\n        justify-content: center;\n        margin-top: 2px;\n    }\n\n    .boost-star {\n        color: var(--color-warning);\n        font-size: 0.9rem;\n    }\n\n    .no-boost {\n        color: var(--text-quaternary);\n        font-size: 0.7rem;\n    }\n\n    .boost-total {\n        color: var(--color-warning);\n        font-weight: 600;\n        font-size: 1rem;\n    }\n\n    .target-selection-prompt.with-boost {\n        padding: 10px 20px;\n    }\n\n    .target-selection-prompt.with-boost .prompt-content {\n        max-width: 1200px;\n    }\n\n    /* Card preview on hover */\n    .card-preview-overlay {\n        position: fixed;\n        top: 50%;\n        left: 20px;\n        transform: translateY(-50%);\n        z-index: 1400;\n        width: 300px;\n        max-width: 90vw;\n        animation: previewSlideIn 0.2s ease-out;\n        pointer-events: none;\n    }\n\n    .preview-image {\n        width: 100%;\n        height: auto;\n        border-radius: var(--radius-lg);\n        box-shadow: var(--shadow-panel);\n    }\n\n    @keyframes previewSlideIn {\n        from {\n            transform: translateY(-50%) translateX(-20px);\n            opacity: 0;\n        }\n        to {\n            transform: translateY(-50%) translateX(0);\n            opacity: 1;\n        }\n    }\n\n    /* Attack Confirmation Overlay - Fullscreen modal for attack resolution */\n    .attack-confirmation-overlay {\n        position: fixed;\n        top: 0;\n        left: 0;\n        right: 0;\n        bottom: 0;\n        background: rgba(0, 0, 0, 0.6);\n        backdrop-filter: blur(20px);\n        -webkit-backdrop-filter: blur(20px);\n        display: flex;\n        justify-content: center;\n        align-items: center;\n        z-index: 1300;\n        animation: fadeIn 0.25s ease-out;\n    }\n\n    .attack-confirmation-panel {\n        background: var(--surface-base);\n        border: 0.5px solid var(--border-default);\n        border-radius: var(--radius-lg);\n        padding: 30px 40px;\n        max-width: 700px;\n        width: 95%;\n        text-align: center;\n        box-shadow: var(--shadow-panel);\n        font-family: var(--font-system);\n        animation: panelIn 0.25s ease-out;\n    }\n\n    .attack-header {\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        gap: 15px;\n        margin-bottom: 15px;\n        padding-bottom: 15px;\n        border-bottom: 0.5px solid var(--border-default);\n    }\n\n    .attack-header .attack-icon {\n        font-size: 3rem;\n    }\n\n    .attack-title {\n        color: var(--color-danger);\n        font-size: 1.5rem;\n        font-weight: 600;\n        margin: 0;\n        letter-spacing: -0.01em;\n    }\n\n    .attack-description {\n        color: var(--text-primary);\n        font-size: 1.2rem;\n        margin-bottom: 25px;\n    }\n\n    .boost-cards-section {\n        background: var(--surface-input);\n        border-radius: var(--radius-md);\n        padding: 20px;\n        margin-bottom: 25px;\n        border: 0.5px solid var(--color-warning-border);\n    }\n\n    .boost-header {\n        color: var(--color-warning);\n        margin-bottom: 15px;\n        font-size: 1.1rem;\n        font-weight: 600;\n    }\n\n    .boost-cards-row {\n        display: flex;\n        justify-content: center;\n        gap: 15px;\n        flex-wrap: wrap;\n        margin-bottom: 15px;\n    }\n\n    .boost-card-large {\n        background: var(--surface-input);\n        border-radius: var(--radius-md);\n        padding: 10px;\n        min-width: 120px;\n        max-width: 150px;\n        border: 0.5px solid var(--border-default);\n        cursor: pointer;\n        transition: background 0.15s ease, border-color 0.15s ease;\n    }\n\n    .boost-card-large:hover {\n        background: var(--surface-hover);\n        border-color: var(--border-prominent);\n    }\n\n    .boost-image-large {\n        width: 100px;\n        height: 140px;\n        object-fit: cover;\n        border-radius: var(--radius-sm);\n        margin-bottom: 8px;\n    }\n\n    .boost-fallback-large {\n        width: 100px;\n        height: 140px;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        background: var(--surface-input);\n        border-radius: var(--radius-sm);\n        margin-bottom: 8px;\n    }\n\n    .boost-name-large {\n        font-size: 0.85rem;\n        color: var(--text-tertiary);\n        text-align: center;\n        word-break: break-word;\n    }\n\n    .boost-icons-large {\n        display: flex;\n        justify-content: center;\n        gap: 3px;\n    }\n\n    .boost-star-large {\n        color: var(--color-warning);\n        font-size: 1.3rem;\n    }\n\n    .no-boost-large {\n        color: var(--text-quaternary);\n        font-size: 0.9rem;\n    }\n\n    .boost-ability-text {\n        font-size: 0.8rem;\n        color: var(--color-info);\n        margin-top: 8px;\n        padding-top: 8px;\n        border-top: 0.5px solid var(--border-default);\n    }\n\n    .boost-total-large {\n        color: var(--color-warning);\n        font-size: 1.4rem;\n        font-weight: 600;\n    }\n\n    .resolve-attack-button {\n        font-size: 1.3rem;\n        padding: 15px 50px;\n        border-radius: var(--radius-md);\n        background: var(--color-danger-bg);\n        color: var(--color-danger);\n        border: 0.5px solid var(--color-danger-border);\n        font-weight: 500;\n        transition: background 0.15s ease;\n    }\n\n    .resolve-attack-button:hover {\n        background: rgba(255, 255, 255, 0.18);\n    }\n\n    .resolve-icon {\n        margin-right: 10px;\n    }\n\n    @keyframes fadeIn {\n        from { opacity: 0; }\n        to { opacity: 1; }\n    }\n\n    @keyframes panelIn {\n        from {\n            opacity: 0;\n            transform: translateY(12px) scale(0.98);\n        }\n        to {\n            opacity: 1;\n            transform: none;\n        }\n    }\n\n    @keyframes slideDown {\n        from {\n            opacity: 0;\n            transform: translateY(12px) scale(0.98);\n        }\n        to {\n            opacity: 1;\n            transform: none;\n        }\n    }\n\n    /* Prominent Undefended Button for Defender Selection */\n    .undefended-button {\n        display: flex;\n        align-items: center;\n        gap: 8px;\n        padding: 12px 24px;\n        font-size: 1.1rem;\n        font-weight: 500;\n        border-radius: var(--radius-md);\n        transition: background 0.15s ease;\n        border: 0.5px solid var(--color-danger-border);\n        background: var(--color-danger-bg);\n        color: var(--color-danger);\n    }\n\n    .undefended-button:hover {\n        background: rgba(255, 255, 255, 0.18);\n    }\n\n    .undefended-icon {\n        font-size: 1.3rem;\n    }\n\n    .undefended-text {\n        letter-spacing: 0.04em;\n    }\n</style>");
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

	private async Task OnCancel()
	{
		if (OnCancelClicked.HasDelegate)
		{
			await OnCancelClicked.InvokeAsync();
		}
	}

	private async Task OnSkip()
	{
		if (OnSkipClicked.HasDelegate)
		{
			await OnSkipClicked.InvokeAsync();
		}
	}

	private async Task PickDefender(string defenderId)
	{
		if (OnDefenderPicked.HasDelegate)
		{
			await OnDefenderPicked.InvokeAsync(defenderId);
		}
	}
}
