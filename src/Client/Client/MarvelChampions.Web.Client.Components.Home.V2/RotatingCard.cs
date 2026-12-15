using System.Collections.Generic;
using System.Linq;
using MarvelChampions.Web.Client.Components.Game;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.Home.V2;

public class RotatingCard : ComponentBase
{
	[Parameter]
	public string Period { get; set; } = "Today";

	[Parameter]
	public string? WhenLabel { get; set; }

	[Parameter]
	public string StepNoun { get; set; } = "day";

	[Parameter]
	public VTChallenge? Challenge { get; set; }

	[Parameter]
	public bool Done { get; set; }

	[Parameter]
	public bool Replaying { get; set; }

	[Parameter]
	public bool Busy { get; set; }

	[Parameter]
	public bool Copied { get; set; }

	[Parameter]
	public string? Error { get; set; }

	[Parameter]
	public bool CanStep { get; set; }

	[Parameter]
	public bool IsCurrent { get; set; } = true;

	[Parameter]
	public EventCallback<int> OnStep { get; set; }

	[Parameter]
	public bool StartBlocked { get; set; }

	[Parameter]
	public string? StartBlockedReason { get; set; }

	[Parameter]
	public EventCallback OnStart { get; set; }

	[Parameter]
	public EventCallback OnReplay { get; set; }

	[Parameter]
	public EventCallback OnShare { get; set; }

	[Parameter]
	public List<string> DifficultyModules { get; set; } = new List<string> { "Standard" };

	[Parameter]
	public bool Expert { get; set; }

	[Parameter]
	public string? Art { get; set; }

