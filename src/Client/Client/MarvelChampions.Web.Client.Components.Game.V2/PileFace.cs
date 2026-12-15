using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class PileFace : ComponentBase
{
	[Parameter]
	public string Kind { get; set; } = "player";

	[Parameter]
	public int Count { get; set; }

	[Parameter]
	public CardDto? Top { get; set; }

	[Parameter]
	public string Label { get; set; } = "";

	[Parameter]
	public string LabelClass { get; set; } = "t-label";

	[Parameter]
	public string? Sub { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "span");
		__builder.AddAttribute(1, "class", "pileface");
		__builder.OpenElement(2, "span");
		__builder.AddAttribute(3, "class", "pileface__card " + ((Count > 1) ? "pileface__card--stack" : ""));
		if (Count == 0)
		{
			__builder.AddMarkupContent(4, "<span class=\"pileface__empty\"></span>");
		}
		else
		{
			CardDto top = Top;
			if (top != null)
			{
				string imageUrl = top.ImageUrl;
				if (imageUrl != null && imageUrl.Length > 0)
				{
					__builder.OpenElement(5, "img");
					__builder.AddAttribute(6, "class", "pileface__face " + (CardShape.IsWide(Top.Type) ? "pileface__face--wide" : ""));
					__builder.AddAttribute(7, "src", imageUrl);
					__builder.AddAttribute(8, "alt");
					__builder.AddAttribute(9, "loading", "lazy");
					__builder.AddAttribute(10, "draggable", "false");
					__builder.CloseElement();
					goto IL_0148;
				}
			}
			__builder.OpenElement(11, "span");
			__builder.AddAttribute(12, "class", "pileface__face card-back--" + Kind);
			__builder.CloseElement();
		}
		goto IL_0148;
		IL_0148:
		__builder.OpenElement(13, "span");
		__builder.AddAttribute(14, "class", "pileface__n t-num");
		__builder.AddContent(15, Count);
		__builder.CloseElement();
		__builder.CloseElement();
		string sub = Sub;
		if (sub != null && sub.Length > 0)
		{
			__builder.OpenElement(16, "span");
			__builder.AddAttribute(17, "class", "pileface__text");
			__builder.OpenElement(18, "span");
			__builder.AddAttribute(19, "class", LabelClass);
			__builder.AddContent(20, Label);
			__builder.CloseElement();
			__builder.OpenElement(21, "span");
			__builder.AddAttribute(22, "class", "pileface__sub");
			__builder.AddContent(23, Sub);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(24, "span");
			__builder.AddAttribute(25, "class", LabelClass);
			__builder.AddContent(26, Label);
			__builder.CloseElement();
		}
		__builder.CloseElement();
	}
}
