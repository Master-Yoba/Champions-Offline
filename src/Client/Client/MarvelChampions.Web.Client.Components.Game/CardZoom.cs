using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Game;

public class CardZoom : ComponentBase
{
	private char? currentSide;

	private bool isFlipping;

	[Parameter]
	public CardDto? Card { get; set; }

	[Parameter]
	public bool IsVisible { get; set; }

	[Parameter]
	public EventCallback OnClose { get; set; }

	[Inject]
	private IJSRuntime JSRuntime { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (IsVisible && Card != null)
		{
			__builder.OpenElement(0, "div");
			__builder.AddAttribute(1, "class", "card-zoom-overlay");
			__builder.AddAttribute(2, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Hide));
			__builder.OpenElement(3, "div");
			__builder.AddAttribute(4, "class", "card-zoom-container");
			__builder.AddEventStopPropagationAttribute(5, "onclick", value: true);
			if (!string.IsNullOrEmpty(GetCurrentImageUrl()))
			{
				__builder.OpenElement(6, "div");
				__builder.AddAttribute(7, "class", "card-image-wrapper");
				__builder.OpenElement(8, "img");
				__builder.AddAttribute(9, "src", GetCurrentImageUrl());
				__builder.AddAttribute(10, "alt", Card.Name);
				__builder.AddAttribute(11, "class", "zoomed-card-image " + (isFlipping ? "flipping" : ""));
				__builder.CloseElement();
				if (GetAvailableSides().Count > 1)
				{
					__builder.OpenElement(12, "div");
					__builder.AddAttribute(13, "class", "flip-buttons");
					foreach (char side in GetAvailableSides())
					{
						__builder.OpenElement(14, "button");
						__builder.AddAttribute(15, "class", "flip-button " + (IsCurrentSide(side) ? "current-side" : ""));
						__builder.AddAttribute(16, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => FlipToSide(side)));
						__builder.AddAttribute(17, "title", "View side " + side);
						__builder.AddAttribute(18, "disabled", IsCurrentSide(side));
						__builder.OpenElement(19, "span");
						__builder.AddAttribute(20, "class", "side-label");
						__builder.AddContent(21, side);
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(22, "div");
				__builder.AddAttribute(23, "class", "zoomed-card-fallback");
				__builder.OpenElement(24, "div");
				__builder.AddAttribute(25, "class", "card-header");
				__builder.OpenElement(26, "div");
				__builder.AddAttribute(27, "class", "card-cost");
				__builder.AddContent(28, Card.Cost);
				__builder.CloseElement();
				__builder.AddMarkupContent(29, "\n                        ");
				__builder.OpenElement(30, "div");
				__builder.AddAttribute(31, "class", "card-name");
				__builder.AddContent(32, Card.Name);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(33, "\n                    ");
				__builder.OpenElement(34, "div");
				__builder.AddAttribute(35, "class", "card-type");
				__builder.AddContent(36, Card.Type);
				__builder.CloseElement();
				if (!string.IsNullOrEmpty(Card.Name))
				{
					__builder.AddMarkupContent(37, "<div class=\"card-text\">Card abilities would appear here</div>");
				}
				if (Card.Attack > 0 || Card.Thwart > 0 || Card.Defense > 0)
				{
					__builder.OpenElement(38, "div");
					__builder.AddAttribute(39, "class", "card-stats");
					if (Card.Attack > 0)
					{
						__builder.OpenElement(40, "span");
						__builder.AddAttribute(41, "class", "stat");
						__builder.AddContent(42, "ATK: ");
						__builder.AddContent(43, Card.Attack);
						__builder.CloseElement();
					}
					if (Card.Thwart > 0)
					{
						__builder.OpenElement(44, "span");
						__builder.AddAttribute(45, "class", "stat");
						__builder.AddContent(46, "THW: ");
						__builder.AddContent(47, Card.Thwart);
						__builder.CloseElement();
					}
					if (Card.Defense > 0)
					{
						__builder.OpenElement(48, "span");
						__builder.AddAttribute(49, "class", "stat");
						__builder.AddContent(50, "DEF: ");
						__builder.AddContent(51, Card.Defense);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				List<CardResourceDto> resources = Card.Resources;
				if (resources != null && resources.Count > 0)
				{
					__builder.OpenElement(52, "div");
					__builder.AddAttribute(53, "class", "card-resources");
					__builder.AddMarkupContent(54, "\n                            Resources: \n");
					foreach (CardResourceDto resource in Card.Resources)
					{
						__builder.OpenElement(55, "span");
						__builder.AddAttribute(56, "class", "resource " + GetResourceClass(resource.Symbol));
						__builder.AddContent(57, resource.Symbol);
						__builder.AddContent(58, " (");
						__builder.AddContent(59, resource.Amount);
						__builder.AddContent(60, ")");
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.OpenElement(61, "div");
			__builder.AddAttribute(62, "class", "zoom-info");
			__builder.OpenElement(63, "button");
			__builder.AddAttribute(64, "class", "close-button");
			__builder.AddAttribute(65, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Hide));
			__builder.AddMarkupContent(66, "✕");
			__builder.CloseElement();
			__builder.AddMarkupContent(67, "\n                ");
			__builder.OpenElement(68, "div");
			__builder.AddAttribute(69, "class", "card-details");
			__builder.OpenElement(70, "h3");
			__builder.AddContent(71, Card.Name);
			__builder.CloseElement();
			__builder.AddMarkupContent(72, "\n                    ");
			__builder.OpenElement(73, "div");
			__builder.AddAttribute(74, "class", "detail-row");
			__builder.AddMarkupContent(75, "<span class=\"label\">Type:</span> ");
			__builder.OpenElement(76, "span");
			__builder.AddAttribute(77, "class", "value");
			__builder.AddContent(78, Card.Type);
			__builder.CloseElement();
			__builder.CloseElement();
			if (Card.Cost > 0)
			{
				__builder.OpenElement(79, "div");
				__builder.AddAttribute(80, "class", "detail-row");
				__builder.AddMarkupContent(81, "<span class=\"label\">Cost:</span> ");
				__builder.OpenElement(82, "span");
				__builder.AddAttribute(83, "class", "value");
				__builder.AddContent(84, Card.Cost);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (!string.IsNullOrEmpty(Card.Aspect))
			{
				__builder.OpenElement(85, "div");
				__builder.AddAttribute(86, "class", "detail-row");
				__builder.AddMarkupContent(87, "<span class=\"label\">Aspect:</span> ");
				__builder.OpenElement(88, "span");
				__builder.AddAttribute(89, "class", "value aspect-" + Card.Aspect.ToLower());
				__builder.AddContent(90, Card.Aspect);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (Card.Unique)
			{
				__builder.AddMarkupContent(91, "<div class=\"unique-badge\">⭐ Unique</div>");
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(92, "<style>\n    .card-zoom-overlay {\n        position: fixed;\n        top: 0;\n        left: 0;\n        right: 0;\n        bottom: 0;\n        background: rgba(0, 0, 0, 0.8);\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        z-index: 10000;\n        backdrop-filter: blur(5px);\n        animation: fadeIn 0.2s ease-out;\n    }\n\n    .card-zoom-container {\n        display: flex;\n        gap: 30px;\n        align-items: center;\n        max-width: 90vw;\n        max-height: 90vh;\n        animation: zoomIn 0.3s ease-out;\n    }\n\n    .card-image-wrapper {\n        position: relative;\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n    }\n\n    .zoomed-card-image {\n        height: 70vh;\n        max-height: 600px;\n        width: auto;\n        border-radius: 16px;\n        box-shadow: 0 20px 60px rgba(0, 0, 0, 0.8), 0 0 40px rgba(255, 215, 0, 0.3);\n        transition: transform 0.3s ease-in-out;\n    }\n\n    .zoomed-card-image.flipping {\n        transform: rotateY(90deg);\n    }\n\n    .flip-buttons {\n        display: flex;\n        gap: 10px;\n        margin-top: 15px;\n    }\n\n    .flip-button {\n        background: linear-gradient(145deg, #3a3a5c, #2a2a4c);\n        border: 2px solid var(--marvel-gold, var(--marvel-gold));\n        border-radius: 12px;\n        padding: 10px 20px;\n        color: #fff;\n        font-size: 1.1rem;\n        font-weight: bold;\n        cursor: pointer;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        min-width: 50px;\n        transition: all 0.2s ease;\n        box-shadow: 0 4px 15px rgba(0, 0, 0, 0.4);\n    }\n\n    .flip-button:hover:not(:disabled) {\n        background: linear-gradient(145deg, #4a4a6c, #3a3a5c);\n        transform: scale(1.1);\n        box-shadow: 0 6px 20px rgba(255, 215, 0, 0.3);\n    }\n\n    .flip-button:active:not(:disabled) {\n        transform: scale(0.98);\n    }\n\n    .flip-button:disabled,\n    .flip-button.current-side {\n        background: linear-gradient(145deg, var(--marvel-gold), #e6c200);\n        color: #1a1a2e;\n        cursor: default;\n        box-shadow: 0 0 15px rgba(255, 215, 0, 0.5);\n    }\n\n    .side-label {\n        font-size: 1.1rem;\n        font-weight: bold;\n    }\n\n    .zoomed-card-fallback {\n        width: 400px;\n        height: 560px;\n        background: linear-gradient(135deg, #2c2c4e, #1a1a2e);\n        border: 3px solid var(--marvel-gold);\n        border-radius: 16px;\n        padding: 20px;\n        display: flex;\n        flex-direction: column;\n        box-shadow: 0 20px 60px rgba(0, 0, 0, 0.8);\n    }\n\n    .card-header {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        margin-bottom: 15px;\n        padding-bottom: 10px;\n        border-bottom: 2px solid var(--marvel-gold);\n    }\n\n    .card-cost {\n        width: 40px;\n        height: 40px;\n        background: var(--marvel-red);\n        border-radius: 50%;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        font-size: 1.5rem;\n        font-weight: bold;\n        color: white;\n    }\n\n    .card-name {\n        flex: 1;\n        font-size: 1.5rem;\n        font-weight: bold;\n        color: var(--marvel-gold);\n        text-align: center;\n    }\n\n    .card-type {\n        font-size: 1rem;\n        color: #aaa;\n        text-align: center;\n        margin-bottom: 20px;\n        font-style: italic;\n    }\n\n    .card-text {\n        flex: 1;\n        font-size: 1rem;\n        line-height: 1.5;\n        color: #e0e0e0;\n        padding: 15px;\n        background: rgba(0, 0, 0, 0.3);\n        border-radius: 8px;\n        overflow-y: auto;\n    }\n\n    .card-stats {\n        display: flex;\n        justify-content: center;\n        gap: 20px;\n        margin-top: 15px;\n        padding: 10px;\n        background: rgba(0, 0, 0, 0.3);\n        border-radius: 8px;\n    }\n\n    .card-stats .stat {\n        font-size: 1.2rem;\n        font-weight: bold;\n        color: var(--marvel-gold);\n    }\n\n    .card-resources {\n        margin-top: 15px;\n        padding: 10px;\n        background: rgba(0, 0, 0, 0.3);\n        border-radius: 8px;\n        text-align: center;\n    }\n\n    .resource {\n        display: inline-block;\n        margin: 0 5px;\n        padding: 3px 8px;\n        border-radius: 4px;\n        font-weight: bold;\n    }\n\n    .resource.wild { background: #51cf66; color: #16341f; }\n    .resource.physical { background: var(--color-danger); color: white; }\n    .resource.mental { background: #4dabf7; color: white; }\n    .resource.energy { background: var(--color-warning); color: #333; }\n\n    .zoom-info {\n        background: rgba(26, 26, 46, 0.95);\n        border: 2px solid var(--marvel-gold);\n        border-radius: 12px;\n        padding: 20px;\n        min-width: 250px;\n        position: relative;\n    }\n\n    .close-button {\n        position: absolute;\n        top: 10px;\n        right: 10px;\n        background: var(--marvel-red);\n        color: white;\n        border: none;\n        border-radius: 50%;\n        width: 30px;\n        height: 30px;\n        font-size: 1.2rem;\n        cursor: pointer;\n        transition: transform 0.2s;\n    }\n\n    .close-button:hover {\n        transform: scale(1.1);\n    }\n\n    .card-details h3 {\n        color: var(--marvel-gold);\n        margin-bottom: 15px;\n        font-size: 1.3rem;\n    }\n\n    .detail-row {\n        display: flex;\n        justify-content: space-between;\n        margin: 8px 0;\n        font-size: 0.95rem;\n    }\n\n    .detail-row .label {\n        color: #aaa;\n    }\n\n    .detail-row .value {\n        color: white;\n        font-weight: bold;\n    }\n\n    .aspect-aggression { color: var(--color-danger) !important; }\n    .aspect-justice { color: var(--color-warning) !important; }\n    .aspect-leadership { color: #4dabf7 !important; }\n    .aspect-protection { color: #51cf66 !important; }\n    .aspect-basic { color: #aaa !important; }\n\n    .unique-badge {\n        background: linear-gradient(45deg, var(--marvel-gold), #ffed4e);\n        color: #333;\n        padding: 5px 10px;\n        border-radius: 8px;\n        text-align: center;\n        margin-top: 10px;\n        font-weight: bold;\n    }\n\n    @keyframes fadeIn {\n        from { opacity: 0; }\n        to { opacity: 1; }\n    }\n\n    @keyframes zoomIn {\n        from {\n            transform: scale(0.8);\n            opacity: 0;\n        }\n        to {\n            transform: scale(1);\n            opacity: 1;\n        }\n    }\n\n    /* Responsive design */\n    @media (max-width: 768px) {\n        .card-zoom-container {\n            flex-direction: column;\n            gap: 20px;\n        }\n\n        .zoomed-card-image {\n            height: 50vh;\n        }\n\n        .zoom-info {\n            width: 90%;\n        }\n    }\n</style>");
	}

	private async Task Hide()
	{
		IsVisible = false;
		currentSide = null;
		if (OnClose.HasDelegate)
		{
			await OnClose.InvokeAsync();
		}
	}

	private char? GetOriginalSide()
	{
		if (Card?.ImageUrl == null)
		{
			return null;
		}
		int num = SideLetterIndex(Card.ImageUrl);
		if (num < 0)
		{
			return null;
		}
		char c = char.ToUpperInvariant(Card.ImageUrl[num]);
		if (c == 'A' || c == 'B' || c == 'C')
		{
			return c;
		}
		return null;
	}

	private static int SideLetterIndex(string url)
	{
		int num = url.IndexOf('?');
		string text = ((num >= 0) ? url.Substring(0, num) : url);
		int num2 = text.LastIndexOf('.');
		if (num2 < 1)
		{
			return -1;
		}
		string text2 = text;
		int num3 = num2;
		bool flag;
		switch (text2.Substring(num3, text2.Length - num3).ToUpperInvariant())
		{
		case ".JPG":
		case ".JPEG":
		case ".WEBP":
		case ".PNG":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (!flag)
		{
			return -1;
		}
		return num2 - 1;
	}

	private List<char> GetAvailableSides()
	{
		CardDto? card = Card;
		if (card != null && card.HideFlipSide && string.IsNullOrEmpty(Card?.DebugFlipImageUrl))
		{
			return new List<char>();
		}
		char? originalSide = GetOriginalSide();
		if (!originalSide.HasValue)
		{
			return new List<char>();
		}
		List<char> list = new List<char> { 'A', 'B' };
		if (originalSide != 'C' && currentSide != 'C')
		{
			CardDto? card2 = Card;
			if (card2 == null || !card2.HasThirdSide)
			{
				goto IL_00f8;
			}
		}
		list.Add('C');
		goto IL_00f8;
		IL_00f8:
		return list;
	}

	private bool IsCurrentSide(char side)
	{
		if (currentSide.HasValue)
		{
			return currentSide == side;
		}
		return GetOriginalSide() == side;
	}

	private string? GetUrlForSide(char side)
	{
		if (!string.IsNullOrEmpty(Card?.DebugFlipImageUrl) && side != (GetOriginalSide() ?? 'A'))
		{
			return Card.DebugFlipImageUrl;
		}
		if (Card?.ImageUrl == null)
		{
			return null;
		}
		string imageUrl = Card.ImageUrl;
		int num = SideLetterIndex(imageUrl);
		if (num < 0)
		{
			return null;
		}
		char c = (char.IsLower(imageUrl[num]) ? char.ToLowerInvariant(side) : side);
		return imageUrl.Substring(0, num) + c + imageUrl.Substring(num + 1);
	}

	private string? GetCurrentImageUrl()
	{
		if (!currentSide.HasValue)
		{
			return Card?.ImageUrl;
		}
		string? text = GetUrlForSide(currentSide.Value);
		if (text == null)
		{
			CardDto? card = Card;
			if (card == null)
			{
				return null;
			}
			text = card.ImageUrl;
		}
		return text;
	}

	private async Task FlipToSide(char side)
	{
		if (!IsCurrentSide(side))
		{
			isFlipping = true;
			StateHasChanged();
			await Task.Delay(150);
			currentSide = side;
			await Task.Delay(150);
			isFlipping = false;
			StateHasChanged();
		}
	}

	private string FormatCardText(string? text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return "";
		}
		text = text.Replace("\n", "<br />");
		text = Regex.Replace(text, "\\b(Action|Hero Action|Alter-Ego Action|Response|Interrupt|Forced Response|When Revealed|Boost|Setup)\\b", "<strong>$1</strong>");
		text = text.Replace("[physical]", "<span class='resource physical'>⚔</span>").Replace("[mental]", "<span class='resource mental'>\ud83e\udde0</span>").Replace("[energy]", "<span class='resource energy'>⚡</span>")
			.Replace("[wild]", "<span class='resource wild'>✦</span>");
		return text;
	}

	private string GetResourceClass(string symbol)
	{
		return symbol.ToLower() switch
		{
			"physical" => "physical",
			"mental" => "mental",
			"energy" => "energy",
			"wild" => "wild",
			_ => "",
		};
	}

	public void Show(CardDto card)
	{
		Card = card;
		IsVisible = true;
		currentSide = null;
		isFlipping = false;
		StateHasChanged();
	}
}
