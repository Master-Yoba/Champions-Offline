using System.Collections.Generic;
using System.Linq;
using MarvelChampions.Web.Client.Components.Game;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.Home.V2;

public class OneShotCard : ComponentBase
{
	[Parameter]
	[EditorRequired]
	public OneShot OneShot { get; set; }

	[Parameter]
	public List<VTChallenge> Scenarios { get; set; } = new List<VTChallenge>();

	[Parameter]
	public string ScenarioId { get; set; } = "";

	[Parameter]
	public EventCallback<string> ScenarioIdChanged { get; set; }

	[Parameter]
	public List<string> ModuleIds { get; set; } = new List<string>();

	[Parameter]
	public List<string> ModuleNames { get; set; } = new List<string>();

	[Parameter]
	public bool ModulesCustom { get; set; }

	[Parameter]
	public EventCallback OnEditModules { get; set; }

	[Parameter]
	public EventCallback OnResetModules { get; set; }

	[Parameter]
	public bool Done { get; set; }

	[Parameter]
	public bool Busy { get; set; }

	[Parameter]
	public string? Error { get; set; }

	[Parameter]
	public bool StartBlocked { get; set; }

	[Parameter]
	public string? StartBlockedReason { get; set; }

	[Parameter]
	public EventCallback OnStart { get; set; }

	[Parameter]
	public bool NeedsDeck { get; set; }

	[Parameter]
	public bool IsNew { get; set; }

	[Parameter]
	public EventCallback OnShare { get; set; }

	[Parameter]
	public bool Copied { get; set; }

	[Parameter]
	public EventCallback OnChooseDeck { get; set; }

	[Parameter]
	public List<string> DifficultyModules { get; set; } = new List<string> { "Standard" };

	[Parameter]
	public bool Expert { get; set; }

	[Parameter]
	public string? Art { get; set; }

