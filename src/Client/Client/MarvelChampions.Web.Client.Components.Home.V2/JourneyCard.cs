using MarvelChampions.Web.Client.Components.UI.V2;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.Home.V2;

public class JourneyCard : ComponentBase
{
	[Parameter]
	[EditorRequired]
	public string Label { get; set; } = "";

	[Parameter]
	public string? Tag { get; set; }

	[Parameter]
	public bool TagIsNew { get; set; }

	[Parameter]
	public string Tone { get; set; } = "var(--line-3)";

	[Parameter]
	public bool Beta { get; set; }

	[Parameter]
	[EditorRequired]
	public string Figure { get; set; } = "";

	[Parameter]
	public string? FigureOf { get; set; }

	[Parameter]
	public string? Line { get; set; }

	[Parameter]
	public string? NextLead { get; set; }

	[Parameter]
	[EditorRequired]
	public string Next { get; set; } = "";

	[Parameter]
	[EditorRequired]
	public string Href { get; set; } = "";

	[Parameter]
	public RenderFragment? ChildContent { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "article");
		__builder.AddAttribute(1, "class", "journey " + (Beta ? "is-beta" : ""));
		__builder.AddAttribute(2, "style", "--j:" + Tone);
		__builder.OpenElement(3, "header");
		__builder.AddAttribute(4, "class", "journey__head");
		__builder.OpenElement(5, "span");
		__builder.AddAttribute(6, "class", "journey__label");
		__builder.AddContent(7, Label);
		__builder.CloseElement();
		if (!string.IsNullOrEmpty(Tag))
		{
			__builder.OpenElement(8, "span");
			__builder.AddAttribute(9, "class", "journey__tag " + (TagIsNew ? "is-new" : ""));
			__builder.AddContent(10, Tag);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(11, "\n    ");
		__builder.OpenElement(12, "div");
		__builder.AddAttribute(13, "class", "journey__figure");
		__builder.OpenElement(14, "span");
		__builder.AddAttribute(15, "class", "t-num");
		__builder.AddContent(16, Figure);
		__builder.CloseElement();
		if (!string.IsNullOrEmpty(FigureOf))
		{
			__builder.OpenElement(17, "span");
			__builder.AddAttribute(18, "class", "journey__of");
			__builder.AddContent(19, FigureOf);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(20, "\n    ");
		__builder.AddContent(21, ChildContent);
		if (!string.IsNullOrEmpty(Line))
		{
			__builder.OpenElement(22, "p");
			__builder.AddAttribute(23, "class", "journey__line t-small t-ink-2");
			__builder.AddContent(24, Line);
			__builder.CloseElement();
		}
		__builder.OpenElement(25, "a");
		__builder.AddAttribute(26, "class", "journey__next");
		__builder.AddAttribute(27, "href", Href);
		if (!string.IsNullOrEmpty(NextLead))
		{
			__builder.OpenElement(28, "span");
			__builder.AddAttribute(29, "class", "t-ink-3");
			__builder.AddContent(30, NextLead);
			__builder.CloseElement();
		}
		__builder.OpenElement(31, "span");
		__builder.AddAttribute(32, "class", "journey__nexttext");
		__builder.AddContent(33, Next);
		__builder.CloseElement();
		__builder.AddMarkupContent(34, "\n        ");
		__builder.OpenComponent<Glyph>(35);
		__builder.AddComponentParameter(36, "Name", "chevron-right");
		__builder.AddComponentParameter(37, "Size", RuntimeHelpers.TypeCheck(14));
		__builder.AddComponentParameter(38, "Class", "journey__go");
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.CloseElement();
	}
}
