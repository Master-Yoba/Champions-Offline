using System;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public class CaptionBox : ComponentBase
{
	private readonly string _id = Guid.NewGuid().ToString("N").Substring(0, 8);

	[Parameter]
	public string? Source { get; set; }

	[Parameter]
	[EditorRequired]
	public string Text { get; set; } = "";

	[Parameter]
	public string? Hint { get; set; }

	[Parameter]
	public string Tone { get; set; } = "prompt";

	[Parameter]
	public RenderFragment? Actions { get; set; }

	[Parameter]
	public RenderFragment? Media { get; set; }

	[Parameter]
	public string? Class { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "caption " + ((Tone == "result") ? "caption--result" : "") + " " + Class);
		__builder.AddAttribute(2, "role", (Tone == "beat") ? null : "group");
		__builder.AddAttribute(3, "aria-labelledby", "cap-" + _id);
		if (Media != null)
		{
			__builder.OpenElement(4, "div");
			__builder.AddAttribute(5, "class", "caption__media");
			__builder.AddContent(6, Media);
			__builder.CloseElement();
		}
		if (!string.IsNullOrEmpty(Source))
		{
			__builder.OpenElement(7, "div");
			__builder.AddAttribute(8, "class", "caption__from");
			__builder.AddContent(9, Source);
			__builder.CloseElement();
		}
		__builder.OpenElement(10, "div");
		__builder.AddAttribute(11, "class", "caption__text");
		__builder.AddAttribute(12, "id", "cap-" + _id);
		__builder.OpenComponent<RulesText>(13);
		__builder.AddComponentParameter(14, "Text", RuntimeHelpers.TypeCheck(Text));
		__builder.CloseComponent();
		__builder.CloseElement();
		if (!string.IsNullOrEmpty(Hint))
		{
			__builder.OpenElement(15, "p");
			__builder.AddAttribute(16, "class", "caption__hint");
			__builder.AddContent(17, Hint);
			__builder.CloseElement();
		}
		if (Actions != null)
		{
			__builder.OpenElement(18, "div");
			__builder.AddAttribute(19, "class", "caption__acts");
			__builder.AddContent(20, Actions);
			__builder.CloseElement();
		}
		__builder.CloseElement();
	}
}
