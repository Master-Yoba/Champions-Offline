using System;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Game;

public class GameCardPreview : ComponentBase
{
	private const int PreviewWidth = 320;

	private const int PreviewHeight = 830;

	private const int LandscapePreviewWidth = 500;

	private const int LandscapePreviewHeight = 400;

	private const int Margin = 20;

	[Parameter]
	public CardDto? Card { get; set; }

	[Parameter]
	public bool IsVisible { get; set; }

	[Parameter]
	public double PositionX { get; set; }

	[Parameter]
	public double PositionY { get; set; }

	[Parameter]
	public double ViewportWidth { get; set; } = 1920.0;

	[Parameter]
	public double ViewportHeight { get; set; } = 900.0;

	[Parameter]
	public EventCallback OnClose { get; set; }

	[Inject]
	private IJSRuntime JSRuntime { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (Card != null && IsVisible)
		{
			__builder.OpenElement(0, "div");
			__builder.AddAttribute(1, "class", "card-preview-floating " + (IsLandscapeCard() ? "landscape" : ""));
			__builder.AddAttribute(2, "style", GetPositionStyle());
			if (!string.IsNullOrEmpty(Card.ImageUrl))
			{
				__builder.OpenElement(3, "img");
				__builder.AddAttribute(4, "src", Card.ImageUrl);
				__builder.AddAttribute(5, "alt", Card.Name);
				__builder.AddAttribute(6, "class", "preview-image " + (IsLandscapeCard() ? "landscape-image" : ""));
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(7, "div");
				__builder.AddAttribute(8, "class", "preview-fallback");
				__builder.OpenElement(9, "h2");
				__builder.AddContent(10, Card.Name);
				__builder.CloseElement();
				__builder.AddMarkupContent(11, "\n                ");
				__builder.OpenElement(12, "p");
				__builder.AddAttribute(13, "class", "card-type");
				__builder.AddContent(14, Card.Type);
				__builder.CloseElement();
				if (!string.IsNullOrEmpty(Card.Aspect))
				{
					__builder.OpenElement(15, "span");
					__builder.AddAttribute(16, "class", "badge " + GetAspectBadge(Card.Aspect));
					__builder.AddContent(17, Card.Aspect);
					__builder.CloseElement();
				}
				__builder.OpenElement(18, "div");
				__builder.AddAttribute(19, "class", "stats mt-3");
				if (Card.Cost >= 0)
				{
					__builder.OpenElement(20, "span");
					__builder.AddAttribute(21, "class", "badge bg-dark");
					__builder.AddContent(22, "Cost: ");
					__builder.AddContent(23, Card.Cost);
					__builder.CloseElement();
				}
				if (Card.Attack.HasValue)
				{
					__builder.OpenElement(24, "span");
					__builder.AddAttribute(25, "class", "badge bg-danger");
					__builder.AddContent(26, "ATK: ");
					__builder.AddContent(27, Card.Attack);
					__builder.CloseElement();
				}
				if (Card.Thwart.HasValue)
				{
					__builder.OpenElement(28, "span");
					__builder.AddAttribute(29, "class", "badge bg-warning text-dark");
					__builder.AddContent(30, "THW: ");
					__builder.AddContent(31, Card.Thwart);
					__builder.CloseElement();
				}
				if (Card.Health.HasValue)
				{
					__builder.OpenElement(32, "span");
					__builder.AddAttribute(33, "class", "badge bg-success");
					__builder.AddContent(34, "HP: ");
					__builder.AddContent(35, Card.Health);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.OpenElement(36, "div");
			__builder.AddAttribute(37, "class", "preview-info");
			__builder.OpenElement(38, "div");
			__builder.AddAttribute(39, "class", "preview-name");
			__builder.AddContent(40, Card.Name);
			__builder.CloseElement();
			__builder.AddMarkupContent(41, "\n            ");
			__builder.OpenElement(42, "div");
			__builder.AddAttribute(43, "class", "preview-badges");
			if (!string.IsNullOrEmpty(Card.Aspect))
			{
				__builder.OpenElement(44, "span");
				__builder.AddAttribute(45, "class", "badge " + GetAspectBadge(Card.Aspect));
				__builder.AddContent(46, Card.Aspect);
				__builder.CloseElement();
			}
			__builder.OpenElement(47, "span");
			__builder.AddAttribute(48, "class", "badge bg-secondary");
			__builder.AddContent(49, Card.Type);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(50, "<style>\n    .card-preview-floating {\n        position: fixed;\n        z-index: 2000;\n        pointer-events: none;\n        max-height: calc(100vh - 40px);\n        overflow-y: auto;\n        animation: fadeIn 0.15s ease-out;\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        gap: 8px;\n    }\n\n    /* The hover preview is a mouse affordance. On touch, mouseenter fires on tap but\n       mouseleave never does, so this 450px z-index:2000 panel parks itself over whatever\n       opened it — on a phone that covers the entire choice sheet with no way to dismiss it,\n       and callers like CardChoicePanel pass no coordinates so it anchors at the top-left.\n       Long-press already opens the full card inspector on touch. */\n    @media (hover: none) and (pointer: coarse) {\n        .card-preview-floating {\n            display: none;\n        }\n    }\n\n    .preview-image {\n        height: 450px;\n        width: auto;\n        border-radius: 12px;\n        box-shadow: 0 0 30px rgba(0, 0, 0, 0.8), 0 0 60px rgba(88, 166, 255, 0.3);\n        border: 2px solid var(--border-default);\n    }\n\n    /* Landscape cards (schemes) - use width-based sizing for larger preview */\n    .preview-image.landscape-image {\n        height: auto !important;\n        width: 450px !important;\n        max-height: 350px;\n    }\n\n    .preview-fallback {\n        width: 280px;\n        height: 400px;\n        background: linear-gradient(135deg, #1a1a2e 0%, #16213e 100%);\n        border-radius: 12px;\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        justify-content: center;\n        padding: 20px;\n        text-align: center;\n        border: 2px solid var(--border-default);\n        box-shadow: 0 0 30px rgba(0, 0, 0, 0.8);\n    }\n\n    .preview-fallback h2 {\n        font-size: 1.3rem;\n        margin-bottom: 8px;\n        color: var(--text-primary);\n    }\n\n    .preview-fallback .card-type {\n        color: var(--text-secondary);\n        margin-bottom: 12px;\n    }\n\n    .preview-info {\n        background: rgba(0, 0, 0, 0.85);\n        padding: 8px 16px;\n        border-radius: 8px;\n        text-align: center;\n    }\n\n    .preview-name {\n        color: var(--text-primary);\n        font-weight: bold;\n        font-size: 1rem;\n        margin-bottom: 4px;\n    }\n\n    .preview-badges {\n        display: flex;\n        gap: 6px;\n        justify-content: center;\n    }\n\n    @keyframes fadeIn {\n        from {\n            opacity: 0;\n        }\n        to {\n            opacity: 1;\n        }\n    }\n</style>");
	}

	private string GetPositionStyle()
	{
		bool flag = IsLandscapeCard();
		int num = (flag ? 500 : 320);
		int num2 = (flag ? 400 : 830);
		double num3 = PositionX + 20.0;
		double num4 = PositionY - (double)(num2 / 2);
		if (num3 + (double)num > ViewportWidth)
		{
			num3 = PositionX - (double)num - 20.0;
		}
		if (num3 < 20.0)
		{
			num3 = 20.0;
		}
		if (num4 < 20.0)
		{
			num4 = 20.0;
		}
		else if (num4 + (double)num2 > ViewportHeight - 20.0)
		{
			num4 = ViewportHeight - (double)num2 - 20.0;
		}
		return $"left: {num3}px; top: {num4}px;";
	}

	private async Task Close()
	{
		if (OnClose.HasDelegate)
		{
			await OnClose.InvokeAsync();
		}
	}

	private string GetAspectBadge(string aspect)
	{
		return aspect switch
		{
			"Aggression" => "bg-danger",
			"Justice" => "bg-warning text-dark",
			"Leadership" => "bg-primary",
			"Protection" => "bg-success",
			"Determination" => "bg-purple",
			"Venomized" => "bg-venomized",
			_ => "bg-secondary",
		};
	}

	private bool IsLandscapeCard()
	{
		string text = Card?.Type ?? "";
		if (!(text == "Main") && !(text == "Side"))
		{
			return text.Contains("Scheme", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}
}
