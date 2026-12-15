using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Pages;

[Authorize(Roles = "Admin")]
[Route("/admin/stats")]
public class AdminGameStats : ComponentBase
{
	private static readonly string[] AllDimensions = new string[8] { "Hero", "Aspect", "Scenario", "Difficulty", "Modular set", "Players", "Mode", "Month" };

	private static readonly (string Key, string Label)[] Metrics = new (string, string)[6]
	{
		("games", "Games"),
		("wins", "Wins"),
		("rate", "Win %"),
		("low", "Low"),
		("turns", "Avg turns"),
		("players", "Players")
	};

	private static readonly (string Label, int Value)[] Windows = new (string, int)[4]
	{
		("All time", 0),
		("Last 365 days", 365),
		("Last 90 days", 90),
		("Last 30 days", 30)
	};

	private const int PageSize = 200;

	private const string LowTooltip = "Lower bound of the 95% Wilson interval: the 2.5th percentile, so the true win rate is at least this with 97.5% confidence.5-0 = 57%, 10-0 = 72%, 60 of 100 = 50%, 600 of 1,000 = 57%.";

	private GameStatsTableDto? table;

	private bool loading = true;

	private string? error;

	private int days;

	private List<string> groupBy = new List<string> { "Hero" };

	private Dictionary<string, string> filters = new Dictionary<string, string>();

	private string search = "";

	private int minGames = 10;

	private string sortKey = "games";

	private bool sortDesc = true;

	private bool showAll;

