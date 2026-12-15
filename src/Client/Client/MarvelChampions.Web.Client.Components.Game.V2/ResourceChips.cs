using System.Collections.Generic;
using System.Linq;
using MarvelChampions.Web.Client.Components.UI.V2;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class ResourceChips : ComponentBase
{
	[Parameter]
	public List<ResourceCount> Items { get; set; } = new List<ResourceCount>();

	[Parameter]
	public int Bonus { get; set; }

	[Parameter]
	public string? Label { get; set; }

	[Parameter]
	public string? Class { get; set; }

	private string AriaText
	{
		get
		{
			string label = Label;
			return ((label != null && label.Length > 0) ? (label + ": ") : "") + ((Items.Count == 0) ? "none" : string.Join(", ", Items.Select((ResourceCount r) => $"{r.Amount} {r.Symbol}"))) + ((Bonus > 0) ? $", plus {Bonus} bonus" : "");
		}
	}

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (Items.Count <= 0 && Bonus <= 0)
		{
			return;
		}
		__builder.OpenElement(0, "span");
		__builder.AddAttribute(1, "class", "rchips " + Class);
		__builder.AddAttribute(2, "aria-label", AriaText);
		if (!string.IsNullOrEmpty(Label))
		{
			__builder.OpenElement(3, "span");
			__builder.AddAttribute(4, "class", "rchips__label t-label");
			__builder.AddContent(5, Label);
			__builder.CloseElement();
		}
		foreach (ResourceCount item in Items)
		{
			__builder.OpenElement(6, "span");
			__builder.AddAttribute(7, "class", "rchip");
			__builder.AddAttribute(8, "style", "color:var(--res-" + item.Symbol + ")");
			__builder.AddAttribute(9, "title", $"{item.Amount} {item.Symbol}");
			__builder.OpenComponent<Glyph>(10);
			__builder.AddComponentParameter(11, "Name", RuntimeHelpers.TypeCheck("res-" + item.Symbol));
			__builder.AddComponentParameter(12, "Size", RuntimeHelpers.TypeCheck(15));
			__builder.CloseComponent();
			__builder.AddMarkupContent(13, "\n                ");
			__builder.OpenElement(14, "span");
			__builder.AddAttribute(15, "class", "rchip__n");
			__builder.AddContent(16, item.Amount);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		if (Bonus > 0)
		{
			__builder.OpenElement(17, "span");
			__builder.AddAttribute(18, "class", "rchip rchip--bonus");
			__builder.AddAttribute(19, "title", "Worth more than printed toward this card");
			__builder.AddContent(20, "+");
			__builder.AddContent(21, Bonus);
			__builder.CloseElement();
		}
		__builder.CloseElement();
	}
}
