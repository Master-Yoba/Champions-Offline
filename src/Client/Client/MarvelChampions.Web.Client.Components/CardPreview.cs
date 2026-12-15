using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components;

public class CardPreview : ComponentBase
{
	private CardDto? CurrentCard { get; set; }

	private List<string>? Combos { get; set; }

	private bool ShowCombos { get; set; } = true;

	private bool ShowTips { get; set; } = true;

	private bool ShowQuickActions { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "id", "card-preview-container");
		__builder.AddAttribute(2, "class", "card-preview-container");
		__builder.AddAttribute(3, "style", "display: none;");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "card-preview-content");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "card-image-section");
		if (!string.IsNullOrEmpty(CurrentCard?.ImageUrl))
		{
			__builder.OpenElement(8, "img");
			__builder.AddAttribute(9, "src", CurrentCard.ImageUrl);
			__builder.AddAttribute(10, "alt", CurrentCard.Name);
			__builder.AddAttribute(11, "class", "card-full-image");
			__builder.CloseElement();
			goto IL_04ee;
		}
		__builder.OpenElement(12, "div");
		__builder.AddAttribute(13, "class", "card-placeholder");
		__builder.OpenElement(14, "div");
		__builder.AddAttribute(15, "class", "card-header " + GetCardColorClass());
		__builder.OpenElement(16, "h3");
		__builder.AddContent(17, CurrentCard?.Name);
		__builder.CloseElement();
		__builder.AddMarkupContent(18, "\n                        ");
		__builder.OpenElement(19, "span");
		__builder.AddAttribute(20, "class", "card-cost");
		__builder.AddContent(21, CurrentCard?.Cost);
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(22, "\n                    ");
		__builder.OpenElement(23, "div");
		__builder.AddAttribute(24, "class", "card-body");
		__builder.OpenElement(25, "div");
		__builder.AddAttribute(26, "class", "card-type");
		__builder.AddContent(27, CurrentCard?.CardType);
		__builder.CloseElement();
		__builder.AddMarkupContent(28, "\n                        ");
		__builder.OpenElement(29, "div");
		__builder.AddAttribute(30, "class", "card-traits");
		__builder.AddContent(31, string.Join(" • ", CurrentCard?.Traits ?? new List<string>()));
		__builder.CloseElement();
		__builder.AddMarkupContent(32, "\n                        ");
		__builder.OpenElement(33, "div");
		__builder.AddAttribute(34, "class", "card-text");
		__builder.AddContent(35, CurrentCard?.Text);
		__builder.CloseElement();
		CardDto? currentCard = CurrentCard;
		if (currentCard == null || !currentCard.Attack.HasValue)
		{
			CardDto? currentCard2 = CurrentCard;
			if (currentCard2 == null || !currentCard2.Thwart.HasValue)
			{
				CardDto? currentCard3 = CurrentCard;
				if (currentCard3 == null || !currentCard3.Defense.HasValue)
				{
					goto IL_046f;
				}
			}
		}
		__builder.OpenElement(36, "div");
		__builder.AddAttribute(37, "class", "card-stats");
		if (CurrentCard.Attack.HasValue)
		{
			__builder.OpenElement(38, "span");
			__builder.AddAttribute(39, "class", "stat attack");
			__builder.AddMarkupContent(40, "⚔\ufe0f ");
			__builder.AddContent(41, CurrentCard.Attack);
			__builder.CloseElement();
		}
		if (CurrentCard.Thwart.HasValue)
		{
			__builder.OpenElement(42, "span");
			__builder.AddAttribute(43, "class", "stat thwart");
			__builder.AddMarkupContent(44, "\ud83d\udee1\ufe0f ");
			__builder.AddContent(45, CurrentCard.Thwart);
			__builder.CloseElement();
		}
		if (CurrentCard.Defense.HasValue)
		{
			__builder.OpenElement(46, "span");
			__builder.AddAttribute(47, "class", "stat defense");
			__builder.AddMarkupContent(48, "\ud83d\udee1\ufe0f ");
			__builder.AddContent(49, CurrentCard.Defense);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		goto IL_046f;
		IL_046f:
		CardDto? currentCard4 = CurrentCard;
		if (currentCard4 != null && currentCard4.HitPoints.HasValue)
		{
			__builder.OpenElement(50, "div");
			__builder.AddAttribute(51, "class", "card-health");
			__builder.AddMarkupContent(52, "❤\ufe0f ");
			__builder.AddContent(53, CurrentCard.HitPoints);
			__builder.AddContent(54, " HP");
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		goto IL_04ee;
		IL_09de:
		if (ShowCombos)
		{
			List<string>? combos = Combos;
			if (combos != null && combos.Any())
			{
				__builder.OpenElement(105, "div");
				__builder.AddAttribute(106, "class", "combo-section");
				__builder.AddMarkupContent(107, "<h5>\ud83d\udcab Combos Well With:</h5>\n                    ");
				__builder.OpenElement(108, "ul");
				__builder.AddAttribute(109, "class", "combo-list");
				foreach (string item in Combos.Take(3))
				{
					__builder.OpenElement(110, "li");
					__builder.AddContent(111, item);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
		}
		if (ShowTips && !string.IsNullOrEmpty(CurrentCard?.FlavorText))
		{
			__builder.OpenElement(112, "div");
			__builder.AddAttribute(113, "class", "flavor-text");
			__builder.OpenElement(114, "em");
			__builder.AddContent(115, "\"");
			__builder.AddContent(116, CurrentCard.FlavorText);
			__builder.AddContent(117, "\"");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		if (ShowQuickActions)
		{
			__builder.OpenElement(118, "div");
			__builder.AddAttribute(119, "class", "quick-actions");
			__builder.OpenElement(120, "button");
			__builder.AddAttribute(121, "class", "action-btn play");
			__builder.AddAttribute(122, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)PlayCard));
			__builder.AddAttribute(123, "title", "Play Card");
			__builder.AddMarkupContent(124, "<i class=\"bi bi-play-fill\"></i>");
			__builder.CloseElement();
			__builder.AddMarkupContent(125, "\n            ");
			__builder.OpenElement(126, "button");
			__builder.AddAttribute(127, "class", "action-btn discard");
			__builder.AddAttribute(128, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)DiscardCard));
			__builder.AddAttribute(129, "title", "Discard");
			__builder.AddMarkupContent(130, "<i class=\"bi bi-trash-fill\"></i>");
			__builder.CloseElement();
			__builder.AddMarkupContent(131, "\n            ");
			__builder.OpenElement(132, "button");
			__builder.AddAttribute(133, "class", "action-btn info");
			__builder.AddAttribute(134, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ShowMoreInfo));
			__builder.AddAttribute(135, "title", "More Info");
			__builder.AddMarkupContent(136, "<i class=\"bi bi-info-circle-fill\"></i>");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(137, "\n\n");
		__builder.AddMarkupContent(138, "<style>\n    .card-preview-container {\n        position: fixed;\n        z-index: 9999;\n        pointer-events: none;\n        max-width: 600px;\n        animation: fadeIn 0.2s ease-out;\n    }\n    \n    .card-preview-content {\n        background: linear-gradient(135deg, #1a1a2e 0%, #0f0f1e 100%);\n        border: 2px solid #FFD700;\n        border-radius: 15px;\n        box-shadow: 0 10px 40px rgba(0, 0, 0, 0.8), 0 0 20px rgba(255, 215, 0, 0.3);\n        padding: 15px;\n        display: flex;\n        gap: 20px;\n    }\n    \n    .card-image-section {\n        flex: 0 0 200px;\n    }\n    \n    .card-full-image {\n        width: 200px;\n        height: auto;\n        border-radius: 10px;\n        box-shadow: 0 5px 15px rgba(0, 0, 0, 0.5);\n    }\n    \n    .card-placeholder {\n        width: 200px;\n        height: 280px;\n        background: linear-gradient(135deg, #2a2a3e, #1a1a2e);\n        border-radius: 10px;\n        border: 1px solid rgba(255, 255, 255, 0.2);\n        display: flex;\n        flex-direction: column;\n        overflow: hidden;\n    }\n    \n    .card-placeholder .card-header {\n        padding: 10px;\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        font-weight: bold;\n    }\n    \n    .card-placeholder .card-header h3 {\n        margin: 0;\n        font-size: 14px;\n    }\n    \n    .card-placeholder .card-cost {\n        background: rgba(0, 0, 0, 0.3);\n        border-radius: 50%;\n        width: 30px;\n        height: 30px;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n    }\n    \n    .card-placeholder .card-body {\n        padding: 10px;\n        flex: 1;\n        display: flex;\n        flex-direction: column;\n        gap: 8px;\n    }\n    \n    .card-placeholder .card-type {\n        font-size: 11px;\n        text-transform: uppercase;\n        opacity: 0.7;\n    }\n    \n    .card-placeholder .card-traits {\n        font-size: 10px;\n        font-style: italic;\n        opacity: 0.8;\n    }\n    \n    .card-placeholder .card-text {\n        font-size: 10px;\n        line-height: 1.3;\n        flex: 1;\n        overflow: auto;\n    }\n    \n    .card-placeholder .card-stats {\n        display: flex;\n        gap: 10px;\n        justify-content: center;\n        padding: 5px;\n        background: rgba(0, 0, 0, 0.2);\n        border-radius: 5px;\n    }\n    \n    .card-details-section {\n        flex: 1;\n        display: flex;\n        flex-direction: column;\n        gap: 12px;\n    }\n    \n    .card-name {\n        color: #FFD700;\n        margin: 0;\n        font-size: 20px;\n        font-weight: bold;\n    }\n    \n    .card-meta {\n        display: flex;\n        gap: 10px;\n        align-items: center;\n    }\n    \n    .card-type-badge {\n        padding: 4px 12px;\n        border-radius: 15px;\n        font-size: 12px;\n        text-transform: uppercase;\n        font-weight: bold;\n    }\n    \n    .card-cost-badge {\n        background: rgba(255, 215, 0, 0.2);\n        border: 1px solid #FFD700;\n        padding: 4px 12px;\n        border-radius: 15px;\n        font-size: 12px;\n        color: #FFD700;\n    }\n    \n    .traits-row {\n        display: flex;\n        flex-wrap: wrap;\n        gap: 5px;\n    }\n    \n    .trait-badge {\n        background: rgba(100, 100, 200, 0.2);\n        border: 1px solid rgba(100, 100, 200, 0.5);\n        padding: 2px 8px;\n        border-radius: 10px;\n        font-size: 11px;\n        color: #aaa;\n    }\n    \n    .card-text-full {\n        background: rgba(0, 0, 0, 0.2);\n        padding: 10px;\n        border-radius: 8px;\n        font-size: 14px;\n        line-height: 1.5;\n        color: #ddd;\n    }\n    \n    .stats-row {\n        display: flex;\n        gap: 15px;\n    }\n    \n    .stat-item {\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        padding: 8px 12px;\n        border-radius: 8px;\n        background: rgba(255, 255, 255, 0.05);\n        border: 1px solid rgba(255, 255, 255, 0.1);\n    }\n    \n    .stat-item i {\n        font-size: 20px;\n        margin-bottom: 4px;\n    }\n    \n    .stat-item span {\n        font-size: 10px;\n        text-transform: uppercase;\n        opacity: 0.7;\n    }\n    \n    .stat-item strong {\n        font-size: 18px;\n        color: #FFD700;\n    }\n    \n    .stat-item.attack i { color: #ff4444; }\n    .stat-item.thwart i { color: #4444ff; }\n    .stat-item.defense i { color: #44ff44; }\n    .stat-item.recovery i { color: #ff44ff; }\n    \n    .combo-section {\n        background: linear-gradient(135deg, rgba(255, 100, 255, 0.1), rgba(100, 100, 255, 0.1));\n        border: 1px solid rgba(255, 100, 255, 0.3);\n        border-radius: 8px;\n        padding: 10px;\n    }\n    \n    .combo-section h5 {\n        margin: 0 0 8px 0;\n        color: #ff99ff;\n        font-size: 14px;\n    }\n    \n    .combo-list {\n        margin: 0;\n        padding-left: 20px;\n        font-size: 12px;\n        color: #ccc;\n    }\n    \n    .flavor-text {\n        font-style: italic;\n        color: #999;\n        font-size: 12px;\n        padding: 10px;\n        background: rgba(0, 0, 0, 0.2);\n        border-left: 3px solid #FFD700;\n    }\n    \n    .quick-actions {\n        position: absolute;\n        bottom: -40px;\n        left: 50%;\n        transform: translateX(-50%);\n        display: flex;\n        gap: 5px;\n        pointer-events: auto;\n    }\n    \n    .action-btn {\n        width: 35px;\n        height: 35px;\n        border-radius: 50%;\n        border: none;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        cursor: pointer;\n        transition: all 0.2s;\n        font-size: 16px;\n    }\n    \n    .action-btn.play {\n        background: #44ff44;\n        color: #000;\n    }\n    \n    .action-btn.discard {\n        background: #ff4444;\n        color: #fff;\n    }\n    \n    .action-btn.info {\n        background: #4444ff;\n        color: #fff;\n    }\n    \n    .action-btn:hover {\n        transform: scale(1.1);\n        box-shadow: 0 5px 15px rgba(0, 0, 0, 0.5);\n    }\n    \n    /* Card color classes */\n    .aggression { background: linear-gradient(135deg, #ff4444, #cc0000); }\n    .justice { background: linear-gradient(135deg, #ffff44, #cccc00); }\n    .leadership { background: linear-gradient(135deg, #4444ff, #0000cc); }\n    .protection { background: linear-gradient(135deg, #44ff44, #00cc00); }\n    .basic { background: linear-gradient(135deg, #999, #666); }\n    .hero { background: linear-gradient(135deg, #ff6600, #cc3300); }\n    .villain { background: linear-gradient(135deg, #9900ff, #6600cc); }\n    .encounter { background: linear-gradient(135deg, #ff0099, #cc0066); }\n    \n    @keyframes fadeIn {\n        from { opacity: 0; transform: scale(0.9); }\n        to { opacity: 1; transform: scale(1); }\n    }\n    \n    /* Mobile adjustments */\n    @media (max-width: 768px) {\n        .card-preview-container {\n            max-width: 90vw;\n        }\n        \n        .card-preview-content {\n            flex-direction: column;\n        }\n        \n        .card-image-section {\n            flex: none;\n            display: flex;\n            justify-content: center;\n        }\n    }\n</style>");
		return;
		IL_04ee:
		__builder.CloseElement();
		__builder.AddMarkupContent(55, "\n        \n        ");
		__builder.OpenElement(56, "div");
		__builder.AddAttribute(57, "class", "card-details-section");
		__builder.OpenElement(58, "h4");
		__builder.AddAttribute(59, "class", "card-name");
		__builder.AddContent(60, CurrentCard?.Name);
		__builder.CloseElement();
		__builder.AddMarkupContent(61, "\n            ");
		__builder.OpenElement(62, "div");
		__builder.AddAttribute(63, "class", "card-meta");
		__builder.OpenElement(64, "span");
		__builder.AddAttribute(65, "class", "card-type-badge " + GetCardColorClass());
		__builder.AddContent(66, CurrentCard?.CardType);
		__builder.CloseElement();
		CardDto? currentCard5 = CurrentCard;
		if (currentCard5 != null && currentCard5.Cost.HasValue)
		{
			__builder.OpenElement(67, "span");
			__builder.AddAttribute(68, "class", "card-cost-badge");
			__builder.AddContent(69, "Cost: ");
			__builder.AddContent(70, CurrentCard.Cost);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		CardDto? currentCard6 = CurrentCard;
		if (currentCard6 != null && currentCard6.Traits?.Any() == true)
		{
			__builder.OpenElement(71, "div");
			__builder.AddAttribute(72, "class", "traits-row");
			foreach (string trait in CurrentCard.Traits)
			{
				__builder.OpenElement(73, "span");
				__builder.AddAttribute(74, "class", "trait-badge");
				__builder.AddContent(75, trait);
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.OpenElement(76, "div");
		__builder.AddAttribute(77, "class", "card-text-full");
		__builder.AddContent(78, (MarkupString)FormatCardText(CurrentCard?.Text));
		__builder.CloseElement();
		CardDto? currentCard7 = CurrentCard;
		if (currentCard7 == null || !currentCard7.Attack.HasValue)
		{
			CardDto? currentCard8 = CurrentCard;
			if (currentCard8 == null || !currentCard8.Thwart.HasValue)
			{
				CardDto? currentCard9 = CurrentCard;
				if (currentCard9 == null || !currentCard9.Defense.HasValue)
				{
					CardDto? currentCard10 = CurrentCard;
					if (currentCard10 == null || !currentCard10.Recovery.HasValue)
					{
						goto IL_09de;
					}
				}
			}
		}
		__builder.OpenElement(79, "div");
		__builder.AddAttribute(80, "class", "stats-row");
		if (CurrentCard.Attack.HasValue)
		{
			__builder.OpenElement(81, "div");
			__builder.AddAttribute(82, "class", "stat-item attack");
			__builder.AddMarkupContent(83, "<i class=\"bi bi-sword\"></i>\n                            ");
			__builder.AddMarkupContent(84, "<span>Attack</span>\n                            ");
			__builder.OpenElement(85, "strong");
			__builder.AddContent(86, CurrentCard.Attack);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		if (CurrentCard.Thwart.HasValue)
		{
			__builder.OpenElement(87, "div");
			__builder.AddAttribute(88, "class", "stat-item thwart");
			__builder.AddMarkupContent(89, "<i class=\"bi bi-shield-check\"></i>\n                            ");
			__builder.AddMarkupContent(90, "<span>Thwart</span>\n                            ");
			__builder.OpenElement(91, "strong");
			__builder.AddContent(92, CurrentCard.Thwart);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		if (CurrentCard.Defense.HasValue)
		{
			__builder.OpenElement(93, "div");
			__builder.AddAttribute(94, "class", "stat-item defense");
			__builder.AddMarkupContent(95, "<i class=\"bi bi-shield-fill\"></i>\n                            ");
			__builder.AddMarkupContent(96, "<span>Defense</span>\n                            ");
			__builder.OpenElement(97, "strong");
			__builder.AddContent(98, CurrentCard.Defense);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		if (CurrentCard.Recovery.HasValue)
		{
			__builder.OpenElement(99, "div");
			__builder.AddAttribute(100, "class", "stat-item recovery");
			__builder.AddMarkupContent(101, "<i class=\"bi bi-heart-fill\"></i>\n                            ");
			__builder.AddMarkupContent(102, "<span>Recovery</span>\n                            ");
			__builder.OpenElement(103, "strong");
			__builder.AddContent(104, CurrentCard.Recovery);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		goto IL_09de;
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (firstRender)
		{
			await JS.InvokeVoidAsync("cardPreview.initialize", DotNetObjectReference.Create(this));
		}
	}

	[JSInvokable]
	public async Task ShowPreview(CardDto card, double x, double y, bool showActions = false)
	{
		CurrentCard = card;
		ShowQuickActions = showActions;
		Combos = GetCardCombos(card);
		await JS.InvokeVoidAsync("cardPreview.show", x, y);
		StateHasChanged();
	}

	[JSInvokable]
	public async Task HidePreview()
	{
		await JS.InvokeVoidAsync("cardPreview.hide");
	}

	private string GetCardColorClass()
	{
		return CurrentCard?.Aspect?.ToLower() ?? CurrentCard?.CardType?.ToLower() ?? "basic";
	}

	private string FormatCardText(string? text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return "";
		}
		text = text.Replace("[energy]", "⚡").Replace("[physical]", "\ud83d\udcaa").Replace("[mental]", "\ud83e\udde0")
			.Replace("[wild]", "\ud83c\udf1f")
			.Replace("[per_hero]", "\ud83d\udc65");
		string[] array = new string[7] { "Action:", "Response:", "Interrupt:", "Setup:", "Forced:", "When Revealed:", "Boost:" };
		foreach (string text2 in array)
		{
			text = text.Replace(text2, "<strong>" + text2 + "</strong>");
		}
		text = Regex.Replace(text, "\\(([^)]+)\\)", "<em>($1)</em>");
		return text;
	}

	private List<string> GetCardCombos(CardDto card)
	{
		List<string> list = new List<string>();
		if (card.CardType == "ally")
		{
			list.Add("Leadership cards that ready allies");
			list.Add("Upgrades that boost ally stats");
		}
		else if (card.CardType == "event")
		{
			List<string> tags = card.Tags;
			if (tags != null && tags.Contains("attack"))
			{
				list.Add("Cards that boost attack damage");
				list.Add("Mean Swing for extra damage");
			}
			else
			{
				List<string> tags2 = card.Tags;
				if (tags2 != null && tags2.Contains("thwart"))
				{
					list.Add("Cards that remove additional threat");
					list.Add("Clear the Area for scheme control");
				}
			}
		}
		else if (card.CardType == "upgrade")
		{
			list.Add("Cards that benefit from upgrades in play");
			list.Add("Other upgrades with synergy");
		}
		return list;
	}

	private async Task PlayCard()
	{
		await JS.InvokeVoidAsync("cardPreview.triggerPlay", CurrentCard?.Id);
		await HidePreview();
	}

	private async Task DiscardCard()
	{
		await JS.InvokeVoidAsync("cardPreview.triggerDiscard", CurrentCard?.Id);
		await HidePreview();
	}

	private async Task ShowMoreInfo()
	{
		await JS.InvokeVoidAsync("window.open", "https://marvelcdb.com/card/" + CurrentCard?.MarvelCdbId, "_blank");
	}
}
