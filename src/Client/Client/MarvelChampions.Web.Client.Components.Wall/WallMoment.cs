using System.Collections.Generic;
using System.Linq;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.Wall;

public class WallMoment : ComponentBase
{
	[Parameter]
	[EditorRequired]
	public List<AltArtSquareDto> Squares { get; set; } = new List<AltArtSquareDto>();

	[Parameter]
	public EventCallback OnClose { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "moment");
		__builder.AddAttribute(2, "role", "dialog");
		__builder.AddAttribute(3, "aria-modal", "true");
		__builder.AddAttribute(4, "aria-label", "Alternate art earned");
		__builder.OpenElement(5, "div");
		__builder.AddAttribute(6, "class", "moment__panel");
		__builder.AddMarkupContent(7, "<div class=\"page__eyebrow\">The Wall</div>\n        ");
		__builder.OpenElement(8, "h2");
		__builder.AddAttribute(9, "class", "moment__title");
		__builder.AddContent(10, (Squares.Count == 1) ? "You've earned an alternate art." : $"You've earned {Squares.Count} alternate arts.");
		__builder.CloseElement();
		__builder.AddMarkupContent(11, "\n        ");
		__builder.AddMarkupContent(12, "<p class=\"t-small t-ink-2\">Switched on already. Each one has a switch on the wall if you want the original back.</p>\n        ");
		__builder.OpenElement(13, "div");
		__builder.AddAttribute(14, "class", "moment__grid");
		foreach (AltArtSquareDto item in Squares.Take(12))
		{
			__builder.OpenElement(15, "div");
			__builder.AddAttribute(16, "class", "moment__tile");
			__builder.AddAttribute(17, "title", item.Condition);
			if (!string.IsNullOrEmpty(item.AltArtUrl ?? item.BaseArtUrl))
			{
				__builder.OpenElement(18, "img");
				__builder.AddAttribute(19, "src", item.AltArtUrl ?? item.BaseArtUrl);
				__builder.AddAttribute(20, "alt");
				__builder.CloseElement();
			}
			__builder.OpenElement(21, "span");
			__builder.AddAttribute(22, "class", "moment__name");
			__builder.AddContent(23, item.Name);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		if (Squares.Count > 12)
		{
			__builder.OpenElement(24, "p");
			__builder.AddAttribute(25, "class", "t-small t-ink-3");
			__builder.AddContent(26, "and ");
			__builder.AddContent(27, Squares.Count - 12);
			__builder.AddContent(28, " more on the wall.");
			__builder.CloseElement();
		}
		__builder.OpenElement(29, "div");
		__builder.AddAttribute(30, "class", "moment__acts");
		__builder.OpenComponent<Button>(31);
		__builder.AddComponentParameter(32, "Weight", "primary");
		__builder.AddComponentParameter(33, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnClose)));
		__builder.AddAttribute(34, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(35, "To the wall");
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
	}
}
