using System.Collections.Generic;
using System.Linq;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.Home.V2;

public class RandomScenario : ComponentBase
{
	[Parameter]
	public SimpleVillain? Villain { get; set; }

	[Parameter]
	public List<string> Modules { get; set; } = new List<string>();

	[Parameter]
	public string? Stage1 { get; set; }

	[Parameter]
	public string? Stage2 { get; set; }

	[Parameter]
	public bool Busy { get; set; }

	[Parameter]
	public string? Error { get; set; }

	[Parameter]
	public bool StartBlocked { get; set; }

	[Parameter]
	public string? StartBlockedReason { get; set; }

	[Parameter]
	public EventCallback OnRoll { get; set; }

	[Parameter]
	public EventCallback OnStart { get; set; }

	[Parameter]
	public string? Art { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "section");
		__builder.AddAttribute(1, "class", "rotate roll");
		__builder.OpenElement(2, "div");
		__builder.AddAttribute(3, "class", "rotate__card " + ((Art == null) ? "is-down" : ""));
		if (Art != null)
		{
			__builder.OpenElement(4, "img");
			__builder.AddAttribute(5, "src", Art);
			__builder.AddAttribute(6, "alt");
			__builder.AddAttribute(7, "loading", "lazy");
			__builder.AddAttribute(8, "onerror", "mcUi.artMissing(this)");
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(9, "\n    ");
		__builder.OpenElement(10, "div");
		__builder.AddAttribute(11, "class", "rotate__body");
		__builder.AddMarkupContent(12, "<header class=\"rotate__head\"><div class=\"page__eyebrow\">Random scenario</div></header>");
		if (Villain == null)
		{
			__builder.AddMarkupContent(13, "<p class=\"t-prose t-ink-2\">\n            Any villain, at your difficulty. Required sets stay; the recommended ones\n            get swapped for random ones.\n        </p>");
		}
		else
		{
			__builder.OpenElement(14, "h2");
			__builder.AddAttribute(15, "class", "rotate__name");
			__builder.AddContent(16, Villain.Name);
			__builder.CloseElement();
			__builder.AddMarkupContent(17, "\n        ");
			__builder.OpenElement(18, "p");
			__builder.AddAttribute(19, "class", "rotate__line");
			if (Modules.Count > 0)
			{
				__builder.AddMarkupContent(20, "<span class=\"t-ink-3\">with </span>\n                ");
				__builder.OpenElement(21, "span");
				__builder.AddAttribute(22, "class", "rotate__villain");
				__builder.AddContent(23, string.Join(", ", Modules));
				__builder.CloseElement();
			}
			else
			{
				__builder.AddMarkupContent(24, "<span class=\"t-ink-3\">no modular sets</span>");
			}
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(Stage1) || !string.IsNullOrEmpty(Stage2))
			{
				__builder.OpenElement(25, "p");
				__builder.AddAttribute(26, "class", "t-small t-ink-3 rotate__notes");
				__builder.AddContent(27, string.Join(" → ", new string[2] { Stage1, Stage2 }.Where((string s) => !string.IsNullOrEmpty(s))));
				__builder.CloseElement();
			}
		}
		__builder.OpenElement(28, "div");
		__builder.AddAttribute(29, "class", "rotate__acts");
		if (Villain == null)
		{
			__builder.OpenComponent<Button>(30);
			__builder.AddComponentParameter(31, "Weight", "primary");
			__builder.AddComponentParameter(32, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnRoll)));
			__builder.AddComponentParameter(33, "Disabled", RuntimeHelpers.TypeCheck(Busy));
			__builder.AddAttribute(34, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(35, "Roll");
			}));
			__builder.CloseComponent();
		}
		else
		{
			__builder.OpenComponent<Button>(36);
			__builder.AddComponentParameter(37, "Weight", "primary");
			__builder.AddComponentParameter(38, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnStart)));
			__builder.AddComponentParameter(39, "Disabled", RuntimeHelpers.TypeCheck(Busy || StartBlocked));
			__builder.AddComponentParameter(40, "Title", RuntimeHelpers.TypeCheck(StartBlockedReason));
			__builder.AddAttribute(41, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(42, Busy ? "Starting…" : "Play it");
			}));
			__builder.CloseComponent();
			__builder.AddMarkupContent(43, "\n            ");
			__builder.OpenComponent<Button>(44);
			__builder.AddComponentParameter(45, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnRoll)));
			__builder.AddComponentParameter(46, "Disabled", RuntimeHelpers.TypeCheck(Busy));
			__builder.AddAttribute(47, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(48, "Re-roll");
			}));
			__builder.CloseComponent();
		}
		__builder.CloseElement();
		if (!string.IsNullOrEmpty(Error))
		{
			__builder.OpenElement(49, "p");
			__builder.AddAttribute(50, "class", "t-small t-danger");
			__builder.AddContent(51, Error);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}
}