	[Inject]
	private HttpClient Http { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(2, "Admin · Game stats");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\n\n");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "page");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "page__inner cyc");
		__builder.OpenElement(8, "a");
		__builder.AddAttribute(9, "class", "cyc__back t-label");
		__builder.AddAttribute(10, "href", "/test");
		__builder.OpenComponent<Glyph>(11);
		__builder.AddComponentParameter(12, "Name", "chevron-right");
		__builder.AddComponentParameter(13, "Size", RuntimeHelpers.TypeCheck(14));
		__builder.AddComponentParameter(14, "Class", "cyc__backicon");
		__builder.CloseComponent();
		__builder.AddContent(15, " Play");
		__builder.CloseElement();
		__builder.AddMarkupContent(16, "\n\n    ");
		__builder.AddMarkupContent(17, "<header class=\"cyc__head\"><div><div class=\"page__eyebrow\">Admin</div>\n        <h1 class=\"page__title\">Game stats</h1>\n        <p class=\"page__sub\">\n          Completed player games, grouped however you like. Each hero at a table counts, but\n          games and wins are counted once per game. Games using unreleased or private content\n          are left out.\n        </p>\n        <p class=\"page__sub\"><strong>Low</strong> is the worst win rate the games still plausibly allow: the bottom\n          of the 95% interval, so we can be 97.5% sure the true rate is at least this. Few games means a wide margin and a low\n          Low; many games pull it close to Win %. A 5–0 record shows 100% but has a Low of\n          57%, the same as 600 wins from 1,000: five games cannot prove more than 600 do.\n          Sort by Low to rank by what the evidence supports, not by who got lucky.\n        </p></div></header>\n\n    ");
		__builder.OpenElement(18, "div");
		__builder.AddAttribute(19, "class", "admb-controls");
		(string, int)[] windows = Windows;
		for (int num = 0; num < windows.Length; num++)
		{
			var (textContent, value) = windows[num];
			__builder.OpenElement(20, "button");
			__builder.AddAttribute(21, "type", "button");
			__builder.AddAttribute(22, "class", "cyc__filter " + ((days == value) ? "is-on" : ""));
			__builder.AddAttribute(23, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SetWindow(value)));
			__builder.SetKey(value);
			__builder.AddContent(24, textContent);
			__builder.CloseElement();
		}
		__builder.OpenElement(25, "button");
		__builder.AddAttribute(26, "type", "button");
		__builder.AddAttribute(27, "class", "cyc__filter");
		__builder.AddAttribute(28, "disabled", loading);
		__builder.AddAttribute(29, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Load(refresh: true)));
		__builder.AddContent(30, "Refresh data");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(31, "\n\n    ");
		__builder.OpenElement(32, "div");
		__builder.AddAttribute(33, "class", "admb-controls");
		__builder.AddMarkupContent(34, "<span class=\"t-label\">Group by</span>");
		string[] allDimensions = AllDimensions;
		foreach (string d in allDimensions)
		{
			bool flag = groupBy.Contains(d);
			__builder.OpenElement(35, "button");
			__builder.AddAttribute(36, "type", "button");
			__builder.AddAttribute(37, "class", "cyc__filter " + (flag ? "is-on" : ""));
			__builder.AddAttribute(38, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ToggleGroup(d)));
			__builder.SetKey(d);
			__builder.AddContent(39, d);
			__builder.AddContent(40, (flag && groupBy.Count > 1) ? $" {groupBy.IndexOf(d) + 1}" : "");
			__builder.CloseElement();
		}
		__builder.CloseElement();
		if (table != null)
		{
			__builder.OpenElement(41, "div");
			__builder.AddAttribute(42, "class", "admb-controls");
			__builder.AddMarkupContent(43, "<span class=\"t-label\">Filter</span>");
			allDimensions = AllDimensions;
			foreach (string d2 in allDimensions)
			{
				string text = (filters.TryGetValue(d2, out string value2) ? value2 : "");
				__builder.OpenElement(44, "select");
				__builder.AddAttribute(45, "class", "field__input admb-select " + ((text != "") ? "is-on" : ""));
				__builder.AddAttribute(46, "value", text);
				__builder.AddAttribute(47, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) => SetFilter(d2, e.Value?.ToString())));
				__builder.SetKey(d2);
				__builder.OpenElement(48, "option");
				__builder.AddAttribute(49, "value");
				__builder.AddContent(50, d2);
				__builder.AddContent(51, ": any");
				__builder.CloseElement();
				foreach (string item in table.Options.GetValueOrDefault(d2) ?? new List<string>())
				{
					__builder.OpenElement(52, "option");
					__builder.AddAttribute(53, "value", item);
					__builder.AddContent(54, item);
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			if (filters.Count > 0)
			{
				__builder.OpenElement(55, "button");
				__builder.AddAttribute(56, "type", "button");
				__builder.AddAttribute(57, "class", "cyc__filter");
				__builder.AddAttribute(58, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ClearFilters));
				__builder.AddContent(59, "Clear");
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.OpenElement(60, "div");
			__builder.AddAttribute(61, "class", "admb-controls");
			__builder.OpenElement(62, "input");
			__builder.AddAttribute(63, "class", "field__input admb-search");
			__builder.AddAttribute(64, "type", "search");
			__builder.AddAttribute(65, "placeholder", "Search rows…");
			__builder.AddAttribute(66, "aria-label", "Search rows");
			__builder.AddAttribute(67, "value", BindConverter.FormatValue(search));
			__builder.AddAttribute(68, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				search = __value;
			}, search));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.AddMarkupContent(69, "\n        ");
			__builder.OpenElement(70, "label");
			__builder.AddAttribute(71, "class", "admb-inline t-label");
			__builder.AddMarkupContent(72, "\n          Min games\n          ");
			__builder.OpenElement(73, "input");
			__builder.AddAttribute(74, "class", "field__input admb-num");
			__builder.AddAttribute(75, "type", "number");
			__builder.AddAttribute(76, "min", "1");
			__builder.AddAttribute(77, "value", BindConverter.FormatValue(minGames, CultureInfo.InvariantCulture));
			__builder.AddAttribute(78, "oninput", EventCallback.Factory.CreateBinder(this, (int __value) =>
			{
				minGames = __value;
			}, minGames, CultureInfo.InvariantCulture));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		if (loading)
		{
			__builder.AddMarkupContent(79, "<p class=\"t-prose t-ink-3\">Loading…</p>");
		}
		else if (error != null)
		{
			__builder.OpenElement(80, "p");
			__builder.AddAttribute(81, "class", "t-small t-danger");
			__builder.AddContent(82, error);
			__builder.CloseElement();
		}
		else if (table != null)
		{
			List<GameStatsRowDto> list = Visible();
			__builder.OpenElement(83, "p");
			__builder.AddAttribute(84, "class", "t-small t-ink-3");
			__builder.AddContent(85, table.GamesConsidered.ToString("N0"));
			__builder.AddMarkupContent(86, " games · ");
			__builder.AddContent(87, list.Count.ToString("N0"));
			__builder.AddMarkupContent(88, " rows\n        ");
			__builder.AddContent(89, (table.GatedExcluded > 0) ? $"· {table.GatedExcluded:N0} games with unreleased content left out" : "");
			__builder.CloseElement();
			__builder.OpenElement(90, "div");
			__builder.AddAttribute(91, "class", "tbl-wrap");
			__builder.OpenElement(92, "table");
			__builder.AddAttribute(93, "class", "tbl admb-sort");
			__builder.OpenElement(94, "thead");
			__builder.OpenElement(95, "tr");
			for (int num2 = 0; num2 < table.GroupBy.Count; num2++)
			{
				int col = num2;
				__builder.OpenElement(96, "th");
				__builder.AddAttribute(97, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					SortBy(col.ToString());
				}));
				__builder.AddContent(98, table.GroupBy[col]);
				__builder.AddContent(99, Arrow(col.ToString()));
				__builder.CloseElement();
			}
			(string, string)[] metrics = Metrics;
			for (int num = 0; num < metrics.Length; num++)
			{
				var (key, textContent2) = metrics[num];
				__builder.OpenElement(100, "th");
				__builder.AddAttribute(101, "class", "num");
				__builder.AddAttribute(102, "title", (key == "low") ? "Lower bound of the 95% Wilson interval: the 2.5th percentile, so the true win rate is at least this with 97.5% confidence.5-0 = 57%, 10-0 = 72%, 60 of 100 = 50%, 600 of 1,000 = 57%." : null);
				__builder.AddAttribute(103, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					SortBy(key);
				}));
				__builder.AddContent(104, textContent2);
				__builder.AddContent(105, Arrow(key));
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(106, "\n          ");
			__builder.OpenElement(107, "tbody");
			foreach (GameStatsRowDto item2 in list.Take(showAll ? int.MaxValue : 200))
			{
				__builder.OpenElement(108, "tr");
				foreach (string key2 in item2.Keys)
				{
					__builder.OpenElement(109, "td");
					__builder.AddContent(110, key2);
					__builder.CloseElement();
				}
				__builder.OpenElement(111, "td");
				__builder.AddAttribute(112, "class", "num");
				__builder.AddContent(113, item2.Games.ToString("N0"));
				__builder.CloseElement();
				__builder.AddMarkupContent(114, "\n                ");
				__builder.OpenElement(115, "td");
				__builder.AddAttribute(116, "class", "num");
				__builder.AddContent(117, item2.Wins.ToString("N0"));
				__builder.CloseElement();
				__builder.AddMarkupContent(118, "\n                ");
				__builder.OpenElement(119, "td");
				__builder.AddAttribute(120, "class", "num");
				__builder.AddContent(121, item2.WinRate.ToString("0.0"));
				__builder.AddContent(122, "%");
				__builder.CloseElement();
				__builder.AddMarkupContent(123, "\n                ");
				__builder.OpenElement(124, "td");
				__builder.AddAttribute(125, "class", "num");
				__builder.AddContent(126, item2.WinRateLow.ToString("0.0"));
				__builder.AddContent(127, "%");
				__builder.CloseElement();
				__builder.AddMarkupContent(128, "\n                ");
				__builder.OpenElement(129, "td");
				__builder.AddAttribute(130, "class", "num");
				__builder.AddContent(131, item2.AverageTurns.ToString("0.0"));
				__builder.CloseElement();
				__builder.AddMarkupContent(132, "\n                ");
				__builder.OpenElement(133, "td");
				__builder.AddAttribute(134, "class", "num");
				__builder.AddContent(135, item2.Players.ToString("N0"));
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			if (!showAll && list.Count > 200)
			{
				__builder.OpenElement(136, "div");
				__builder.AddAttribute(137, "class", "admb-controls");
				__builder.OpenElement(138, "button");
				__builder.AddAttribute(139, "type", "button");
				__builder.AddAttribute(140, "class", "cyc__filter");
				__builder.AddAttribute(141, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					showAll = true;
				}));
				__builder.AddContent(142, "Show all ");
				__builder.AddContent(143, list.Count.ToString("N0"));
				__builder.AddContent(144, " rows");
				__builder.CloseElement();
				__builder.CloseElement();
			}
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	protected override Task OnInitializedAsync()
	{
		return Load();
	}

	private async Task SetWindow(int value)
	{
		if (days != value)
		{
			days = value;
			await Load();
		}
	}

	private async Task ToggleGroup(string dim)
	{
		if (groupBy.Contains(dim))
		{
			if (groupBy.Count == 1)
			{
				return;
			}
			groupBy.Remove(dim);
		}
		else
		{
			groupBy.Add(dim);
		}
		if (int.TryParse(sortKey, out var _))
		{
			sortKey = "games";
			sortDesc = true;
		}
		await Load();
	}

	private async Task SetFilter(string dim, string? value)
	{
		if (string.IsNullOrEmpty(value))
		{
			filters.Remove(dim);
		}
		else
		{
			filters[dim] = value;
		}
		await Load();
	}

	private async Task ClearFilters()
	{
		filters.Clear();
		await Load();
	}

	private async Task Load(bool refresh = false)
	{
		loading = true;
		error = null;
		showAll = false;
		try
		{
			string requestUri = string.Concat($"api/admin/stats?days={days}&groupBy={Uri.EscapeDataString(string.Join(",", groupBy))}", refresh ? "&refresh=true" : "", string.Concat(filters.Select((KeyValuePair<string, string> f) => "&f." + Uri.EscapeDataString(f.Key) + "=" + Uri.EscapeDataString(f.Value))));
			table = await Http.GetFromJsonAsync<GameStatsTableDto>(requestUri);
		}
		catch (Exception ex)
		{
			error = "Could not load the stats: " + ex.Message;
			table = null;
		}
		loading = false;
	}

	private void SortBy(string key)
	{
		if (sortKey == key)
		{
			sortDesc = !sortDesc;
			return;
		}
		sortKey = key;
		sortDesc = !int.TryParse(key, out var _);
	}

	private string Arrow(string key)
	{
		if (!(sortKey == key))
		{
			return "";
		}
		if (!sortDesc)
		{
			return " ▲";
		}
		return " ▼";
	}

	private List<GameStatsRowDto> Visible()
	{
		if (table == null)
		{
			return new List<GameStatsRowDto>();
		}
		IEnumerable<GameStatsRowDto> source = table.Rows.Where((GameStatsRowDto r) => r.Games >= Math.Max(1, minGames));
		if (!string.IsNullOrWhiteSpace(search))
		{
			string[] terms = search.Split(' ', StringSplitOptions.RemoveEmptyEntries);
			source = source.Where((GameStatsRowDto r) => terms.All((string t) => r.Keys.Any((string k) => k.Contains(t, StringComparison.OrdinalIgnoreCase))));
		}
		if (int.TryParse(sortKey, out var col))
		{
			Func<GameStatsRowDto, string> keySelector = (GameStatsRowDto r) => (col >= r.Keys.Count) ? "" : r.Keys[col];
			source = (sortDesc ? source.OrderByDescending(keySelector, StringComparer.OrdinalIgnoreCase) : source.OrderBy(keySelector, StringComparer.OrdinalIgnoreCase));
		}
		else
		{
			Func<GameStatsRowDto, double> keySelector2 = sortKey switch
			{
				"wins" => (Func<GameStatsRowDto, double>)((GameStatsRowDto r) => r.Wins),
				"rate" => (GameStatsRowDto r) => r.WinRate,
				"low" => (GameStatsRowDto r) => r.WinRateLow,
				"turns" => (GameStatsRowDto r) => r.AverageTurns,
				"players" => (GameStatsRowDto r) => r.Players,
				_ => (GameStatsRowDto r) => r.Games,
			};
			source = (sortDesc ? source.OrderByDescending(keySelector2).ThenByDescending((GameStatsRowDto r) => r.Games) : source.OrderBy(keySelector2).ThenByDescending((GameStatsRowDto r) => r.Games));
		}
		return source.ToList();
	}
}
