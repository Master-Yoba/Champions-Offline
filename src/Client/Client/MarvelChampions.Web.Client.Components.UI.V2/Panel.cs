using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public class Panel : ComponentBase
{
	[Parameter]
	public string? Title { get; set; }

	[Parameter]
	public string? Variant { get; set; }

	[Parameter]
	public RenderFragment? Actions { get; set; }

	[Parameter]
	public RenderFragment? ChildContent { get; set; }

	[Parameter]
	public string? Class { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "section");
		__builder.AddAttribute(1, "class", "panel " + ((Variant == null) ? "" : ("panel--" + Variant)) + " " + Class);
		if (!string.IsNullOrEmpty(Title) || Actions != null)
		{
			__builder.OpenElement(2, "header");
			__builder.AddAttribute(3, "class", "panel__head");
			__builder.OpenElement(4, "h2");
			__builder.AddAttribute(5, "class", "t-label t-label--lg");
			__builder.AddContent(6, Title);
			__builder.CloseElement();
			if (Actions != null)
			{
				__builder.OpenElement(7, "div");
				__builder.AddAttribute(8, "class", "row row--2");
				__builder.AddContent(9, Actions);
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.AddContent(10, ChildContent);
		__builder.CloseElement();
	}
}
