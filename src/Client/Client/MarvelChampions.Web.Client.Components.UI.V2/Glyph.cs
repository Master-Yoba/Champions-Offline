using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public class Glyph : ComponentBase
{
	[Parameter]
	[EditorRequired]
	public string Name { get; set; } = "unknown";

	[Parameter]
	public int Size { get; set; } = 16;

	[Parameter]
	public string? Title { get; set; }

	[Parameter]
	public string? Class { get; set; }

	private string SizeClass => Size switch
	{
		12 => "icon--12",
		14 => "icon--14",
		20 => "icon--20",
		24 => "icon--24",
		32 => "icon--32",
		_ => "",
	};

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "svg");
		__builder.AddAttribute(1, "class", "icon " + SizeClass + " " + Class);
		__builder.AddAttribute(2, "viewBox", "0 0 24 24");
		__builder.AddAttribute(3, "role", string.IsNullOrEmpty(Title) ? "presentation" : "img");
		__builder.AddAttribute(4, "aria-hidden", string.IsNullOrEmpty(Title) ? "true" : null);
		__builder.AddAttribute(5, "aria-label", string.IsNullOrEmpty(Title) ? null : Title);
		__builder.AddAttribute(6, "focusable", "false");
		if (!string.IsNullOrEmpty(Title))
		{
			__builder.OpenElement(7, "title");
			__builder.AddContent(8, Title);
			__builder.CloseElement();
		}
		__builder.AddContent(9, (MarkupString)IconSet.Get(Name));
		__builder.CloseElement();
	}
}
