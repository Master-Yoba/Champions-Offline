using System.Collections.Generic;
using System.Linq;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class BoostReveal : ComponentBase
{
	[Parameter]
	public List<BoostCardDto>? Cards { get; set; }

	[Parameter]
	public bool Compact { get; set; }

	private int Total => Cards?.Sum((BoostCardDto c) => c.BoostIcons) ?? 0;

	private string Label => $"{Cards?.Count ?? 0} boost card(s) revealed, {Total} boost icons in total";

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		List<BoostCardDto> cards = Cards;
		if (cards == null || cards.Count <= 0)
		{
			return;
		}
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "boost " + (Compact ? "boost--compact" : ""));
		__builder.AddAttribute(2, "role", "group");
		__builder.AddAttribute(3, "aria-label", Label);
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "boost__head");
		__builder.AddMarkupContent(6, "<span class=\"t-label t-label--accent\">Boost revealed</span>\n            ");
		__builder.OpenElement(7, "span");
		__builder.AddAttribute(8, "class", "boost__total");
		__builder.OpenComponent<Glyph>(9);
		__builder.AddComponentParameter(10, "Name", "boost");
		__builder.AddComponentParameter(11, "Size", RuntimeHelpers.TypeCheck(12));
		__builder.CloseComponent();
		__builder.AddMarkupContent(12, "\n                ");
		__builder.OpenElement(13, "b");
		__builder.AddContent(14, "+");
		__builder.AddContent(15, Total);
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(16, "\n        ");
		__builder.OpenElement(17, "div");
		__builder.AddAttribute(18, "class", "boost__cards");
		foreach (BoostCardDto card in Cards)
		{
			__builder.OpenElement(19, "div");
			__builder.AddAttribute(20, "class", "boost__card");
			__builder.OpenComponent<Card>(21);
			__builder.AddComponentParameter(22, "Art", RuntimeHelpers.TypeCheck(card.ImageUrl));
			__builder.AddComponentParameter(23, "Name", RuntimeHelpers.TypeCheck(card.Name));
			__builder.AddComponentParameter(24, "Size", RuntimeHelpers.TypeCheck(Compact ? "mini" : "board"));
			__builder.AddComponentParameter(25, "Wide", RuntimeHelpers.TypeCheck(CardShape.IsWide(card.Type)));
			__builder.AddComponentParameter(26, "AriaLabel", RuntimeHelpers.TypeCheck(CardLabel(card)));
			__builder.AddComponentParameter(27, "TapToZoom", RuntimeHelpers.TypeCheck(value: true));
			__builder.CloseComponent();
			__builder.AddMarkupContent(28, "\n                    ");
			__builder.OpenElement(29, "span");
			__builder.AddAttribute(30, "class", "boost__icons");
			__builder.AddAttribute(31, "aria-hidden", "true");
			__builder.AddContent(32, "+");
			__builder.AddContent(33, card.BoostIcons);
			__builder.CloseElement();
			if (card.HasSurge)
			{
				__builder.OpenElement(34, "span");
				__builder.AddAttribute(35, "class", "boost__surge");
				__builder.OpenComponent<Glyph>(36);
				__builder.AddComponentParameter(37, "Name", "surge");
				__builder.AddComponentParameter(38, "Size", RuntimeHelpers.TypeCheck(11));
				__builder.CloseComponent();
				__builder.AddContent(39, " Surge");
				__builder.CloseElement();
			}
			if (!Compact && !string.IsNullOrWhiteSpace(card.BoostAbilityText))
			{
				__builder.OpenElement(40, "span");
				__builder.AddAttribute(41, "class", "boost__text");
				__builder.AddContent(42, card.BoostAbilityText);
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private static string CardLabel(BoostCardDto b)
	{
		if (b.HasSurge)
		{
			return $"{b.Name}, {b.BoostIcons} boost, surge";
		}
		return $"{b.Name}, {b.BoostIcons} boost";
	}
}
