using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Game;

public class InvocationDeck : ComponentBase
{
	[Parameter]
	public List<CardDto>? Cards { get; set; }

	[Parameter]
	public CardDto? TopCard { get; set; }

	[Parameter]
	public int DeckCount { get; set; }

	[Parameter]
	public int DiscardCount { get; set; }

	[Parameter]
	public bool IsVisible { get; set; }

	[Parameter]
	public EventCallback<CardDto> OnCardClick { get; set; }

	[Parameter]
	public EventCallback<(bool hover, CardDto card)> OnCardHover { get; set; }

	[Parameter]
	public EventCallback OnDeckClick { get; set; }

	[Parameter]
	public EventCallback OnDiscardClick { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "invocation-deck-container " + (IsVisible ? "visible" : ""));
		__builder.AddAttribute(2, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, OnDeckClick));
		if (TopCard != null)
		{
			__builder.OpenElement(3, "div");
			__builder.AddAttribute(4, "class", "invocation-deck");
			__builder.OpenElement(5, "div");
			__builder.AddAttribute(6, "class", "deck-count");
			__builder.AddContent(7, DeckCount);
			__builder.CloseElement();
			__builder.AddMarkupContent(8, "\n            ");
			__builder.OpenComponent<CardDisplay>(9);
			__builder.AddComponentParameter(10, "Card", RuntimeHelpers.TypeCheck(TopCard));
			__builder.AddComponentParameter(11, "ShowZoom", "false");
			__builder.AddComponentParameter(12, "OnClick", (Func<Task>)(() => OnCardClick.InvokeAsync(TopCard)));
			__builder.AddComponentParameter(13, "OnHover", (Func<bool, Task>)((bool hover) => OnCardHover.InvokeAsync((hover, TopCard))));
			__builder.CloseComponent();
			__builder.AddMarkupContent(14, "\n            ");
			__builder.AddMarkupContent(15, "<div class=\"deck-label\">Invocation</div>");
			__builder.CloseElement();
		}
		else if (DeckCount > 0)
		{
			__builder.OpenElement(16, "div");
			__builder.AddAttribute(17, "class", "invocation-deck deck-back");
			__builder.OpenElement(18, "div");
			__builder.AddAttribute(19, "class", "deck-count");
			__builder.AddContent(20, DeckCount);
			__builder.CloseElement();
			__builder.AddMarkupContent(21, "\n            ");
			__builder.AddMarkupContent(22, "<div class=\"deck-placeholder\"><i class=\"fas fa-layer-group\"></i></div>\n            ");
			__builder.AddMarkupContent(23, "<div class=\"deck-label\">Invocation</div>");
			__builder.CloseElement();
		}
		if (DiscardCount > 0)
		{
			__builder.OpenElement(24, "div");
			__builder.AddAttribute(25, "class", "invocation-discard");
			__builder.AddAttribute(26, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, OnDiscardClick));
			__builder.OpenElement(27, "div");
			__builder.AddAttribute(28, "class", "discard-count");
			__builder.AddContent(29, DiscardCount);
			__builder.CloseElement();
			__builder.AddMarkupContent(30, "\n            ");
			__builder.AddMarkupContent(31, "<div class=\"discard-label\">Discard</div>");
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(32, "\n\n\n");
		__builder.AddMarkupContent(33, "<style>\n    .invocation-deck-container {\n        position: absolute;\n        right: 20px;\n        top: 50%;\n        transform: translateY(-50%);\n        display: none;\n        flex-direction: column;\n        gap: 10px;\n        z-index: 10;\n    }\n    \n    .invocation-deck-container.visible {\n        display: flex;\n    }\n    \n    .invocation-deck {\n        position: relative;\n        width: 120px;\n        height: 168px;\n        border: 2px solid #6b46c1;\n        border-radius: 8px;\n        background: linear-gradient(135deg, #6b46c1 0%, #4a148c 100%);\n        cursor: pointer;\n        transition: transform 0.2s;\n        box-shadow: 0 4px 8px rgba(107, 70, 193, 0.3);\n    }\n    \n    .invocation-deck:hover {\n        transform: scale(1.05);\n        box-shadow: 0 6px 12px rgba(107, 70, 193, 0.5);\n    }\n    \n    .invocation-deck.deck-back {\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        background: linear-gradient(135deg, #4a148c 0%, #6b46c1 100%);\n    }\n    \n    .deck-placeholder {\n        font-size: 48px;\n        color: rgba(255, 255, 255, 0.3);\n    }\n    \n    .deck-count {\n        position: absolute;\n        top: 5px;\n        right: 5px;\n        background: rgba(0, 0, 0, 0.7);\n        color: white;\n        padding: 2px 8px;\n        border-radius: 12px;\n        font-size: 14px;\n        font-weight: bold;\n        z-index: 1;\n    }\n    \n    .deck-label {\n        position: absolute;\n        bottom: 5px;\n        left: 0;\n        right: 0;\n        text-align: center;\n        color: white;\n        font-size: 12px;\n        font-weight: bold;\n        text-shadow: 0 1px 2px rgba(0, 0, 0, 0.8);\n    }\n    \n    .invocation-discard {\n        position: relative;\n        width: 120px;\n        height: 40px;\n        border: 1px solid #6b46c1;\n        border-radius: 4px;\n        background: rgba(107, 70, 193, 0.1);\n        cursor: pointer;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        transition: background 0.2s;\n    }\n    \n    .invocation-discard:hover {\n        background: rgba(107, 70, 193, 0.2);\n    }\n    \n    .discard-count {\n        position: absolute;\n        top: 2px;\n        right: 5px;\n        background: #6b46c1;\n        color: white;\n        padding: 1px 5px;\n        border-radius: 10px;\n        font-size: 11px;\n        font-weight: bold;\n    }\n    \n    .discard-label {\n        color: #6b46c1;\n        font-size: 11px;\n        font-weight: bold;\n    }\n</style>");
	}
}
