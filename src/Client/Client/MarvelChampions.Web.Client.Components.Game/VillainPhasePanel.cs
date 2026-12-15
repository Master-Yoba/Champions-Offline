using System;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Game;

public class VillainPhasePanel : ComponentBase
{
	private string? hoveredCardName;

	private string? hoveredCardImageUrl;

	private string? hoveredCardType;

	private bool hoveredCardHasSurge;

	[Parameter]
	public PendingDecisionDto? PendingDecision { get; set; }

	[Parameter]
	public EventCallback OnContinue { get; set; }

	[Parameter]
	public EventCallback<string> OnInterrupt { get; set; }

	private bool IsLandscapePreview
	{
		get
		{
			if (!string.IsNullOrEmpty(hoveredCardType))
			{
				return hoveredCardType.Contains("Scheme", StringComparison.OrdinalIgnoreCase);
			}
			return false;
		}
	}

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (PendingDecision != null && PendingDecision.DecisionType == "VillainPhaseStep")
		{
			__builder.OpenElement(0, "div");
			__builder.AddAttribute(1, "class", "villain-phase-overlay");
			if (!string.IsNullOrEmpty(hoveredCardName))
			{
				__builder.OpenElement(2, "div");
				__builder.AddAttribute(3, "class", "card-preview-overlay " + (IsLandscapePreview ? "landscape" : ""));
				if (!string.IsNullOrEmpty(hoveredCardImageUrl))
				{
					__builder.OpenElement(4, "img");
					__builder.AddAttribute(5, "src", hoveredCardImageUrl);
					__builder.AddAttribute(6, "alt", hoveredCardName);
					__builder.AddAttribute(7, "class", "preview-image");
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(8, "div");
					__builder.AddAttribute(9, "class", "preview-fallback");
					__builder.OpenElement(10, "h3");
					__builder.AddContent(11, hoveredCardName);
					__builder.CloseElement();
					__builder.AddMarkupContent(12, "\n                        ");
					__builder.OpenElement(13, "span");
					__builder.AddAttribute(14, "class", "card-type");
					__builder.AddContent(15, hoveredCardType);
					__builder.CloseElement();
					if (hoveredCardHasSurge)
					{
						__builder.AddMarkupContent(16, "<span class=\"surge-indicator\">⚡ SURGE</span>");
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.OpenElement(17, "div");
			__builder.AddAttribute(18, "class", "villain-phase-panel");
			__builder.OpenElement(19, "div");
			__builder.AddAttribute(20, "class", "panel-header");
			__builder.AddMarkupContent(21, "<h3 class=\"phase-title\">Villain Phase</h3>\n                ");
			__builder.OpenElement(22, "span");
			__builder.AddAttribute(23, "class", "step-badge");
			__builder.AddContent(24, GetStepBadge());
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(25, "\n\n            ");
			__builder.OpenElement(26, "div");
			__builder.AddAttribute(27, "class", "panel-content");
			__builder.OpenElement(28, "div");
			__builder.AddAttribute(29, "class", "step-description");
			__builder.OpenElement(30, "h4");
			__builder.AddContent(31, PendingDecision.Prompt);
			__builder.CloseElement();
			if (PendingDecision.RevealedEncounterCards != null && PendingDecision.RevealedEncounterCards.Count > 0)
			{
				__builder.OpenElement(32, "div");
				__builder.AddAttribute(33, "class", "encounter-cards-section");
				__builder.OpenElement(34, "div");
				__builder.AddAttribute(35, "class", "encounter-cards d-flex justify-content-center gap-3 flex-wrap my-3");
				foreach (EncounterCardDto card in PendingDecision.RevealedEncounterCards)
				{
					__builder.OpenElement(36, "div");
					__builder.AddAttribute(37, "class", "encounter-card hoverable-card");
					__builder.AddAttribute(38, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						ShowCardPreview(card);
					}));
					__builder.AddAttribute(39, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)HideCardPreview));
					if (!string.IsNullOrEmpty(card.ImageUrl))
					{
						__builder.OpenElement(40, "img");
						__builder.AddAttribute(41, "src", card.ImageUrl);
						__builder.AddAttribute(42, "alt", card.Name);
						__builder.AddAttribute(43, "class", "encounter-image");
						__builder.AddAttribute(44, "onerror", "this.style.display='none'; this.nextElementSibling.style.display='flex';");
						__builder.CloseElement();
						__builder.AddMarkupContent(45, "\n                                            ");
						__builder.OpenElement(46, "div");
						__builder.AddAttribute(47, "class", "encounter-fallback");
						__builder.AddAttribute(48, "style", "display: none;");
						__builder.OpenElement(49, "span");
						__builder.AddAttribute(50, "class", "card-name");
						__builder.AddContent(51, card.Name);
						__builder.CloseElement();
						__builder.AddMarkupContent(52, "\n                                                ");
						__builder.OpenElement(53, "span");
						__builder.AddAttribute(54, "class", "card-type");
						__builder.AddContent(55, card.CardType);
						__builder.CloseElement();
						__builder.CloseElement();
					}
					else
					{
						__builder.OpenElement(56, "div");
						__builder.AddAttribute(57, "class", "encounter-fallback");
						__builder.OpenElement(58, "span");
						__builder.AddAttribute(59, "class", "card-name");
						__builder.AddContent(60, card.Name);
						__builder.CloseElement();
						__builder.AddMarkupContent(61, "\n                                                ");
						__builder.OpenElement(62, "span");
						__builder.AddAttribute(63, "class", "card-type");
						__builder.AddContent(64, card.CardType);
						__builder.CloseElement();
						__builder.CloseElement();
					}
					if (card.WasCancelled)
					{
						__builder.AddMarkupContent(65, "<div class=\"cancelled-badge\">CANCELLED</div>");
					}
					else if (card.HasSurge)
					{
						__builder.AddMarkupContent(66, "<div class=\"surge-badge\">SURGE!</div>");
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.OpenElement(67, "div");
			__builder.AddAttribute(68, "class", "step-details");
			string[] array = (PendingDecision.VillainPhaseStepDetails ?? "").Split('\n');
			foreach (string textContent in array)
			{
				__builder.OpenElement(69, "p");
				__builder.AddAttribute(70, "class", "step-detail-line");
				__builder.AddContent(71, textContent);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			if (PendingDecision.VillainPhaseBoostCards != null && PendingDecision.VillainPhaseBoostCards.Count > 0)
			{
				__builder.OpenElement(72, "div");
				__builder.AddAttribute(73, "class", "boost-cards-section");
				__builder.AddMarkupContent(74, "<h5 class=\"boost-header\">Boost Cards Revealed</h5>\n                            ");
				__builder.OpenElement(75, "div");
				__builder.AddAttribute(76, "class", "boost-cards d-flex justify-content-center gap-3 flex-wrap");
				foreach (BoostCardDto boost in PendingDecision.VillainPhaseBoostCards)
				{
					__builder.OpenElement(77, "div");
					__builder.AddAttribute(78, "class", "boost-card hoverable-card");
					__builder.AddAttribute(79, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						ShowBoostCardPreview(boost);
					}));
					__builder.AddAttribute(80, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)HideCardPreview));
					if (!string.IsNullOrEmpty(boost.ImageUrl))
					{
						__builder.OpenElement(81, "img");
						__builder.AddAttribute(82, "src", boost.ImageUrl);
						__builder.AddAttribute(83, "alt", boost.Name);
						__builder.AddAttribute(84, "class", "boost-image");
						__builder.AddAttribute(85, "onerror", "this.style.display='none'; this.nextElementSibling.style.display='flex';");
						__builder.CloseElement();
						__builder.AddMarkupContent(86, "\n                                            ");
						__builder.OpenElement(87, "div");
						__builder.AddAttribute(88, "class", "boost-fallback");
						__builder.AddAttribute(89, "style", "display: none;");
						__builder.OpenElement(90, "span");
						__builder.AddAttribute(91, "class", "card-name");
						__builder.AddContent(92, boost.Name);
						__builder.CloseElement();
						__builder.CloseElement();
					}
					else
					{
						__builder.OpenElement(93, "div");
						__builder.AddAttribute(94, "class", "boost-fallback");
						__builder.OpenElement(95, "span");
						__builder.AddAttribute(96, "class", "card-name");
						__builder.AddContent(97, boost.Name);
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.OpenElement(98, "div");
					__builder.AddAttribute(99, "class", "boost-icons-badge");
					for (int num2 = 0; num2 < boost.BoostIcons; num2++)
					{
						__builder.AddMarkupContent(100, "<span class=\"boost-star\">★</span>");
					}
					if (boost.BoostIcons == 0)
					{
						__builder.AddMarkupContent(101, "<span class=\"boost-zero\">0</span>");
					}
					__builder.CloseElement();
					if (boost.HasBoostAbility)
					{
						__builder.OpenElement(102, "div");
						__builder.AddAttribute(103, "class", "boost-ability-badge");
						__builder.AddAttribute(104, "title", boost.BoostAbilityText);
						__builder.AddMarkupContent(105, "⚡");
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			if (PendingDecision.InterruptOptions != null && PendingDecision.InterruptOptions.Count > 0)
			{
				__builder.OpenElement(106, "div");
				__builder.AddAttribute(107, "class", "interrupts-section");
				__builder.AddMarkupContent(108, "<h5>Available Interrupts</h5>\n                        ");
				__builder.OpenElement(109, "div");
				__builder.AddAttribute(110, "class", "interrupt-options");
				foreach (InterruptOptionDto option in PendingDecision.InterruptOptions)
				{
					__builder.OpenElement(111, "div");
					__builder.AddAttribute(112, "class", "interrupt-option");
					__builder.AddAttribute(113, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnInterruptSelected(option.InterruptId)));
					__builder.AddAttribute(114, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						ShowInterruptCardPreview(option);
					}));
					__builder.AddAttribute(115, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)HideCardPreview));
					__builder.OpenElement(116, "div");
					__builder.AddAttribute(117, "class", "interrupt-card-preview");
					if (!string.IsNullOrEmpty(option.ImageUrl))
					{
						__builder.OpenElement(118, "img");
						__builder.AddAttribute(119, "src", option.ImageUrl);
						__builder.AddAttribute(120, "alt", option.SourceCardName);
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.AddMarkupContent(121, "\n                                    ");
					__builder.OpenElement(122, "div");
					__builder.AddAttribute(123, "class", "interrupt-info");
					__builder.OpenElement(124, "span");
					__builder.AddAttribute(125, "class", "card-name");
					__builder.AddContent(126, option.SourceCardName);
					__builder.CloseElement();
					__builder.AddMarkupContent(127, "\n                                        ");
					__builder.OpenElement(128, "span");
					__builder.AddAttribute(129, "class", "card-location");
					__builder.AddContent(130, "(");
					__builder.AddContent(131, option.SourceLocation);
					__builder.AddContent(132, ")");
					__builder.CloseElement();
					if (!string.IsNullOrEmpty(option.AbilityText))
					{
						__builder.OpenElement(133, "p");
						__builder.AddAttribute(134, "class", "ability-text");
						__builder.AddContent(135, option.AbilityText);
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(136, "\n\n            ");
			__builder.OpenElement(137, "div");
			__builder.AddAttribute(138, "class", "panel-actions");
			__builder.OpenElement(139, "button");
			__builder.AddAttribute(140, "class", "continue-button");
			__builder.AddAttribute(141, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)OnContinueClicked));
			__builder.AddMarkupContent(142, "\n                    Continue\n                    ");
			__builder.AddMarkupContent(143, "<span class=\"continue-arrow\">→</span>");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(144, "<style>\n    .villain-phase-overlay {\n        position: fixed;\n        top: 0;\n        left: 0;\n        right: 0;\n        bottom: 0;\n        background: transparent;\n        pointer-events: none;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        z-index: 1000;\n    }\n\n    @keyframes fadeIn {\n        from { opacity: 0; }\n        to { opacity: 1; }\n    }\n\n    .card-preview-overlay {\n        position: fixed;\n        top: 50%;\n        left: 20px;\n        transform: translateY(-50%);\n        z-index: 1001;\n        width: 300px;\n        max-width: 90vw;\n        animation: slideIn 0.2s ease-out;\n    }\n\n    @keyframes slideIn {\n        from {\n            transform: translateY(-50%) translateX(-20px);\n            opacity: 0;\n        }\n        to {\n            transform: translateY(-50%) translateX(0);\n            opacity: 1;\n        }\n    }\n\n    .preview-image {\n        width: 100%;\n        height: auto;\n        border-radius: var(--radius-lg);\n        box-shadow: var(--shadow-panel);\n    }\n\n    .card-preview-overlay.landscape {\n        width: 460px;\n    }\n\n    .preview-fallback {\n        background: var(--surface-base);\n        border: 0.5px solid var(--border-default);\n        border-radius: var(--radius-lg);\n        padding: 20px;\n        color: var(--text-primary);\n        box-shadow: var(--shadow-panel);\n    }\n\n    .preview-fallback h3 {\n        margin: 0 0 10px 0;\n        font-size: 1.15rem;\n        font-weight: 600;\n        color: var(--text-primary);\n    }\n\n    .preview-fallback .card-type {\n        display: block;\n        font-size: 0.9rem;\n        color: var(--text-tertiary);\n        margin-bottom: 10px;\n    }\n\n    .preview-fallback .surge-indicator {\n        display: inline-block;\n        background: var(--color-warning-bg);\n        color: var(--color-warning);\n        padding: 4px 8px;\n        border-radius: var(--radius-sm);\n        font-size: 0.9rem;\n        margin-top: 10px;\n        font-weight: bold;\n    }\n\n    .villain-phase-panel {\n        pointer-events: auto;\n        background: var(--surface-base);\n        border: 0.5px solid var(--border-default);\n        border-radius: var(--radius-lg);\n        box-shadow: var(--shadow-panel);\n        padding: 24px;\n        min-width: 400px;\n        max-width: 600px;\n        font-family: var(--font-system);\n        /* Long surge chains grow the card strip past the viewport; the overlay is\n           fixed and centered, so overflow spilled symmetrically off BOTH edges and\n           took the Continue button with it. Cap the panel and scroll the content\n           instead; the actions row stays pinned at the bottom. */\n        max-height: 90vh;\n        display: flex;\n        flex-direction: column;\n    }\n\n    .panel-actions {\n        flex: 0 0 auto;\n    }\n\n    .panel-header {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        margin-bottom: 20px;\n        padding-bottom: 12px;\n        border-bottom: 0.5px solid var(--border-default);\n    }\n\n    .phase-title {\n        color: var(--text-primary);\n        font-weight: 600;\n        font-size: 1.15rem;\n        margin: 0;\n    }\n\n    .step-badge {\n        background: var(--color-purple-bg);\n        color: var(--color-purple);\n        padding: 4px 12px;\n        border-radius: var(--radius-md);\n        font-size: 0.9rem;\n        font-weight: bold;\n    }\n\n    .panel-content {\n        margin-bottom: 20px;\n        flex: 1 1 auto;\n        min-height: 0; /* required or the flex child refuses to shrink */\n        overflow-y: auto;\n    }\n\n    .step-description h4 {\n        color: var(--text-primary);\n        margin: 0 0 8px 0;\n    }\n\n    .step-details {\n        color: var(--text-secondary);\n        margin: 0;\n        font-size: 1rem;\n        line-height: 1.4;\n        max-height: 200px;\n        overflow-y: auto;\n        padding: 8px;\n        background: var(--surface-input);\n        border-radius: var(--radius-sm);\n    }\n\n    .step-detail-line {\n        margin: 0 0 4px 0;\n        padding-left: 8px;\n        border-left: 0.5px solid var(--border-default);\n    }\n\n    .step-detail-line:empty {\n        display: none;\n    }\n\n    .interrupts-section {\n        margin-top: 20px;\n        padding-top: 16px;\n        border-top: 0.5px solid var(--border-default);\n    }\n\n    .interrupts-section h5 {\n        color: var(--text-primary);\n        font-weight: 600;\n        font-size: 1.15rem;\n        margin: 0 0 12px 0;\n    }\n\n    .interrupt-options {\n        display: flex;\n        flex-direction: column;\n        gap: 8px;\n    }\n\n    .interrupt-option {\n        display: flex;\n        gap: 12px;\n        padding: 8px;\n        background: var(--surface-input);\n        border: 0.5px solid var(--border-default);\n        border-radius: var(--radius-md);\n        cursor: pointer;\n        transition: all 0.2s;\n    }\n\n    .interrupt-option:hover {\n        background: var(--surface-hover);\n    }\n\n    .interrupt-card-preview img {\n        width: 60px;\n        border-radius: var(--radius-sm);\n    }\n\n    .interrupt-info {\n        display: flex;\n        flex-direction: column;\n        gap: 2px;\n    }\n\n    .interrupt-info .card-name {\n        color: var(--text-primary);\n        font-weight: bold;\n    }\n\n    .interrupt-info .card-location {\n        color: var(--text-tertiary);\n        font-size: 0.85rem;\n    }\n\n    .interrupt-info .ability-text {\n        color: var(--text-secondary);\n        font-size: 0.85rem;\n        margin: 4px 0 0 0;\n    }\n\n    .panel-actions {\n        display: flex;\n        justify-content: center;\n    }\n\n    .continue-button {\n        background: var(--surface-active);\n        color: var(--text-primary);\n        border: none;\n        border-radius: var(--radius-md);\n        padding: 12px 32px;\n        font-size: 1.1rem;\n        font-weight: bold;\n        cursor: pointer;\n        display: flex;\n        align-items: center;\n        gap: 8px;\n        transition: all 0.2s;\n    }\n\n    .continue-button:hover {\n        background: var(--surface-hover);\n    }\n\n    .continue-arrow {\n        font-size: 1.3rem;\n    }\n\n    .encounter-cards-section {\n        margin: 16px 0;\n        padding: 16px;\n        background: var(--color-danger-bg);\n        border: 0.5px solid var(--color-danger-border);\n        border-radius: var(--radius-md);\n    }\n\n    .encounter-card {\n        position: relative;\n        text-align: center;\n    }\n\n    /* Hoverable card shared styles */\n    .hoverable-card {\n        cursor: pointer;\n        transition: transform 0.2s ease, box-shadow 0.2s ease;\n    }\n\n    .hoverable-card:hover {\n        transform: scale(1.05);\n        z-index: 10;\n    }\n\n    .hoverable-card:hover .encounter-image,\n    .hoverable-card:hover .boost-image {\n        box-shadow: 0 8px 24px rgba(0, 0, 0, 0.5);\n        border-color: var(--border-default);\n    }\n\n    .encounter-image {\n        max-width: 140px;\n        max-height: 195px;\n        border-radius: var(--radius-md);\n        box-shadow: 0 4px 12px rgba(0, 0, 0, 0.4);\n        border: 0.5px solid var(--color-danger-border);\n        transition: box-shadow 0.2s ease, border-color 0.2s ease;\n    }\n\n    .encounter-fallback {\n        width: 140px;\n        height: 195px;\n        background: var(--color-danger-bg);\n        border: 0.5px solid var(--color-danger-border);\n        border-radius: var(--radius-md);\n        display: flex;\n        flex-direction: column;\n        justify-content: center;\n        align-items: center;\n        padding: 12px;\n    }\n\n    .encounter-fallback .card-name {\n        color: var(--color-danger);\n        font-weight: bold;\n        font-size: 1rem;\n        text-align: center;\n        margin-bottom: 4px;\n    }\n\n    .encounter-fallback .card-type {\n        color: var(--text-tertiary);\n        font-size: 0.8rem;\n    }\n\n    .surge-badge {\n        position: absolute;\n        bottom: -8px;\n        left: 50%;\n        transform: translateX(-50%);\n        background: var(--color-warning-bg);\n        color: var(--color-warning);\n        padding: 4px 12px;\n        border-radius: var(--radius-md);\n        font-size: 0.75rem;\n        font-weight: bold;\n    }\n\n    .cancelled-badge {\n        position: absolute;\n        bottom: -8px;\n        left: 50%;\n        transform: translateX(-50%);\n        background: var(--color-success-bg, rgba(52, 199, 89, 0.15));\n        color: var(--color-success, #34c759);\n        padding: 4px 12px;\n        border-radius: var(--radius-md);\n        font-size: 0.75rem;\n        font-weight: bold;\n        white-space: nowrap;\n    }\n\n    .boost-cards-section {\n        margin: 16px 0 0 0;\n        padding: 12px;\n        background: var(--surface-input);\n        border: 0.5px solid var(--color-warning-border);\n        border-radius: var(--radius-md);\n    }\n\n    .boost-header {\n        color: var(--text-primary);\n        font-weight: 600;\n        font-size: 0.95rem;\n        margin: 0 0 10px 0;\n        text-align: center;\n    }\n\n    .boost-card {\n        position: relative;\n        text-align: center;\n    }\n\n    .boost-image {\n        max-width: 120px;\n        max-height: 168px;\n        border-radius: var(--radius-md);\n        box-shadow: 0 4px 12px rgba(0, 0, 0, 0.4);\n        border: 0.5px solid var(--color-warning-border);\n        transition: box-shadow 0.2s ease, border-color 0.2s ease;\n    }\n\n    .boost-fallback {\n        width: 120px;\n        height: 168px;\n        background: var(--surface-input);\n        border: 0.5px solid var(--color-warning-border);\n        border-radius: var(--radius-md);\n        display: flex;\n        flex-direction: column;\n        justify-content: center;\n        align-items: center;\n        padding: 10px;\n    }\n\n    .boost-fallback .card-name {\n        color: var(--color-warning);\n        font-weight: bold;\n        font-size: 0.85rem;\n        text-align: center;\n    }\n\n    .boost-icons-badge {\n        position: absolute;\n        bottom: -6px;\n        left: 50%;\n        transform: translateX(-50%);\n        background: var(--color-warning-bg);\n        color: var(--color-warning);\n        padding: 2px 8px;\n        border-radius: var(--radius-sm);\n        font-size: 0.8rem;\n        font-weight: bold;\n        white-space: nowrap;\n    }\n\n    .boost-star {\n        color: var(--color-warning);\n    }\n\n    .boost-zero {\n        font-size: 0.75rem;\n    }\n\n    .boost-ability-badge {\n        position: absolute;\n        top: -6px;\n        right: -6px;\n        background: var(--color-danger-bg);\n        color: var(--color-danger);\n        width: 22px;\n        height: 22px;\n        border-radius: 50%;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        font-size: 0.75rem;\n        cursor: help;\n    }\n</style>");
	}

