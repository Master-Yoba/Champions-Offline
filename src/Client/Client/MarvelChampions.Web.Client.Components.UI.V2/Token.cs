using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public class Token : ComponentBase
{
	[Parameter]
	[EditorRequired]
	public string Icon { get; set; } = "boost";

	[Parameter]
	public int Count { get; set; }

	[Parameter]
	public string? Variant { get; set; }

	[Parameter]
	public string? Label { get; set; }

	[Parameter]
	public string? Tooltip { get; set; }

	[Parameter]
	public bool ShowPlus { get; set; }

	[Parameter]
	public bool ShowLabel { get; set; }

	[Parameter]
	public string? Class { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "span");
		__builder.AddAttribute(1, "class", "token " + ((Variant == null) ? "" : ("token--" + Variant)) + " " + Class);
		__builder.AddAttribute(2, "title", Tooltip);
		__builder.AddAttribute(3, "role", "img");
		__builder.AddAttribute(4, "aria-label", Tooltip ?? $"{Count} {Label}");
		__builder.OpenComponent<Glyph>(5);
		__builder.AddComponentParameter(6, "Name", RuntimeHelpers.TypeCheck(Icon));
		__builder.AddComponentParameter(7, "Size", RuntimeHelpers.TypeCheck(12));
		__builder.CloseComponent();
		__builder.AddMarkupContent(8, "\n    ");
		__builder.OpenElement(9, "span");
		__builder.AddAttribute(10, "class", "token__n");
		__builder.AddContent(11, ShowPlus ? "+" : "");
		__builder.AddContent(12, Count);
		__builder.CloseElement();
		if (ShowLabel && !string.IsNullOrEmpty(Label))
		{
			__builder.OpenElement(13, "span");
			__builder.AddAttribute(14, "class", "token__label");
			__builder.AddContent(15, Label);
			__builder.CloseElement();
		}
		__builder.CloseElement();
	}
}
