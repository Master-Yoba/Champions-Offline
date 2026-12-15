using System;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Game;

public class AcknowledgmentOverlay : ComponentBase
{
	[Parameter]
	public PendingAcknowledgmentDto? PendingAcknowledgment { get; set; }

	[Parameter]
	public EventCallback OnContinue { get; set; }

	private bool HasMultipleCards
	{
		get
		{
			if (PendingAcknowledgment?.Cards != null)
			{
				return PendingAcknowledgment.Cards.Count > 0;
			}
			return false;
		}
	}

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (PendingAcknowledgment != null)
		{
			__builder.OpenElement(0, "div");
			__builder.AddAttribute(1, "class", "acknowledgment-overlay");
			__builder.OpenElement(2, "div");
			__builder.AddAttribute(3, "class", "acknowledgment-panel " + GetTypeClass() + " " + (HasMultipleCards ? "multi-card" : ""));
			if (string.IsNullOrEmpty(PendingAcknowledgment.ImageUrl) && !HasMultipleCards)
			{
				__builder.OpenElement(4, "div");
				__builder.AddAttribute(5, "class", "panel-icon");
				__builder.AddContent(6, (MarkupString)GetIcon());
				__builder.CloseElement();
			}
			__builder.OpenElement(7, "h2");
			__builder.AddAttribute(8, "class", "panel-title");
			__builder.AddContent(9, PendingAcknowledgment.Title);
			__builder.CloseElement();
			if (HasMultipleCards)
			{
				__builder.OpenElement(10, "div");
				__builder.AddAttribute(11, "class", "multi-card-container");
				foreach (AcknowledgmentCardDto card in PendingAcknowledgment.Cards)
				{
					__builder.OpenElement(12, "div");
					__builder.AddAttribute(13, "class", "card-with-result " + GetResultClass(card.ResultType));
					__builder.OpenElement(14, "div");
					__builder.AddAttribute(15, "class", "card-image-wrapper");
					if (!string.IsNullOrEmpty(card.ImageUrl))
					{
						__builder.OpenElement(16, "img");
						__builder.AddAttribute(17, "src", card.ImageUrl);
						__builder.AddAttribute(18, "alt", card.Name);
						__builder.AddAttribute(19, "class", "card-image");
						__builder.CloseElement();
					}
					else
					{
						__builder.OpenElement(20, "div");
						__builder.AddAttribute(21, "class", "card-placeholder");
						__builder.OpenElement(22, "span");
						__builder.AddAttribute(23, "class", "card-placeholder-name");
						__builder.AddContent(24, card.Name);
						__builder.CloseElement();
						__builder.CloseElement();
					}
					if (card.BoostIcons.HasValue)
					{
						__builder.OpenElement(25, "div");
						__builder.AddAttribute(26, "class", "boost-icon-badge");
						__builder.AddContent(27, new string('★', card.BoostIcons.Value));
						__builder.CloseElement();
					}
					__builder.CloseElement();
					if (!string.IsNullOrEmpty(card.ResultText))
					{
						__builder.OpenElement(28, "div");
						__builder.AddAttribute(29, "class", "card-result " + GetResultClass(card.ResultType));
						__builder.OpenElement(30, "span");
						__builder.AddAttribute(31, "class", "result-icon");
						__builder.AddContent(32, (MarkupString)GetResultIcon(card.ResultType));
						__builder.CloseElement();
						__builder.AddMarkupContent(33, "\n                                    ");
						__builder.OpenElement(34, "span");
						__builder.AddAttribute(35, "class", "result-text");
						__builder.AddContent(36, card.ResultText);
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			else if (!string.IsNullOrEmpty(PendingAcknowledgment.ImageUrl))
			{
				__builder.OpenElement(37, "div");
				__builder.AddAttribute(38, "class", "card-image-container");
				__builder.OpenElement(39, "img");
				__builder.AddAttribute(40, "src", PendingAcknowledgment.ImageUrl);
				__builder.AddAttribute(41, "alt", PendingAcknowledgment.CardName ?? "Card");
				__builder.AddAttribute(42, "class", "card-image");
				__builder.CloseElement();
				if (!string.IsNullOrEmpty(PendingAcknowledgment.CardName))
				{
					__builder.OpenElement(43, "div");
					__builder.AddAttribute(44, "class", "card-name");
					__builder.AddContent(45, PendingAcknowledgment.CardName);
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.OpenElement(46, "p");
			__builder.AddAttribute(47, "class", "panel-message");
			__builder.AddContent(48, PendingAcknowledgment.Message);
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(PendingAcknowledgment.Details))
			{
				__builder.OpenElement(49, "p");
				__builder.AddAttribute(50, "class", "panel-details");
				__builder.AddContent(51, PendingAcknowledgment.Details);
				__builder.CloseElement();
			}
			__builder.OpenElement(52, "button");
			__builder.AddAttribute(53, "class", "continue-button");
			__builder.AddAttribute(54, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)OnContinueClicked));
			__builder.AddMarkupContent(55, "\n                Continue\n                ");
			__builder.AddMarkupContent(56, "<span class=\"continue-arrow\">&#8594;</span>");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(57, "<style>\n    .acknowledgment-overlay {\n        position: fixed;\n        top: 0;\n        left: 0;\n        right: 0;\n        bottom: 0;\n        background: rgba(0, 0, 0, 0.6);\n        backdrop-filter: blur(20px);\n        -webkit-backdrop-filter: blur(20px);\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        z-index: 1050;\n        animation: fadeIn 0.2s ease-out;\n    }\n\n    @keyframes fadeIn {\n        from { opacity: 0; }\n        to { opacity: 1; }\n    }\n\n    .acknowledgment-panel {\n        background: var(--surface-base);\n        border: 0.5px solid var(--border-default);\n        border-radius: var(--radius-lg);\n        box-shadow: var(--shadow-panel);\n        padding: 32px 48px;\n        text-align: center;\n        max-width: 500px;\n        font-family: var(--font-system);\n        animation: slideUp 0.3s ease-out;\n    }\n\n    @keyframes slideUp {\n        from {\n            opacity: 0;\n            transform: translateY(12px) scale(0.98);\n        }\n        to {\n            opacity: 1;\n            transform: none;\n        }\n    }\n\n    .acknowledgment-panel.encounter-dealt {\n        border-color: var(--color-danger-border);\n    }\n\n    .acknowledgment-panel.deck-reshuffled {\n        border-color: var(--color-warning-border);\n    }\n\n    .acknowledgment-panel.interrupt-result {\n        border-color: var(--color-info-border);\n    }\n\n    .interrupt-result .panel-icon {\n        color: var(--color-info);\n    }\n\n    .acknowledgment-panel.boost-function {\n        border-color: var(--color-warning-border);\n    }\n\n    .boost-function .panel-icon {\n        color: var(--color-warning);\n    }\n\n    .card-image-container {\n        margin: 16px auto;\n        text-align: center;\n    }\n\n    .card-image {\n        max-width: 200px;\n        max-height: 280px;\n        border-radius: var(--radius-md);\n        box-shadow: 0 4px 20px rgba(0, 0, 0, 0.4);\n        animation: cardReveal 0.5s ease-out;\n    }\n\n    @keyframes cardReveal {\n        from {\n            opacity: 0;\n            transform: translateY(12px) scale(0.98);\n        }\n        to {\n            opacity: 1;\n            transform: none;\n        }\n    }\n\n    .card-name {\n        margin-top: 8px;\n        font-size: 1rem;\n        color: var(--text-tertiary);\n        font-style: italic;\n    }\n\n    .panel-icon {\n        font-size: 4rem;\n        margin-bottom: 16px;\n        opacity: 0.8;\n    }\n\n    .encounter-dealt .panel-icon {\n        color: var(--color-danger);\n    }\n\n    .deck-reshuffled .panel-icon {\n        color: var(--color-warning);\n    }\n\n    .panel-title {\n        color: var(--text-primary);\n        font-size: 1.15rem;\n        font-weight: 600;\n        margin: 0 0 16px 0;\n    }\n\n    .panel-message {\n        color: var(--text-secondary);\n        font-size: 1.1rem;\n        line-height: 1.5;\n        margin: 0 0 12px 0;\n    }\n\n    .panel-details {\n        color: var(--text-tertiary);\n        font-size: 0.95rem;\n        font-style: italic;\n        margin: 0 0 24px 0;\n        padding: 12px;\n        background: var(--surface-input);\n        border-radius: var(--radius-md);\n    }\n\n    .continue-button {\n        background: var(--surface-active);\n        color: var(--text-primary);\n        border: none;\n        border-radius: var(--radius-md);\n        padding: 14px 40px;\n        font-size: 1.2rem;\n        font-weight: bold;\n        cursor: pointer;\n        display: inline-flex;\n        align-items: center;\n        gap: 10px;\n        transition: all 0.2s;\n        margin-top: 8px;\n    }\n\n    .continue-button:hover {\n        background: var(--surface-hover);\n    }\n\n    .continue-button:active {\n        transform: translateY(0);\n    }\n\n    .continue-arrow {\n        font-size: 1.4rem;\n    }\n\n    /* Multi-card display styles */\n    .acknowledgment-panel.multi-card {\n        max-width: 700px;\n        border-color: var(--color-purple-border);\n    }\n\n    .acknowledgment-panel.encounter-discard {\n        border-color: var(--color-purple-border);\n    }\n\n    .multi-card-container {\n        display: flex;\n        justify-content: center;\n        gap: 16px;\n        margin: 16px 0;\n        flex-wrap: wrap;\n    }\n\n    .card-with-result {\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        gap: 8px;\n        animation: cardReveal 0.5s ease-out;\n        animation-fill-mode: both;\n    }\n\n    .card-with-result:nth-child(2) {\n        animation-delay: 0.15s;\n    }\n\n    .card-with-result:nth-child(3) {\n        animation-delay: 0.3s;\n    }\n\n    .card-image-wrapper {\n        position: relative;\n        width: 140px;\n    }\n\n    .card-with-result .card-image {\n        width: 140px;\n        height: auto;\n        max-height: 195px;\n        border-radius: var(--radius-md);\n        box-shadow: 0 4px 15px rgba(0, 0, 0, 0.4);\n    }\n\n    .card-placeholder {\n        width: 140px;\n        height: 195px;\n        background: var(--surface-input);\n        border: 0.5px solid var(--border-default);\n        border-radius: var(--radius-md);\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        padding: 10px;\n    }\n\n    .card-placeholder-name {\n        color: var(--text-secondary);\n        font-size: 0.9rem;\n        text-align: center;\n        word-wrap: break-word;\n    }\n\n    .boost-icon-badge {\n        position: absolute;\n        top: -8px;\n        right: -8px;\n        background: var(--color-warning-bg);\n        color: var(--color-warning);\n        border-radius: 50%;\n        width: 28px;\n        height: 28px;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        font-size: 0.7rem;\n        font-weight: bold;\n        letter-spacing: -2px;\n    }\n\n    .card-result {\n        display: flex;\n        align-items: center;\n        gap: 6px;\n        padding: 6px 12px;\n        border-radius: var(--radius-sm);\n        font-size: 0.85rem;\n        font-weight: 600;\n        background: var(--surface-input);\n    }\n\n    .result-icon {\n        font-size: 1rem;\n    }\n\n    .card-result.result-damage {\n        background: var(--color-danger-bg);\n        border: 0.5px solid var(--color-danger-border);\n        color: var(--color-danger);\n    }\n\n    /* Enemy regeneration (Sabretooth's Forced Response). Deliberately NOT the success\n       palette — health coming back on the villain is a setback for the player. */\n    .card-result.result-heal {\n        background: var(--color-danger-bg);\n        border: 0.5px solid var(--color-danger-border);\n        color: var(--color-danger);\n    }\n\n    .card-result.result-thwart {\n        background: var(--color-info-bg);\n        border: 0.5px solid var(--color-info-border);\n        color: var(--color-info);\n    }\n\n    .card-result.result-draw {\n        background: var(--color-success-bg);\n        border: 0.5px solid var(--color-success-border);\n        color: var(--color-success);\n    }\n\n    .card-result.result-status {\n        background: var(--color-warning-bg);\n        border: 0.5px solid var(--color-warning-border);\n        color: var(--color-warning);\n    }\n\n    /* Milled onto the discard pile: neutral, not a failure. result-none renders an X,\n     * which reads as \"this card did nothing\" rather than \"this card was discarded\". */\n    .card-result.result-discard,\n    .card-result.result-none {\n        background: var(--surface-input);\n        border: 0.5px solid var(--border-default);\n        color: var(--text-tertiary);\n    }\n\n    @media (max-width: 768px) {\n        .acknowledgment-panel {\n            margin: 20px;\n            padding: 24px 32px;\n        }\n\n        .acknowledgment-panel.multi-card {\n            max-width: 95%;\n        }\n\n        .multi-card-container {\n            gap: 10px;\n        }\n\n        .card-image-wrapper {\n            width: 100px;\n        }\n\n        .card-with-result .card-image {\n            width: 100px;\n            max-height: 140px;\n        }\n\n        .card-placeholder {\n            width: 100px;\n            height: 140px;\n        }\n\n        .panel-title {\n            font-size: 1.05rem;\n        }\n\n        .panel-message {\n            font-size: 1rem;\n        }\n\n        .card-result {\n            font-size: 0.75rem;\n            padding: 4px 8px;\n        }\n    }\n</style>");
	}

	private string GetTypeClass()
	{
		return PendingAcknowledgment?.AcknowledgmentType switch
		{
			"EncounterCardDealt" => "encounter-dealt",
			"DeckReshuffled" => "deck-reshuffled",
			"InterruptResult" => "interrupt-result",
			"EncounterDiscard" => "encounter-discard",
			"BoostFunction" => "boost-function",
			_ => "",
		};
	}

	private string GetIcon()
	{
		return PendingAcknowledgment?.AcknowledgmentType switch
		{
			"EncounterCardDealt" => "&#9888;",
			"DeckReshuffled" => "&#128260;",
			"InterruptResult" => "&#9889;",
			"EncounterDiscard" => "&#127183;",
			"BoostFunction" => "&#9876;",
			_ => "&#8252;",
		};
	}

	private string GetResultClass(string? resultType)
	{
		return resultType switch
		{
			"damage" => "result-damage",
			"heal" => "result-heal",
			"thwart" => "result-thwart",
			"draw" => "result-draw",
			"status" => "result-status",
			"discard" => "result-discard",
			"none" => "result-none",
			_ => "",
		};
	}

	private string GetResultIcon(string? resultType)
	{
		return resultType switch
		{
			"damage" => "&#9876;",
			"heal" => "&#10084;",
			"thwart" => "&#128269;",
			"draw" => "&#127183;",
			"status" => "&#9733;",
			"discard" => "&#8681;",
			"none" => "&#10060;",
			_ => "&#8226;",
		};
	}

	private async Task OnContinueClicked()
	{
		await OnContinue.InvokeAsync();
	}
}