	private VTChallenge? Picked
	{
		get
		{
			VTChallenge vTChallenge = Scenarios.FirstOrDefault((VTChallenge s) => s.Id == ScenarioId);
			if (vTChallenge == null)
			{
				if (Scenarios.Count != 1)
				{
					return null;
				}
				vTChallenge = Scenarios[0];
			}
			return vTChallenge;
		}
	}

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "section");
		__builder.AddAttribute(1, "class", "rotate " + (Done ? "is-done" : ""));
		__builder.AddAttribute(2, "style", "--a:#C8553D");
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
		__builder.AddMarkupContent(16, "<div class=\"page__eyebrow\">FFG one-shot</div>\n            ");
		__builder.OpenElement(17, "div");
		__builder.AddAttribute(18, "class", "rotate__when t-small t-ink-3");
		__builder.AddContent(19, "Posted ");
		__builder.AddContent(20, OneShot.PostedOn.ToString("MMM d"));
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(21, "\n        ");
		__builder.OpenElement(22, "div");
		__builder.AddAttribute(23, "class", "rotate__headacts");
		if (Done)
		{
			__builder.OpenElement(24, "span");
			__builder.AddAttribute(25, "class", "rotate__done t-label");
			__builder.OpenComponent<Glyph>(26);
			__builder.AddComponentParameter(27, "Name", "check");
			__builder.AddComponentParameter(28, "Size", RuntimeHelpers.TypeCheck(14));
			__builder.CloseComponent();
			__builder.AddContent(29, " Beaten");
			__builder.CloseElement();
		}
		else if (IsNew)
		{
			__builder.AddMarkupContent(30, "<span class=\"rotate__new t-label\">New this week</span>");
		}
		__builder.AddMarkupContent(31, "<a class=\"t-small\" href=\"/one-shots\">All one-shots</a>");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(32, "\n\n    ");
		__builder.OpenElement(33, "h2");
		__builder.AddAttribute(34, "class", "rotate__name");
		__builder.AddContent(35, OneShot.Name);
		__builder.CloseElement();
		foreach (string item in OneShot.Text)
		{
			__builder.OpenElement(36, "p");
			__builder.AddAttribute(37, "class", "t-small t-ink-2 rotate__notes");
			__builder.AddContent(38, item);
			__builder.CloseElement();
		}
		if (OneShot.AnyScenario)
		{
			__builder.OpenElement(39, "label");
			__builder.AddAttribute(40, "class", "field");
			__builder.AddMarkupContent(41, "<span class=\"t-label\">Scenario</span>\n            ");
			__builder.OpenElement(42, "select");
			__builder.AddAttribute(43, "class", "field__input");
			__builder.AddAttribute(44, "value", Picked?.VillainId ?? "");
			__builder.AddAttribute(45, "disabled", Busy);
			__builder.AddAttribute(46, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) => ScenarioIdChanged.InvokeAsync(FirstFor(e.Value?.ToString()))));
			__builder.OpenElement(47, "option");
			__builder.AddAttribute(48, "value");
			__builder.AddContent(49, "Random");
			__builder.CloseElement();
			foreach (IGrouping<string, VTChallenge> item2 in from s in Scenarios
				group s by s.VillainId)
			{
				__builder.OpenElement(50, "option");
				__builder.AddAttribute(51, "value", item2.Key);
				__builder.AddContent(52, item2.First().Villain);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			VTChallenge current3 = Picked;
			if (current3 != null && current3.MainSchemeStage1 != null)
			{
				__builder.OpenElement(53, "label");
				__builder.AddAttribute(54, "class", "field");
				__builder.AddMarkupContent(55, "<span class=\"t-label\">Main scheme</span>\n                ");
				__builder.OpenElement(56, "select");
				__builder.AddAttribute(57, "class", "field__input");
				__builder.AddAttribute(58, "value", current3.Id);
				__builder.AddAttribute(59, "disabled", Busy);
				__builder.AddAttribute(60, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) => ScenarioIdChanged.InvokeAsync(e.Value?.ToString() ?? string.Empty)));
				foreach (VTChallenge item3 in Scenarios.Where((VTChallenge s) => s.VillainId == current3.VillainId))
				{
					__builder.OpenElement(61, "option");
					__builder.AddAttribute(62, "value", item3.Id);
					__builder.AddContent(63, SchemeLabel(item3));
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
		}
		else if (Scenarios.Count > 1)
		{
			__builder.OpenElement(64, "label");
			__builder.AddAttribute(65, "class", "field");
			__builder.AddMarkupContent(66, "<span class=\"t-label\">Main scheme</span>\n            ");
			__builder.OpenElement(67, "select");
			__builder.AddAttribute(68, "class", "field__input");
			__builder.AddAttribute(69, "value", ScenarioId);
			__builder.AddAttribute(70, "disabled", Busy);
			__builder.AddAttribute(71, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) => ScenarioIdChanged.InvokeAsync(e.Value?.ToString() ?? string.Empty)));
			__builder.OpenElement(72, "option");
			__builder.AddAttribute(73, "value");
			__builder.AddContent(74, "Random");
			__builder.CloseElement();
			if (Scenarios.Select((VTChallenge s) => s.VillainId).Distinct().Count() > 1)
			{
				foreach (IGrouping<string, VTChallenge> item4 in from s in Scenarios
					group s by s.Villain)
				{
					__builder.OpenElement(75, "optgroup");
					__builder.AddAttribute(76, "label", item4.Key);
					foreach (VTChallenge item5 in item4)
					{
						__builder.OpenElement(77, "option");
						__builder.AddAttribute(78, "value", item5.Id);
						__builder.AddContent(79, SchemeLabel(item5));
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
			}
			else
			{
				foreach (VTChallenge scenario in Scenarios)
				{
					__builder.OpenElement(80, "option");
					__builder.AddAttribute(81, "value", scenario.Id);
					__builder.AddContent(82, SchemeLabel(scenario));
					__builder.CloseElement();
				}
			}
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.OpenElement(83, "p");
		__builder.AddAttribute(84, "class", "rotate__line");
		__builder.AddMarkupContent(85, "<span class=\"t-ink-3\">Modular sets: </span>");
		if (ModuleNames.Count > 0)
		{
			__builder.OpenElement(86, "span");
			__builder.AddContent(87, string.Join(", ", ModuleNames));
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(88, "span");
			__builder.AddAttribute(89, "class", "t-ink-3");
			__builder.AddContent(90, "the ");
			__builder.AddContent(91, OneShot.AnyScenario ? "scenario" : "main scheme");
			__builder.AddContent(92, "'s recommended sets");
			__builder.CloseElement();
		}
		__builder.OpenComponent<Button>(93);
		__builder.AddComponentParameter(94, "Size", "sm");
		__builder.AddComponentParameter(95, "Weight", "quiet");
		__builder.AddComponentParameter(96, "Disabled", RuntimeHelpers.TypeCheck(Busy));
		__builder.AddComponentParameter(97, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnEditModules)));
		__builder.AddAttribute(98, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(99, "Change");
		}));
		__builder.CloseComponent();
		if (ModulesCustom)
		{
			__builder.OpenComponent<Button>(100);
			__builder.AddComponentParameter(101, "Size", "sm");
			__builder.AddComponentParameter(102, "Weight", "quiet");
			__builder.AddComponentParameter(103, "Disabled", RuntimeHelpers.TypeCheck(Busy));
			__builder.AddComponentParameter(104, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnResetModules)));
			__builder.AddAttribute(105, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(106, "Use recommended");
			}));
			__builder.CloseComponent();
		}
		__builder.CloseElement();
		VTChallenge picked = Picked;
		if (picked != null)
		{
			__builder.OpenElement(107, "div");
			__builder.AddAttribute(108, "class", "rotate__deck");
			__builder.OpenComponent<EncounterDeckPreview>(109);
			__builder.AddComponentParameter(110, "VillainId", RuntimeHelpers.TypeCheck(picked.VillainId));
			__builder.AddComponentParameter(111, "Title", RuntimeHelpers.TypeCheck(picked.Name));
			__builder.AddComponentParameter(112, "Modules", RuntimeHelpers.TypeCheck(DifficultyModules.Concat(ModuleIds).ToList()));
			__builder.AddComponentParameter(113, "Expert", RuntimeHelpers.TypeCheck(Expert));
			__builder.CloseComponent();
			__builder.CloseElement();
		}
		__builder.OpenElement(114, "div");
		__builder.AddAttribute(115, "class", "rotate__acts");
		if (NeedsDeck)
		{
			__builder.OpenComponent<Button>(116);
			__builder.AddComponentParameter(117, "Weight", "primary");
			__builder.AddComponentParameter(118, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnChooseDeck)));
			__builder.AddAttribute(119, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(120, "Choose a deck");
			}));
			__builder.CloseComponent();
		}
		else
		{
			__builder.OpenComponent<Button>(121);
			__builder.AddComponentParameter(122, "Weight", "primary");
			__builder.AddComponentParameter(123, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnStart)));
			__builder.AddComponentParameter(124, "Disabled", RuntimeHelpers.TypeCheck(Busy || StartBlocked || Scenarios.Count == 0));
			__builder.AddComponentParameter(125, "Title", RuntimeHelpers.TypeCheck(StartBlockedReason));
			__builder.AddAttribute(126, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
			{
				RenderTreeBuilder renderTreeBuilder = renderTreeBuilder2;
				string textContent = (Busy ? "Starting…" : (Done ? "Play it again" : "Play it"));
				renderTreeBuilder.AddContent(127, textContent);
			}));
			__builder.CloseComponent();
		}
		__builder.OpenComponent<Button>(128);
		__builder.AddComponentParameter(129, "Weight", "quiet");
		__builder.AddComponentParameter(130, "Icon", "external");
		__builder.AddComponentParameter(131, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnShare)));
		__builder.AddAttribute(132, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(133, Copied ? "Copied" : "Share");
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
		if (NeedsDeck)
		{
			__builder.AddMarkupContent(134, "<p class=\"t-small t-ink-3\">Your deck, difficulty and friends are set in the deck box at the top of the page.</p>");
		}
		else if (StartBlocked && !Busy && !string.IsNullOrEmpty(StartBlockedReason))
		{
			__builder.OpenElement(135, "p");
			__builder.AddAttribute(136, "class", "t-small t-ink-3");
			__builder.AddContent(137, StartBlockedReason);
			__builder.CloseElement();
		}
		if (!string.IsNullOrEmpty(Error))
		{
			__builder.OpenElement(138, "p");
			__builder.AddAttribute(139, "class", "t-small t-danger");
			__builder.AddContent(140, Error);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	public static string SchemeLabel(VTChallenge s)
	{
		if (s.MainSchemeStage2 != null)
		{
			return s.MainSchemeStage1 + " / " + s.MainSchemeStage2;
		}
		return s.MainSchemeStage1 ?? s.Name;
	}

	private string FirstFor(string? villainId)
	{
		return Scenarios.FirstOrDefault((VTChallenge s) => s.VillainId == villainId)?.Id ?? "";
	}
}