	[Parameter]
	public string? Accent { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "section");
		__builder.AddAttribute(1, "class", "rotate " + (Done ? "is-done" : ""));
		__builder.AddAttribute(2, "style", (Accent == null) ? null : ("--a:" + Accent));
		__builder.OpenElement(3, "div");
		__builder.AddAttribute(4, "class", "rotate__card " + ((Art == null) ? "is-down" : ""));
		if (Art != null)
		{
			__builder.OpenElement(5, "img");
			__builder.AddAttribute(6, "src", Art);
			__builder.AddAttribute(7, "alt");
			__builder.AddAttribute(8, "loading", "lazy");
			__builder.AddAttribute(9, "onerror", "mcUi.artMissing(this)");
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(10, "\n    ");
		__builder.OpenElement(11, "div");
		__builder.AddAttribute(12, "class", "rotate__body");
		__builder.OpenElement(13, "header");
		__builder.AddAttribute(14, "class", "rotate__head");
		__builder.OpenElement(15, "div");
		__builder.OpenElement(16, "div");
		__builder.AddAttribute(17, "class", "page__eyebrow");
		__builder.AddContent(18, Period);
		__builder.CloseElement();
		if (!string.IsNullOrEmpty(WhenLabel))
		{
			__builder.OpenElement(19, "div");
			__builder.AddAttribute(20, "class", "rotate__when t-small t-ink-3");
			__builder.AddContent(21, WhenLabel);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(22, "\n        ");
		__builder.OpenElement(23, "div");
		__builder.AddAttribute(24, "class", "rotate__headacts");
		if (Done)
		{
			__builder.OpenElement(25, "span");
			__builder.AddAttribute(26, "class", "rotate__done t-label");
			__builder.OpenComponent<Glyph>(27);
			__builder.AddComponentParameter(28, "Name", "check");
			__builder.AddComponentParameter(29, "Size", RuntimeHelpers.TypeCheck(14));
			__builder.CloseComponent();
			__builder.AddContent(30, " Beaten");
			__builder.CloseElement();
		}
		if (CanStep)
		{
			__builder.OpenElement(31, "div");
			__builder.AddAttribute(32, "class", "rotate__step");
			__builder.OpenComponent<Button>(33);
			__builder.AddComponentParameter(34, "Size", "sm");
			__builder.AddComponentParameter(35, "Icon", "chevron-right");
			__builder.AddComponentParameter(36, "Class", "rotate__back");
			__builder.AddComponentParameter(37, "Title", RuntimeHelpers.TypeCheck("Previous " + StepNoun));
			__builder.AddComponentParameter(38, "Disabled", RuntimeHelpers.TypeCheck(Busy));
			__builder.AddComponentParameter(39, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => OnStep.InvokeAsync(-1))));
			__builder.CloseComponent();
			if (!IsCurrent)
			{
				__builder.OpenComponent<Button>(40);
				__builder.AddComponentParameter(41, "Size", "sm");
				__builder.AddComponentParameter(42, "Disabled", RuntimeHelpers.TypeCheck(Busy));
				__builder.AddComponentParameter(43, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => OnStep.InvokeAsync(0))));
				__builder.AddAttribute(44, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(45, "Now");
				}));
				__builder.CloseComponent();
			}
			__builder.OpenComponent<Button>(46);
			__builder.AddComponentParameter(47, "Size", "sm");
			__builder.AddComponentParameter(48, "Icon", "chevron-right");
			__builder.AddComponentParameter(49, "Title", RuntimeHelpers.TypeCheck("Next " + StepNoun));
			__builder.AddComponentParameter(50, "Disabled", RuntimeHelpers.TypeCheck(Busy));
			__builder.AddComponentParameter(51, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => OnStep.InvokeAsync(1))));
			__builder.CloseComponent();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		if (Challenge == null)
		{
			__builder.OpenElement(52, "p");
			__builder.AddAttribute(53, "class", "t-prose t-ink-3");
			__builder.AddContent(54, "Nothing scheduled. Check back ");
			__builder.AddContent(55, (StepNoun == "day") ? "tomorrow" : "next week");
			__builder.AddContent(56, ".");
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(57, "h2");
			__builder.AddAttribute(58, "class", "rotate__name");
			__builder.AddContent(59, Challenge.Name);
			__builder.CloseElement();
			__builder.AddMarkupContent(60, "\n        ");
			__builder.OpenElement(61, "p");
			__builder.AddAttribute(62, "class", "rotate__line");
			__builder.OpenElement(63, "span");
			__builder.AddAttribute(64, "class", "rotate__villain");
			__builder.AddContent(65, Challenge.Villain);
			__builder.CloseElement();
			if (Challenge.Modules.Count > 0)
			{
				__builder.OpenElement(66, "span");
				__builder.AddAttribute(67, "class", "t-ink-3");
				__builder.AddContent(68, " with ");
				__builder.AddContent(69, string.Join(", ", Challenge.Modules));
				__builder.CloseElement();
			}
			__builder.CloseElement();
			if (!string.IsNullOrWhiteSpace(Challenge.Notes))
			{
				__builder.OpenElement(70, "p");
				__builder.AddAttribute(71, "class", "t-small t-ink-2 rotate__notes");
				__builder.AddContent(72, Challenge.Notes);
				__builder.CloseElement();
			}
			__builder.OpenElement(73, "div");
			__builder.AddAttribute(74, "class", "rotate__deck");
			__builder.OpenComponent<EncounterDeckPreview>(75);
			__builder.AddComponentParameter(76, "VillainId", RuntimeHelpers.TypeCheck(Challenge.VillainId));
			__builder.AddComponentParameter(77, "Title", RuntimeHelpers.TypeCheck(Challenge.Name));
			__builder.AddComponentParameter(78, "Modules", RuntimeHelpers.TypeCheck(DifficultyModules.Concat(Challenge.ModuleIds).ToList()));
			__builder.AddComponentParameter(79, "Expert", RuntimeHelpers.TypeCheck(Expert));
			__builder.CloseComponent();
			__builder.CloseElement();
			if (Challenge.IsFromVillainTheory)
			{
				__builder.AddMarkupContent(80, "<p class=\"t-small t-ink-3 rotate__credit\">\n                A <a href=\"https://www.youtube.com/@VillainTheory\" target=\"_blank\" rel=\"noopener noreferrer\">VillainTheory</a> combination.\n            </p>");
			}
			if (Done && !Replaying)
			{
				__builder.OpenElement(81, "div");
				__builder.AddAttribute(82, "class", "rotate__acts");
				__builder.OpenComponent<Button>(83);
				__builder.AddComponentParameter(84, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnReplay)));
				__builder.AddAttribute(85, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(86, "Play it again");
				}));
				__builder.CloseComponent();
				__builder.AddMarkupContent(87, "\n                ");
				__builder.OpenComponent<Button>(88);
				__builder.AddComponentParameter(89, "Weight", "quiet");
				__builder.AddComponentParameter(90, "Icon", "external");
				__builder.AddComponentParameter(91, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnShare)));
				__builder.AddAttribute(92, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(93, Copied ? "Copied" : "Share");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(94, "div");
				__builder.AddAttribute(95, "class", "rotate__acts");
				__builder.OpenComponent<Button>(96);
				__builder.AddComponentParameter(97, "Weight", "primary");
				__builder.AddComponentParameter(98, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnStart)));
				__builder.AddComponentParameter(99, "Disabled", RuntimeHelpers.TypeCheck(Busy || StartBlocked));
				__builder.AddComponentParameter(100, "Title", RuntimeHelpers.TypeCheck(StartBlockedReason));
				__builder.AddAttribute(101, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(102, Busy ? "Starting…" : "Play it");
				}));
				__builder.CloseComponent();
				__builder.AddMarkupContent(103, "\n                ");
				__builder.OpenComponent<Button>(104);
				__builder.AddComponentParameter(105, "Weight", "quiet");
				__builder.AddComponentParameter(106, "Icon", "external");
				__builder.AddComponentParameter(107, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnShare)));
				__builder.AddAttribute(108, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(109, Copied ? "Copied" : "Share");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
			}
			if (!string.IsNullOrEmpty(Error))
			{
				__builder.OpenElement(110, "p");
				__builder.AddAttribute(111, "class", "t-small t-danger");
				__builder.AddContent(112, Error);
				__builder.CloseElement();
			}
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}
}
