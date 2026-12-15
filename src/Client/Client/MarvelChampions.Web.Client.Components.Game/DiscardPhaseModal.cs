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

public class DiscardPhaseModal : ComponentBase
{
	private HashSet<Guid> selectedCardUniqueIds = new HashSet<Guid>();

	private CardDto? hoveredCard;

	private bool isDiscarding;

	private bool isKeeping;

	private bool isClosing;

	[Parameter]
	public bool IsVisible { get; set; }

	[Parameter]
	public List<CardDto>? Hand { get; set; }

	[Parameter]
	public int HandSizeLimit { get; set; } = 6;

	[Parameter]
	public EventCallback<List<string>> OnDiscard { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (IsVisible && Hand != null && Hand.Count > 0)
		{
			__builder.OpenElement(0, "div");
			__builder.AddAttribute(1, "class", "discard-overlay " + (isClosing ? "closing" : ""));
			__builder.OpenElement(2, "div");
			__builder.AddAttribute(3, "class", "discard-panel");
			__builder.AddMarkupContent(4, "<div class=\"panel-header\"><h3 class=\"phase-title\">End of Turn - Discard Phase</h3></div>\n\n            ");
			__builder.OpenElement(5, "div");
			__builder.AddAttribute(6, "class", "panel-content");
			__builder.AddMarkupContent(7, "<p class=\"discard-prompt\">Discard any cards you don't want before drawing up to your hand size.</p>\n\n                ");
			__builder.AddMarkupContent(8, "<div class=\"discard-instructions\"><p>Click cards to select them for discard. Selected cards will be removed from your hand.</p></div>\n\n                ");
			__builder.OpenElement(9, "div");
			__builder.AddAttribute(10, "class", "hand-display");
			foreach (CardDto card in Hand)
			{
				bool flag = IsCardSelected(card);
				bool flag2 = isDiscarding & flag;
				bool flag3 = isKeeping && !flag;
				__builder.OpenElement(11, "div");
				__builder.AddAttribute(12, "class", "discard-card " + (flag ? "selected" : "") + " " + (flag2 ? "discarding" : "") + " " + (flag3 ? "keeping" : ""));
				__builder.AddAttribute(13, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					ToggleCardSelection(card);
				}));
				__builder.AddAttribute(14, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					ShowPreview(card);
				}));
				__builder.AddAttribute(15, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)HidePreview));
				if (!string.IsNullOrEmpty(card.ImageUrl))
				{
					__builder.OpenElement(16, "img");
					__builder.AddAttribute(17, "src", card.ImageUrl);
					__builder.AddAttribute(18, "alt", card.Name);
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(19, "div");
					__builder.AddAttribute(20, "class", "card-placeholder");
					__builder.OpenElement(21, "div");
					__builder.AddAttribute(22, "class", "card-cost");
					__builder.AddContent(23, card.Cost);
					__builder.CloseElement();
					__builder.AddMarkupContent(24, "\n                                    ");
					__builder.OpenElement(25, "span");
					__builder.AddAttribute(26, "class", "card-name");
					__builder.AddContent(27, card.Name);
					__builder.CloseElement();
					__builder.AddMarkupContent(28, "\n                                    ");
					__builder.OpenElement(29, "span");
					__builder.AddAttribute(30, "class", "card-type");
					__builder.AddContent(31, card.Type);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				if (flag)
				{
					__builder.AddMarkupContent(32, "<div class=\"selected-indicator\">DISCARD</div>");
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(33, "\n\n                ");
			__builder.OpenElement(34, "div");
			__builder.AddAttribute(35, "class", "selection-summary");
			__builder.OpenElement(36, "div");
			__builder.AddAttribute(37, "class", "summary-item keeping");
			__builder.AddMarkupContent(38, "<span class=\"summary-icon\">&#10003;</span>\n                        ");
			__builder.OpenElement(39, "span");
			__builder.AddAttribute(40, "class", "summary-count");
			__builder.AddContent(41, Hand.Count - selectedCardUniqueIds.Count);
			__builder.CloseElement();
			__builder.AddMarkupContent(42, "\n                        ");
			__builder.AddMarkupContent(43, "<span class=\"summary-label\">Keeping</span>");
			__builder.CloseElement();
			__builder.AddMarkupContent(44, "\n                    ");
			__builder.AddMarkupContent(45, "<div class=\"summary-divider\">|</div>\n                    ");
			__builder.OpenElement(46, "div");
			__builder.AddAttribute(47, "class", "summary-item discarding");
			__builder.AddMarkupContent(48, "<span class=\"summary-icon\">&#10005;</span>\n                        ");
			__builder.OpenElement(49, "span");
			__builder.AddAttribute(50, "class", "summary-count " + ((selectedCardUniqueIds.Count > 0) ? "has-selection" : ""));
			__builder.AddContent(51, selectedCardUniqueIds.Count);
			__builder.CloseElement();
			__builder.AddMarkupContent(52, "\n                        ");
			__builder.AddMarkupContent(53, "<span class=\"summary-label\">Discarding</span>");
			__builder.CloseElement();
			__builder.AddMarkupContent(54, "\n                    ");
			__builder.AddMarkupContent(55, "<div class=\"summary-divider\">|</div>\n                    ");
			__builder.OpenElement(56, "div");
			__builder.AddAttribute(57, "class", "summary-item limit");
			__builder.AddMarkupContent(58, "<span class=\"summary-label\">Hand Limit:</span>\n                        ");
			__builder.OpenElement(59, "span");
			__builder.AddAttribute(60, "class", "summary-count");
			__builder.AddContent(61, HandSizeLimit);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(62, "\n\n            ");
			__builder.OpenElement(63, "div");
			__builder.AddAttribute(64, "class", "panel-actions");
			if (selectedCardUniqueIds.Count > 0)
			{
				__builder.OpenElement(65, "button");
				__builder.AddAttribute(66, "class", "discard-button");
				__builder.AddAttribute(67, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ConfirmDiscard));
				__builder.AddAttribute(68, "disabled", isDiscarding);
				if (isDiscarding)
				{
					__builder.AddMarkupContent(69, "<span>Discarding...</span>");
				}
				else
				{
					__builder.OpenElement(70, "span");
					__builder.AddContent(71, "Discard ");
					__builder.AddContent(72, selectedCardUniqueIds.Count);
					__builder.AddMarkupContent(73, " Card(s) & Continue");
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.OpenElement(74, "button");
			__builder.AddAttribute(75, "class", "skip-button");
			__builder.AddAttribute(76, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)SkipDiscard));
			__builder.AddAttribute(77, "disabled", isDiscarding || isKeeping);
			if (isKeeping)
			{
				__builder.AddMarkupContent(78, "<span>Continuing...</span>");
			}
			else
			{
				__builder.AddMarkupContent(79, "<span>Keep All & Continue</span>");
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(80, "\n\n        ");
			__builder.OpenComponent<GameCardPreview>(81);
			__builder.AddComponentParameter(82, "Card", RuntimeHelpers.TypeCheck(hoveredCard));
			__builder.AddComponentParameter(83, "IsVisible", RuntimeHelpers.TypeCheck(hoveredCard != null));
			__builder.CloseComponent();
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(84, "<style>\n    .discard-overlay {\n        position: fixed;\n        top: 0;\n        left: 0;\n        right: 0;\n        bottom: 0;\n        background: rgba(0, 0, 0, 0.6);\n        backdrop-filter: blur(20px);\n        -webkit-backdrop-filter: blur(20px);\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        z-index: 1000;\n        animation: fadeIn 0.25s ease-out;\n    }\n\n    .discard-overlay.closing {\n        animation: fadeOut 0.2s ease-out forwards;\n    }\n\n    @keyframes fadeIn {\n        from { opacity: 0; }\n        to { opacity: 1; }\n    }\n\n    @keyframes fadeOut {\n        from { opacity: 1; }\n        to { opacity: 0; }\n    }\n\n    .discard-panel {\n        background: var(--surface-base);\n        border: 0.5px solid var(--border-default);\n        border-radius: var(--radius-lg);\n        box-shadow: var(--shadow-panel);\n        font-family: var(--font-system);\n        padding: 24px;\n        max-width: 70vw;\n        max-height: 90vh;\n        overflow-y: auto;\n        animation: panelIn 0.25s ease-out;\n        margin-right: 20px;\n    }\n\n    @keyframes panelIn {\n        from {\n            opacity: 0;\n            transform: translateY(12px) scale(0.98);\n        }\n        to {\n            opacity: 1;\n            transform: none;\n        }\n    }\n\n    .panel-header {\n        text-align: center;\n        margin-bottom: 16px;\n        padding-bottom: 12px;\n        border-bottom: 0.5px solid var(--border-default);\n    }\n\n    .phase-title {\n        color: var(--text-primary);\n        margin: 0;\n        font-size: 1.15rem;\n        font-weight: 600;\n        letter-spacing: -0.01em;\n    }\n\n    .panel-content {\n        margin-bottom: 20px;\n    }\n\n    .discard-prompt {\n        color: var(--text-primary);\n        text-align: center;\n        font-size: 1.1rem;\n        margin-bottom: 8px;\n    }\n\n    .discard-instructions {\n        color: var(--text-tertiary);\n        text-align: center;\n        font-size: 0.9rem;\n        margin-bottom: 20px;\n    }\n\n    .discard-instructions p {\n        margin: 0;\n    }\n\n    .hand-display {\n        display: flex;\n        flex-wrap: wrap;\n        gap: 12px;\n        justify-content: center;\n        padding: 20px;\n        background: var(--surface-input);\n        border-radius: var(--radius-md);\n        min-height: 200px;\n    }\n\n    .discard-card {\n        position: relative;\n        width: 120px;\n        cursor: pointer;\n        transition: transform 0.15s ease, border-color 0.15s ease;\n        border-radius: var(--radius-md);\n        overflow: hidden;\n        border: 0.5px solid var(--border-default);\n    }\n\n    .discard-card:hover {\n        transform: translateY(-8px);\n        border-color: var(--border-prominent);\n    }\n\n    .discard-card.selected {\n        border-color: var(--color-danger-border);\n        transform: translateY(-12px);\n    }\n\n    .discard-card.selected:hover {\n    }\n\n    .discard-card.discarding {\n        animation: flyToDiscard 0.4s ease-in forwards;\n        pointer-events: none;\n    }\n\n    @keyframes flyToDiscard {\n        0% {\n            transform: translateY(-12px);\n            opacity: 1;\n        }\n        100% {\n            transform: translate(-150px, 250px) scale(0.4) rotate(-20deg);\n            opacity: 0;\n        }\n    }\n\n    .discard-card.keeping {\n        animation: keepConfirm 0.35s ease;\n    }\n\n    @keyframes keepConfirm {\n        0%, 100% {\n            border-color: var(--border-default);\n        }\n        50% {\n            border-color: var(--color-success-border);\n        }\n    }\n\n    .discard-card img {\n        width: 100%;\n        display: block;\n    }\n\n    .card-placeholder {\n        width: 100%;\n        height: 168px;\n        background: var(--surface-input);\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        justify-content: center;\n        text-align: center;\n        padding: 10px;\n        gap: 6px;\n    }\n\n    .card-placeholder .card-cost {\n        width: 32px;\n        height: 32px;\n        background: var(--surface-input);\n        border: 0.5px solid var(--border-default);\n        border-radius: 50%;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        font-weight: 600;\n        font-size: 1rem;\n        color: var(--text-primary);\n    }\n\n    .card-placeholder .card-name {\n        color: var(--text-primary);\n        font-size: 0.8rem;\n        font-weight: 600;\n        line-height: 1.2;\n    }\n\n    .card-placeholder .card-type {\n        color: var(--text-tertiary);\n        font-size: 0.7rem;\n    }\n\n    .selected-indicator {\n        position: absolute;\n        top: 50%;\n        left: 50%;\n        transform: translate(-50%, -50%);\n        background: var(--color-danger-bg);\n        color: var(--color-danger);\n        border: 0.5px solid var(--color-danger-border);\n        padding: 8px 16px;\n        border-radius: var(--radius-sm);\n        font-weight: 600;\n        font-size: 0.85rem;\n        letter-spacing: 0.04em;\n        animation: badgeAppear 0.2s ease-out;\n    }\n\n    @keyframes badgeAppear {\n        from {\n            opacity: 0;\n            transform: translate(-50%, -50%) scale(0.5);\n        }\n        to {\n            opacity: 1;\n            transform: translate(-50%, -50%) scale(1);\n        }\n    }\n\n    .selection-summary {\n        display: flex;\n        justify-content: center;\n        align-items: center;\n        gap: 20px;\n        margin-top: 20px;\n        padding: 12px 24px;\n        background: var(--surface-input);\n        border-radius: var(--radius-md);\n    }\n\n    .summary-item {\n        display: flex;\n        align-items: center;\n        gap: 8px;\n    }\n\n    .summary-icon {\n        font-size: 1rem;\n        font-weight: 600;\n    }\n\n    .summary-item.keeping .summary-icon {\n        color: var(--color-success);\n    }\n\n    .summary-item.discarding .summary-icon {\n        color: var(--color-danger);\n    }\n\n    .summary-count {\n        font-size: 1.3rem;\n        font-weight: 600;\n        color: var(--text-primary);\n        transition: color 0.15s ease;\n    }\n\n    .summary-count.has-selection {\n        color: var(--color-danger);\n    }\n\n    .summary-label {\n        color: var(--text-tertiary);\n        font-size: 0.9rem;\n    }\n\n    .summary-divider {\n        color: var(--text-quaternary);\n        font-size: 1.2rem;\n    }\n\n    .panel-actions {\n        display: flex;\n        gap: 16px;\n        justify-content: center;\n    }\n\n    .discard-button, .skip-button {\n        padding: 14px 32px;\n        border-radius: var(--radius-md);\n        font-size: 1.1rem;\n        font-weight: 500;\n        cursor: pointer;\n        transition: background 0.15s ease;\n        border: none;\n        min-width: 180px;\n    }\n\n    .discard-button {\n        background: var(--color-danger-bg);\n        color: var(--color-danger);\n        border: 0.5px solid var(--color-danger-border);\n    }\n\n    .discard-button:hover:not(:disabled) {\n        background: rgba(255, 255, 255, 0.18);\n    }\n\n    .discard-button:disabled {\n        opacity: 0.7;\n        cursor: not-allowed;\n    }\n\n    .skip-button {\n        background: var(--color-success-bg);\n        color: var(--color-success);\n        border: 0.5px solid var(--color-success-border);\n    }\n\n    .skip-button:hover:not(:disabled) {\n        background: rgba(255, 255, 255, 0.18);\n    }\n\n    .skip-button:disabled {\n        opacity: 0.7;\n        cursor: not-allowed;\n    }\n</style>");
	}

	protected override void OnParametersSet()
	{
		if ((!IsVisible || isDiscarding || isKeeping) && !IsVisible)
		{
			selectedCardUniqueIds.Clear();
			isDiscarding = false;
			isKeeping = false;
			isClosing = false;
		}
	}

	private bool IsCardSelected(CardDto card)
	{
		return selectedCardUniqueIds.Contains(card.UniqueId);
	}

	private void ToggleCardSelection(CardDto card)
	{
		if (!isDiscarding && !isKeeping && !(card.UniqueId == Guid.Empty))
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

	private async Task ConfirmDiscard()
	{
		if (selectedCardUniqueIds.Count != 0 && !isDiscarding)
		{
			isDiscarding = true;
			StateHasChanged();
			await Task.Delay(450);
			isClosing = true;
			StateHasChanged();
			await Task.Delay(200);
			List<string> arg = Hand?.Where((CardDto c) => selectedCardUniqueIds.Contains(c.UniqueId)).Select((CardDto c) => c.CardId ?? c.UniqueId.ToString()).Where((string id) => !string.IsNullOrEmpty(id))
				.ToList() ?? new List<string>();
			selectedCardUniqueIds.Clear();
			isDiscarding = false;
			isClosing = false;
			if (OnDiscard.HasDelegate)
			{
				await OnDiscard.InvokeAsync(arg);
			}
		}
	}

	private async Task SkipDiscard()
	{
		if (!isDiscarding && !isKeeping)
		{
			isKeeping = true;
			StateHasChanged();
			await Task.Delay(350);
			isClosing = true;
			StateHasChanged();
			await Task.Delay(200);
			selectedCardUniqueIds.Clear();
			isKeeping = false;
			isClosing = false;
			if (OnDiscard.HasDelegate)
			{
				await OnDiscard.InvokeAsync(new List<string>());
			}
		}
	}

	private void ShowPreview(CardDto card)
	{
		if (!isDiscarding && !isKeeping)
		{
			hoveredCard = card;
		}
	}

	private void HidePreview()
	{
		hoveredCard = null;
	}
}
