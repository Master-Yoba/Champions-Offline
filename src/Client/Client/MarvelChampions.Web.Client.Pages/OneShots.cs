using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.Home.V2;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Pages;

[AllowAnonymous]
[Route("/one-shots")]
public class OneShots : ComponentBase
{
	private Dictionary<string, ChallengeProgress> progress = new Dictionary<string, ChallengeProgress>();

	private VTChallengePool? pool;

	[Inject]
	private DailyChallengeService DailyService { get; set; }

	[Inject]
	private ChallengeProgressService ProgressService { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(2, "FFG one-shots - Marvel Champions");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\n\n");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "page");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "page__inner cyc");
		__builder.OpenElement(8, "a");
		__builder.AddAttribute(9, "class", "cyc__back t-label");
		__builder.AddAttribute(10, "href", "/");
		__builder.OpenComponent<Glyph>(11);
		__builder.AddComponentParameter(12, "Name", "chevron-right");
		__builder.AddComponentParameter(13, "Size", RuntimeHelpers.TypeCheck(14));
		__builder.AddComponentParameter(14, "Class", "cyc__backicon");
		__builder.CloseComponent();
		__builder.AddContent(15, " Play");
		__builder.CloseElement();
		__builder.AddMarkupContent(16, "\n\n    ");
		__builder.OpenElement(17, "header");
		__builder.AddAttribute(18, "class", "cyc__head");
		__builder.AddMarkupContent(19, "<div><div class=\"page__eyebrow\">Fantasy Flight Games</div>\n        <h1 class=\"page__title\">Weekly one-shots</h1>\n        <p class=\"t-prose t-ink-2\">FFG's weekly challenges, with their deck rules and extra rules enforced in the game. A new one is added each week FFG posts one.</p></div>\n      ");
		__builder.OpenElement(20, "div");
		__builder.AddAttribute(21, "class", "cyc__score");
		__builder.OpenElement(22, "span");
		__builder.AddAttribute(23, "class", "t-num t-num--xl");
		__builder.AddContent(24, OneShotCatalog.All.Count((OneShot o) => Beaten(o)));
		__builder.CloseElement();
		__builder.AddMarkupContent(25, "\n        ");
		__builder.OpenElement(26, "span");
		__builder.AddAttribute(27, "class", "t-label");
		__builder.AddContent(28, "of ");
		__builder.AddContent(29, OneShotCatalog.All.Count);
		__builder.AddMarkupContent(30, "<br>beaten");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(31, "\n\n    ");
		__builder.OpenElement(32, "div");
		__builder.AddAttribute(33, "class", "oneshots");
		foreach (OneShot item in OneShotCatalog.All)
		{
			__builder.OpenElement(34, "section");
			__builder.AddAttribute(35, "class", "oneshots__item " + (Beaten(item) ? "is-done" : ""));
			__builder.OpenElement(36, "header");
			__builder.AddAttribute(37, "class", "oneshots__head");
			__builder.OpenElement(38, "div");
			__builder.OpenElement(39, "h2");
			__builder.AddAttribute(40, "class", "oneshots__name");
			__builder.AddContent(41, item.Name);
			__builder.CloseElement();
			__builder.AddMarkupContent(42, "\n              ");
			__builder.OpenElement(43, "div");
			__builder.AddAttribute(44, "class", "t-small t-ink-3");
			__builder.AddContent(45, "Posted ");
			__builder.AddContent(46, item.PostedOn.ToString("MMM d, yyyy"));
			__builder.AddContent(47, (item.Expansions == "") ? "" : (" · Needs " + item.Expansions));
			__builder.CloseElement();
			__builder.CloseElement();
			if (Beaten(item))
			{
				__builder.OpenElement(48, "span");
				__builder.AddAttribute(49, "class", "rotate__done t-label");
				__builder.OpenComponent<Glyph>(50);
				__builder.AddComponentParameter(51, "Name", "check");
				__builder.AddComponentParameter(52, "Size", RuntimeHelpers.TypeCheck(14));
				__builder.CloseComponent();
				__builder.AddContent(53, " Beaten");
				__builder.CloseElement();
			}
			__builder.CloseElement();
			foreach (string item2 in item.Text)
			{
				__builder.OpenElement(54, "p");
				__builder.AddAttribute(55, "class", "t-prose t-ink-2");
				__builder.AddContent(56, item2);
				__builder.CloseElement();
			}
			List<string> list = ScenarioNames(item);
			if (list != null && list.Count > 0)
			{
				__builder.OpenElement(57, "p");
				__builder.AddAttribute(58, "class", "t-small t-ink-3");
				__builder.AddContent(59, "Scenarios: ");
				__builder.AddContent(60, string.Join(", ", list));
				__builder.CloseElement();
			}
			__builder.OpenElement(61, "div");
			__builder.OpenComponent<Button>(62);
			__builder.AddComponentParameter(63, "Weight", "primary");
			__builder.AddComponentParameter(64, "Href", RuntimeHelpers.TypeCheck("/?oneshot=" + item.Id));
			__builder.AddAttribute(65, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(66, "Play it");
			}));
			__builder.CloseComponent();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(67, "\n\n");
		__builder.AddMarkupContent(68, "<style>\n  .oneshots { display: grid; gap: var(--s-4); }\n  .oneshots__item { display: grid; gap: var(--s-2); padding: var(--s-4); border-radius: var(--r-2, 10px); box-shadow: inset 0 0 0 1px var(--line-1); }\n  .oneshots__item.is-done { box-shadow: inset 0 0 0 1px var(--line-1), inset 3px 0 0 var(--ok); }\n  .oneshots__head { display: flex; justify-content: space-between; align-items: baseline; gap: var(--s-3); }\n  .oneshots__name { margin: 0; }\n  .oneshots__item p { margin: 0; }\n</style>");
	}

	protected override async Task OnInitializedAsync()
	{
		try
		{
			progress = await ProgressService.GetAllProgressAsync();
		}
		catch
		{
		}
		try
		{
			pool = await DailyService.GetPoolAsync();
		}
		catch
		{
		}
	}

	private bool Beaten(OneShot o)
	{
		if (progress.TryGetValue(o.Id, out ChallengeProgress value))
		{
			return value.WonStandard;
		}
		return false;
	}

	private List<string> ScenarioNames(OneShot o)
	{
		if (pool != null && !o.AnyScenario)
		{
			return (from c in o.ScenarioIds.Select((string id) => pool.Challenges.FirstOrDefault((VTChallenge c) => c.Id == id)).OfType<VTChallenge>()
				select c.Villain + " in " + OneShotCard.SchemeLabel(c)).ToList();
		}
		return new List<string>();
	}
}