	private void ShowCardPreview(EncounterCardDto card)
	{
		hoveredCardName = card.Name;
		hoveredCardImageUrl = card.ImageUrl;
		hoveredCardType = card.CardType;
		hoveredCardHasSurge = card.HasSurge;
	}

	private void ShowBoostCardPreview(BoostCardDto card)
	{
		hoveredCardName = card.Name;
		hoveredCardImageUrl = card.ImageUrl;
		hoveredCardType = $"Boost ({card.BoostIcons} icons)";
		hoveredCardHasSurge = card.HasSurge;
	}

	private void ShowInterruptCardPreview(InterruptOptionDto interrupt)
	{
		hoveredCardName = interrupt.SourceCardName;
		hoveredCardImageUrl = interrupt.ImageUrl;
		hoveredCardType = interrupt.SourceLocation;
		hoveredCardHasSurge = false;
	}

	private void HideCardPreview()
	{
		hoveredCardName = null;
		hoveredCardImageUrl = null;
		hoveredCardType = null;
		hoveredCardHasSurge = false;
	}

	private string GetStepBadge()
	{
		return PendingDecision?.VillainPhaseStepType switch
		{
			"PlaceThreat" => "1/5",
			"VillainActivates" => "2/5",
			"MinionActivates" => "3/5",
			"DealEncounterCard" => "4/5",
			"EncounterCardRevealed" => "4/5",
			"VillainPhaseComplete" => "5/5",
			_ => "",
		};
	}

	private async Task OnContinueClicked()
	{
		await OnContinue.InvokeAsync();
	}

	private async Task OnInterruptSelected(string interruptId)
	{
		await OnInterrupt.InvokeAsync(interruptId);
	}
}
