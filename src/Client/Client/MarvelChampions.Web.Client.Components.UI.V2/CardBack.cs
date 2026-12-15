using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public class CardBack : ComponentBase
{
	[Parameter]
	public string Kind { get; set; } = "encounter";

	[Parameter]
	public int Count { get; set; }

	[Parameter]
	public string Label { get; set; } = "Deck";

	[Parameter]
	public string Size { get; set; } = "mini";

	[Parameter]
	public bool ShowLabel { get; set; } = true;

	[Parameter]
	public string? Class { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "card card--" + Size + " " + Class);
		__builder.OpenElement(2, "div");
		__builder.AddAttribute(3, "class", "card-obj card-back card-back--" + Kind + " " + ((Count > 1) ? "card-stack" : "") + " card__art");
		__builder.AddAttribute(4, "role", "img");
		__builder.AddAttribute(5, "aria-label", (Count > 0) ? $"{Label}, {Count} cards" : "Face-down card");
		if (Count > 0)
		{
			__builder.OpenElement(6, "span");
			__builder.AddAttribute(7, "class", "cardback__n t-num t-num--lg");
			__builder.AddContent(8, Count);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		if (ShowLabel && Count > 0)
		{
			__builder.OpenElement(9, "div");
			__builder.AddAttribute(10, "class", "t-label");
			__builder.AddAttribute(11, "style", "margin-top:6px;text-align:center");
			__builder.AddContent(12, Label);
			__builder.CloseElement();
		}
		__builder.CloseElement();
	}
}
