using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Pages;

[AllowAnonymous]
[Route("/cycles")]
public class Cycles : ComponentBase
{
	private sealed record Row(int N, string Name, int Won, int Total);

	private static readonly (int N, string Name)[] CycleNames = new (int, string)[12]
	{
		(1, "Core Set"),
		(2, "The Rise of Red Skull"),
		(3, "The Galaxy's Most Wanted"),
		(4, "The Mad Titan's Shadow"),
		(5, "Sinister Motives"),
		(6, "Mutant Genesis"),
		(7, "NeXt Evolution"),
		(8, "The Age of Apocalypse"),
		(9, "Agents of S.H.I.E.L.D."),
		(10, "Civil War"),
		(11, "Fear No Evil"),
		(12, "Custom Content")
	};

	private List<Row> rows = new List<Row>();

	private bool loading = true;

	private int TotalWon => rows.Sum((Row r) => r.Won);

	private int TotalChallenges => rows.Sum((Row r) => r.Total);

	[Inject]
	private CustomContentFilter Custom { get; set; }

	[Inject]
	private DailyChallengeService DailyService { get; set; }

	[Inject]
	private ChallengeProgressService ProgressService { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(2, "Challenge ladder · Marvel Champions");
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
		__builder.AddMarkupContent(19, "<div><div class=\"page__eyebrow\">Challenge ladder</div>\n        <h1 class=\"page__title\">All cycles</h1>\n        <p class=\"t-small t-ink-3\">\n          Each cycle's villains with their best modular sets. Bring any hero, any aspect.\n        </p></div>");
		if (!loading && TotalChallenges > 0)
		{
			__builder.OpenElement(20, "div");
			__builder.AddAttribute(21, "class", "cyc__score");
			__builder.OpenElement(22, "span");
			__builder.AddAttribute(23, "class", "t-num t-num--xl");
			__builder.AddContent(24, TotalWon);
			__builder.CloseElement();
			__builder.AddMarkupContent(25, "\n          ");
			__builder.OpenElement(26, "span");
			__builder.AddAttribute(27, "class", "t-small t-ink-3");
			__builder.AddContent(28, "of ");
			__builder.AddContent(29, TotalChallenges);
			__builder.AddContent(30, " beaten");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		if (loading)
		{
			__builder.AddMarkupContent(31, "<p class=\"t-small t-ink-3\">Loading…</p>");
		}
		else
		{
			__builder.OpenElement(32, "ol");
			__builder.AddAttribute(33, "class", "cycs");
			foreach (Row row in rows)
			{
				int value = ((row.Total > 0) ? (row.Won * 100 / row.Total) : 0);
				__builder.OpenElement(34, "li");
				__builder.SetKey(row.N);
				__builder.OpenElement(35, "a");
				__builder.AddAttribute(36, "class", "cycs__row " + ((row.Total > 0 && row.Won >= row.Total) ? "is-done" : ""));
				__builder.AddAttribute(37, "href", $"/cycle/{row.N}");
				__builder.OpenElement(38, "span");
				__builder.AddAttribute(39, "class", "t-label cycs__n");
				__builder.AddContent(40, (row.N >= 12) ? "Custom" : $"Cycle {row.N}");
				__builder.CloseElement();
				__builder.AddMarkupContent(41, "\n              ");
				__builder.OpenElement(42, "span");
				__builder.AddAttribute(43, "class", "cycs__name");
				__builder.AddContent(44, row.Name);
				__builder.CloseElement();
				__builder.AddMarkupContent(45, "\n              ");
				__builder.OpenElement(46, "span");
				__builder.AddAttribute(47, "class", "cycs__count t-small t-ink-3");
				__builder.AddContent(48, (row.Total == 0) ? "No challenges yet" : $"{row.Won} of {row.Total} beaten");
				__builder.CloseElement();
				__builder.AddMarkupContent(49, "\n              ");
				__builder.OpenElement(50, "span");
				__builder.AddAttribute(51, "class", "cycs__bar");
				__builder.AddAttribute(52, "aria-hidden", "true");
				__builder.OpenElement(53, "span");
				__builder.AddAttribute(54, "style", $"width:{value}%");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	protected override async Task OnInitializedAsync()
	{
		Dictionary<int, (int Won, int Total)> counts = new Dictionary<int, (int, int)>();
		try
		{
			Dictionary<string, ChallengeProgress> progress = await ProgressService.GetAllProgressAsync();
			VTChallengePool pool = await DailyService.GetPoolAsync();
			HashSet<string> beaten = await DailyService.GetBeatenVtChallengesAsync(progress);
			counts = (from c in pool.Challenges
				group c by c.Cycle).ToDictionary((IGrouping<int, VTChallenge> g) => g.Key, (IGrouping<int, VTChallenge> g) => (g.Count((VTChallenge c) => beaten.Contains(c.Id)), g.Count()));
		}
		catch
		{
		}
		await Custom.LoadAsync();
		rows = (from c in CycleNames
			where Custom.ShowCustom || c.N < 12
			select (!counts.TryGetValue(c.N, out (int, int) value)) ? new Row(c.N, c.Name, 0, 0) : new Row(c.N, c.Name, value.Item1, value.Item2)).ToList();
		loading = false;
	}
}
