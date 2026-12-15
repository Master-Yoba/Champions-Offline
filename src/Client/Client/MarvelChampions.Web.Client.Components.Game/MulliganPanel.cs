using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Game;

public class MulliganPanel : ComponentBase
{
	private List<Guid> selectedCardUniqueIds = new List<Guid>();

	private CardDto? hoveredCard;

	[Parameter]
	public PendingDecisionDto? PendingDecision { get; set; }

	[Parameter]
	public List<CardDto>? Hand { get; set; }

	[Parameter]
	public EventCallback<List<string>> OnMulligan { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (PendingDecision != null && PendingDecision.DecisionType == "Mulligan")
		{
			__builder.OpenElement(0, "div");
			__builder.AddAttribute(1, "class", "mulligan-overlay");
			__builder.OpenElement(2, "div");
			__builder.AddAttribute(3, "class", "mulligan-panel");
			__builder.AddMarkupContent(4, "<div class=\"panel-header\"><h3 class=\"phase-title\">Mulligan Phase</h3></div>\n\n            ");
			__builder.OpenElement(5, "div");
			__builder.AddAttribute(6, "class", "panel-content");
			__builder.OpenElement(7, "p");
			__builder.AddAttribute(8, "class", "mulligan-prompt");
			__builder.AddContent(9, PendingDecision.Prompt);
			__builder.CloseElement();
			__builder.AddMarkupContent(10, "\n\n                ");
			__builder.OpenElement(11, "div");
			__builder.AddAttribute(12, "class", "mulligan-instructions");
			__builder.AddMarkupContent(13, "<p>Click cards to select them for mulligan. Selected cards are discarded and you'll draw that many new cards.</p>");
			if (selectedCardUniqueIds.Count > 1)
			{
				__builder.OpenElement(14, "p");
				__builder.AddAttribute(15, "class", "mulligan-order-hint");
				__builder.AddMarkupContent(16, "They're discarded in the order you picked them — ");
				__builder.OpenElement(17, "strong");
				__builder.AddContent(18, LastSelectedName());
				__builder.CloseElement();
				__builder.AddContent(19, " ends up on top. Click a card again to deselect and re-pick.");
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(20, "\n\n                ");
			__builder.OpenElement(21, "div");
			__builder.AddAttribute(22, "class", "hand-display");
			if (Hand == null || Hand.Count == 0)
			{
				__builder.AddMarkupContent(23, "<p class=\"no-hand-message\">Loading hand...</p>");
			}
			foreach (CardDto card in Hand ?? new List<CardDto>())
			{
				__builder.OpenElement(24, "div");
				__builder.AddAttribute(25, "class", "mulligan-card " + (IsCardSelected(card) ? "selected" : ""));
				__builder.AddAttribute(26, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					ToggleCardSelection(card);
				}));
				__builder.AddAttribute(27, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					ShowPreview(card);
				}));
				__builder.AddAttribute(28, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)HidePreview));
				if (!string.IsNullOrEmpty(card.ImageUrl))
				{
					__builder.OpenElement(29, "img");
					__builder.AddAttribute(30, "src", card.ImageUrl);
					__builder.AddAttribute(31, "alt", card.Name);
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(32, "div");
					__builder.AddAttribute(33, "class", "card-placeholder");
					__builder.OpenElement(34, "span");
					__builder.AddContent(35, card.Name);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				if (IsCardSelected(card))
				{
					__builder.AddMarkupContent(36, "<div class=\"selected-indicator\">MULLIGAN</div>");
					if (selectedCardUniqueIds.Count > 1)
					{
						__builder.OpenElement(37, "div");
						__builder.AddAttribute(38, "class", "selection-order-badge");
						__builder.AddAttribute(39, "title", "Discarded " + Ordinal(SelectionIndex(card)) + ". The last one discarded ends up on top of the pile");
						__builder.AddContent(40, SelectionIndex(card));
						__builder.CloseElement();
					}
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(41, "\n\n                ");
			__builder.OpenElement(42, "div");
			__builder.AddAttribute(43, "class", "selection-summary");
			if (selectedCardUniqueIds.Count > 0)
			{
				__builder.OpenElement(44, "p");
				__builder.AddContent(45, selectedCardUniqueIds.Count);
				__builder.AddContent(46, " card(s) selected for mulligan");
				__builder.CloseElement();
			}
			else
			{
				__builder.AddMarkupContent(47, "<p>No cards selected — you'll keep this hand</p>");
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(48, "\n\n            ");
			__builder.OpenElement(49, "div");
			__builder.AddAttribute(50, "class", "panel-actions");
			if (selectedCardUniqueIds.Count > 0)
			{
				__builder.OpenElement(51, "button");
				__builder.AddAttribute(52, "class", "mulligan-button");
				__builder.AddAttribute(53, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)SubmitMulligan));
				__builder.AddMarkupContent(54, "\n                        Mulligan ");
				__builder.AddContent(55, selectedCardUniqueIds.Count);
				__builder.AddMarkupContent(56, " Card(s)\n                    ");
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(57, "button");
				__builder.AddAttribute(58, "class", "keep-button");
				__builder.AddAttribute(59, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)SubmitMulligan));
				__builder.AddMarkupContent(60, "\n                        Keep Hand\n                    ");
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(61, "\n        \n        ");
			__builder.OpenComponent<GameCardPreview>(62);
			__builder.AddComponentParameter(63, "Card", RuntimeHelpers.TypeCheck(hoveredCard));
			__builder.AddComponentParameter(64, "IsVisible", RuntimeHelpers.TypeCheck(hoveredCard != null));
			__builder.CloseComponent();
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(65, "<style>\n    .mulligan-overlay {\n        position: fixed;\n        top: 0;\n        left: 0;\n        right: 0;\n        bottom: 0;\n        background: rgba(0, 0, 0, 0.3);\n        display: flex;\n        justify-content: flex-end;\n        align-items: stretch;\n        z-index: 1000;\n        animation: fadeIn 0.2s ease-out;\n    }\n\n    @keyframes fadeIn {\n        from { opacity: 0; }\n        to { opacity: 1; }\n    }\n\n    .mulligan-panel {\n        background: var(--surface-base);\n        border-left: 1px solid var(--border-default);\n        border-radius: 0;\n        box-shadow: -8px 0 24px rgba(0, 0, 0, 0.3);\n        font-family: var(--font-system);\n        padding: 24px;\n        width: 480px;\n        max-width: 100vw;\n        height: 100%;\n        overflow-y: auto;\n        animation: slideInRight 0.25s cubic-bezier(0.32, 0.72, 0, 1);\n    }\n\n    @keyframes slideInRight {\n        from { transform: translateX(100%); }\n        to { transform: translateX(0); }\n    }\n\n    @keyframes panelIn {\n        from {\n            opacity: 0;\n            transform: translateY(12px) scale(0.98);\n        }\n        to {\n            opacity: 1;\n            transform: none;\n        }\n    }\n\n    .panel-header {\n        text-align: center;\n        margin-bottom: 16px;\n        padding-bottom: 12px;\n        border-bottom: 0.5px solid var(--border-default);\n    }\n\n    .phase-title {\n        color: var(--text-primary);\n        margin: 0;\n        font-size: 1.15rem;\n        font-weight: 600;\n        letter-spacing: -0.01em;\n    }\n\n    .panel-content {\n        margin-bottom: 20px;\n    }\n\n    .mulligan-prompt {\n        color: var(--text-primary);\n        text-align: center;\n        font-size: 1.1rem;\n        margin-bottom: 12px;\n    }\n\n    .mulligan-instructions {\n        color: var(--text-tertiary);\n        text-align: center;\n        font-size: 0.9rem;\n        margin-bottom: 20px;\n    }\n\n    .mulligan-instructions p {\n        margin: 0;\n    }\n\n    .hand-display {\n        display: flex;\n        flex-wrap: wrap;\n        gap: 12px;\n        justify-content: center;\n        padding: 16px;\n        background: var(--surface-input);\n        border-radius: var(--radius-md);\n    }\n\n    .mulligan-card {\n        position: relative;\n        width: 120px;\n        cursor: pointer;\n        transition: border-color 0.15s ease, transform 0.15s ease;\n        border-radius: var(--radius-md);\n        overflow: hidden;\n        border: 0.5px solid var(--border-default);\n    }\n\n    .mulligan-card:hover {\n        transform: translateY(-4px);\n        border-color: var(--border-prominent);\n    }\n\n    .mulligan-card.selected {\n        border-color: var(--color-danger-border);\n        transform: translateY(-8px);\n    }\n\n    .mulligan-card img {\n        width: 100%;\n        display: block;\n    }\n\n    .card-placeholder {\n        width: 100%;\n        height: 168px;\n        background: var(--surface-input);\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        text-align: center;\n        padding: 8px;\n        color: var(--text-tertiary);\n    }\n\n    .selected-indicator {\n        position: absolute;\n        top: 50%;\n        left: 50%;\n        transform: translate(-50%, -50%);\n        background: var(--color-danger-bg);\n        color: var(--color-danger);\n        border: 0.5px solid var(--color-danger-border);\n        padding: 8px 16px;\n        border-radius: var(--radius-sm);\n        font-weight: 600;\n        font-size: 0.85rem;\n    }\n\n    /* Discard order: 1 is discarded first, the highest number ends up on top. */\n    .selection-order-badge {\n        position: absolute;\n        top: 6px;\n        right: 6px;\n        min-width: 22px;\n        height: 22px;\n        padding: 0 5px;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        background: var(--color-danger);\n        color: #fff;\n        border-radius: 999px;\n        font-weight: 700;\n        font-size: 0.8rem;\n        line-height: 1;\n        box-shadow: 0 1px 4px rgba(0, 0, 0, 0.5);\n    }\n\n    .mulligan-order-hint {\n        font-size: 0.85rem;\n        color: var(--text-tertiary);\n        margin-top: 6px;\n    }\n\n    .selection-summary {\n        text-align: center;\n        color: var(--text-tertiary);\n        margin-top: 16px;\n    }\n\n    .selection-summary p {\n        margin: 0;\n    }\n\n    .panel-actions {\n        display: flex;\n        gap: 16px;\n        justify-content: center;\n        /* Pin to the bottom of the scrolling panel so the Mulligan /\n         * Keep Hand buttons are always reachable, regardless of how\n         * many cards the user has scrolled past. */\n        position: sticky;\n        bottom: -24px;\n        margin: 24px -24px -24px;\n        padding: 16px 24px calc(24px + var(--safe-bottom, 0px));\n        background: var(--surface-base);\n        border-top: 0.5px solid var(--border-default);\n        box-shadow: 0 -8px 16px -8px rgba(0, 0, 0, 0.4);\n        z-index: 10;\n    }\n\n    .mulligan-button, .keep-button {\n        padding: 12px 32px;\n        border-radius: var(--radius-md);\n        font-size: 1.1rem;\n        font-weight: 500;\n        cursor: pointer;\n        transition: background 0.15s ease;\n        border: none;\n    }\n\n    .mulligan-button {\n        background: var(--color-danger-bg);\n        color: var(--color-danger);\n        border: 0.5px solid var(--color-danger-border);\n    }\n\n    .mulligan-button:hover {\n        background: rgba(255, 255, 255, 0.18);\n    }\n\n    .keep-button {\n        background: var(--color-success-bg);\n        color: var(--color-success);\n        border: 0.5px solid var(--color-success-border);\n    }\n\n    .keep-button:hover {\n        background: rgba(255, 255, 255, 0.18);\n    }\n\n    /* Mobile bottom-sheet: same treatment as CardChoicePanel on ≤767px.\n     * The desktop side-rail covers the whole screen on mobile AND the\n     * panel's bottom (with action buttons) ends up below the visible\n     * viewport on phones where the URL bar eats vertical space. Bottom\n     * sheet leaves the board visible and uses sane safe-area padding. */\n    @media (max-width: 767px) {\n        .mulligan-overlay {\n            background: rgba(0, 0, 0, 0.55);\n            align-items: flex-end;\n            justify-content: stretch;\n        }\n\n        .mulligan-panel {\n            width: 100%;\n            max-width: 100vw;\n            height: auto;\n            max-height: 85vh;\n            border-radius: 16px 16px 0 0;\n            border-left: none;\n            border-top: 0.5px solid var(--border-default);\n            box-shadow: 0 -8px 32px rgba(0, 0, 0, 0.5);\n            padding: 28px 16px 16px;\n            animation: mulligan-slide-up 0.28s cubic-bezier(0.22, 1, 0.36, 1);\n        }\n\n        /* Grip handle */\n        .mulligan-panel::before {\n            content: '';\n            position: absolute;\n            top: 8px;\n            left: 50%;\n            transform: translateX(-50%);\n            width: 44px;\n            height: 4px;\n            border-radius: 2px;\n            background: rgba(255, 255, 255, 0.22);\n            pointer-events: none;\n        }\n\n        /* Sticky actions extended to the sheet edges + safe-area */\n        .panel-actions {\n            margin: 16px -16px -16px;\n            padding: 12px 16px calc(12px + var(--safe-bottom, 0px));\n        }\n\n        /* Smaller cards so more fit per row at narrow widths */\n        .mulligan-card {\n            width: 96px;\n        }\n\n        .hand-display {\n            gap: 8px;\n            padding: 12px;\n        }\n\n        .phase-title {\n            font-size: 1rem;\n        }\n\n        .mulligan-prompt {\n            font-size: 0.95rem;\n        }\n\n        @keyframes mulligan-slide-up {\n            from { transform: translateY(100%); }\n            to   { transform: translateY(0); }\n        }\n    }\n</style>");
	}

	private bool IsCardSelected(CardDto card)
	{
		return selectedCardUniqueIds.Contains(card.UniqueId);
	}

	private int SelectionIndex(CardDto card)
	{
		return selectedCardUniqueIds.IndexOf(card.UniqueId) + 1;
	}

	private string LastSelectedName()
	{
		Guid lastId = selectedCardUniqueIds.LastOrDefault();
		return Hand?.FirstOrDefault((CardDto c) => c.UniqueId == lastId)?.Name ?? "the last card you pick";
	}

	private static string Ordinal(int n)
	{
		return n switch
		{
			1 => "1st",
			2 => "2nd",
			3 => "3rd",
			_ => $"{n}th",
		};
	}

	private void ToggleCardSelection(CardDto card)
	{
		if (!(card.UniqueId == Guid.Empty))
		{
			if (selectedCardUniqueIds.Contains(card.UniqueId))
			{
				selectedCardUniqueIds.Remove(card.UniqueId);
			}
			else
			{
				selectedCardUniqueIds.Add(card.UniqueId);
			}
		}
	}

	private async Task SubmitMulligan()
	{
		List<string> arg = (from id in selectedCardUniqueIds
			where Hand?.Any((CardDto c) => c.UniqueId == id) ?? false
			select id.ToString()).ToList();
		await OnMulligan.InvokeAsync(arg);
		selectedCardUniqueIds.Clear();
	}

	private void ShowPreview(CardDto card)
	{
		hoveredCard = card;
	}

	private void HidePreview()
	{
		hoveredCard = null;
	}
}
