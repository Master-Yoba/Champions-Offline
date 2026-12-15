using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Pages;

[Route("/tiers")]
[Route("/tiers/{List}")]
public class Tiers : ComponentBase
{
	private static readonly string[] TierLetters = new string[5] { "S", "A", "B", "C", "D" };

	private static readonly (string Key, string Title, string Find, string One, string Many, bool Hardest)[] Lists = new (string, string, string, string, string, bool)[5]
	{
		("heroes", "Heroes", "Find a hero", "hero", "heroes", false),
		("aspects", "Aspects", "Find an aspect", "aspect", "aspects", false),
		("villains", "Villains", "Find a villain", "villain", "villains", true),
		("modules", "Modular sets", "Find a modular set", "set", "sets", true),
		("difficulty", "Difficulty", "Find a setting", "setting", "settings", true)
	};

	private PublicTierReportDto? report;

	private string? error;

	private string query = "";

	private bool copied;

	private bool custom;

	[Parameter]
	public string? List { get; set; }

	[SupplyParameterFromQuery(Name = "custom")]
	public string? CustomQuery { get; set; }

	private string Key
	{
		get
		{
			if (!Lists.Any(((string Key, string Title, string Find, string One, string Many, bool Hardest) l) => l.Key == List?.ToLowerInvariant()))
			{
				return "heroes";
			}
			return List.ToLowerInvariant();
		}
	}

	private (string Key, string Title, string Find, string One, string Many, bool Hardest) Meta => Lists.First(((string Key, string Title, string Find, string One, string Many, bool Hardest) l) => l.Key == Key);

	private PublicTierListDto? Current => report?.Lists.FirstOrDefault((PublicTierListDto l) => l.Key == Key);

	private string ImageHref => $"/tiers/{Key}/preview.jpg?download=1{(custom ? "&custom=1" : "")}&v={report?.BuiltAtUtc.Ticks}";

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private NavigationManager Nav { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(2, (Current == null) ? "Tier lists" : (Current.Title + " tier list"));
			renderTreeBuilder.AddMarkupContent(3, " · Marvel Champions");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(4, "\n");
		__builder.OpenComponent<HeadContent>(5);
		__builder.AddAttribute(6, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(7, "<link rel=\"stylesheet\" href=\"css/tiers.css\">");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(8, "\n\n");
		__builder.OpenElement(9, "div");
		__builder.AddAttribute(10, "class", "tl");
		__builder.OpenElement(11, "header");
		__builder.AddAttribute(12, "class", "tl-head");
		__builder.OpenElement(13, "div");
		__builder.AddAttribute(14, "class", "tl-head__inner");
		__builder.OpenElement(15, "div");
		__builder.AddAttribute(16, "class", "tl-head__title");
		__builder.AddMarkupContent(17, "<div class=\"tl-label\">Tier list</div>\n                ");
		__builder.OpenElement(18, "h1");
		__builder.AddAttribute(19, "class", "tl-h1");
		__builder.AddContent(20, Current?.Title ?? Meta.Title);
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(21, "\n            ");
		__builder.OpenElement(22, "div");
		__builder.AddAttribute(23, "class", "tl-head__tools");
		__builder.OpenElement(24, "nav");
		__builder.AddAttribute(25, "class", "tl-tabs");
		__builder.AddAttribute(26, "aria-label", "Tier lists");
		(string, string, string, string, string, bool)[] lists = Lists;
		for (int num = 0; num < lists.Length; num++)
		{
			(string Key, string Title, string Find, string One, string Many, bool Hardest) l = lists[num];
			__builder.OpenElement(27, "a");
			__builder.AddAttribute(28, "class", "tl-tab " + ((l.Key == Key) ? "is-on" : ""));
			__builder.AddAttribute(29, "href", Href(l.Key, custom));
			__builder.AddAttribute(30, "aria-current", (l.Key == Key) ? "page" : null);
			__builder.AddContent(31, l.Title);
			PublicTierListDto publicTierListDto = report?.Lists.FirstOrDefault((PublicTierListDto x) => x.Key == l.Key);
			if (publicTierListDto != null)
			{
				__builder.OpenElement(32, "span");
				__builder.AddAttribute(33, "class", "tl-tab__count");
				__builder.AddContent(34, Visible(publicTierListDto).Count);
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		string key = Key;
		if ((!(key == "aspects") && !(key == "difficulty")) || 1 == 0)
		{
			__builder.OpenElement(35, "label");
			__builder.AddAttribute(36, "class", "tl-search");
			__builder.AddMarkupContent(37, "<svg viewBox=\"0 0 20 20\" aria-hidden=\"true\"><circle cx=\"8.5\" cy=\"8.5\" r=\"5.5\"></circle><path d=\"M13 13l4.5 4.5\"></path></svg>\n                        ");
			__builder.OpenElement(38, "input");
			__builder.AddAttribute(39, "type", "search");
			__builder.AddAttribute(40, "placeholder", Meta.Find);
			__builder.AddAttribute(41, "aria-label", Meta.Find);
			__builder.AddAttribute(42, "value", BindConverter.FormatValue(query));
			__builder.AddAttribute(43, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				query = __value;
			}, query));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(44, "\n\n    ");
		__builder.OpenElement(45, "div");
		__builder.AddAttribute(46, "class", "tl-body");
		if (error != null)
		{
			__builder.OpenElement(47, "div");
			__builder.AddAttribute(48, "class", "tl-empty");
			__builder.OpenElement(49, "p");
			__builder.AddContent(50, "The tier lists didn't load. ");
			__builder.AddContent(51, error);
			__builder.CloseElement();
			__builder.AddMarkupContent(52, "\n                ");
			__builder.OpenElement(53, "button");
			__builder.AddAttribute(54, "type", "button");
			__builder.AddAttribute(55, "class", "tl-btn tl-btn--ghost");
			__builder.AddAttribute(56, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Load));
			__builder.AddContent(57, "Try again");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		else if (Current == null)
		{
			__builder.AddMarkupContent(58, "<p class=\"tl-note\">Building the lists. The first load after an update can take half a minute.</p>\n            ");
			__builder.OpenElement(59, "div");
			__builder.AddAttribute(60, "class", "tl-board");
			__builder.AddAttribute(61, "aria-busy", "true");
			string[] tierLetters = TierLetters;
			foreach (string text in tierLetters)
			{
				__builder.OpenElement(62, "section");
				__builder.AddAttribute(63, "class", "tl-row tl-tier--" + text.ToLowerInvariant());
				__builder.OpenElement(64, "div");
				__builder.AddAttribute(65, "class", "tl-row__head");
				__builder.OpenElement(66, "span");
				__builder.AddAttribute(67, "class", "tl-letter");
				__builder.AddContent(68, text);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(69, "\n                        ");
				__builder.OpenElement(70, "div");
				__builder.AddAttribute(71, "class", "tl-grid");
				int num2 = 0;
				while (true)
				{
					int num3 = num2;
					bool flag = ((text == "S" || text == "D") ? true : false);
					if (num3 >= (flag ? 4 : 14))
					{
						break;
					}
					__builder.AddMarkupContent(72, "<div class=\"tl-ghost\"></div>");
					num2++;
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		else
		{
			List<PublicTierEntryDto> source = Visible(Current);
			bool flag2 = source.Any((PublicTierEntryDto e) => e.ImageUrl != null);
			__builder.OpenElement(73, "div");
			__builder.AddAttribute(74, "class", "tl-board " + (flag2 ? "" : "tl-board--names"));
			__builder.SetKey(Key);
			string[] tierLetters = TierLetters;
			foreach (string t in tierLetters)
			{
				List<PublicTierEntryDto> list = source.Where((PublicTierEntryDto e) => e.Tier == t).ToList();
				__builder.OpenElement(75, "section");
				__builder.AddAttribute(76, "class", "tl-row tl-tier--" + t.ToLowerInvariant());
				__builder.AddAttribute(77, "aria-label", $"{t} tier, {list.Count} {Noun(list.Count)}");
				__builder.OpenElement(78, "div");
				__builder.AddAttribute(79, "class", "tl-row__head");
				__builder.OpenElement(80, "span");
				__builder.AddAttribute(81, "class", "tl-letter");
				__builder.AddContent(82, t);
				__builder.CloseElement();
				__builder.AddMarkupContent(83, "\n                            ");
				__builder.OpenElement(84, "span");
				__builder.AddAttribute(85, "class", "tl-row__meta");
				__builder.OpenElement(86, "span");
				__builder.AddAttribute(87, "class", "tl-row__note");
				__builder.AddContent(88, Note(t));
				__builder.CloseElement();
				__builder.AddMarkupContent(89, "\n                                ");
				__builder.OpenElement(90, "span");
				__builder.AddContent(91, list.Count);
				__builder.AddContent(92, " ");
				__builder.AddContent(93, Noun(list.Count));
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(94, "\n                        ");
				__builder.OpenElement(95, "div");
				__builder.AddAttribute(96, "class", "tl-grid");
				if (list.Count == 0)
				{
					__builder.AddMarkupContent(97, "<span class=\"tl-none\">None</span>");
				}
				foreach (PublicTierEntryDto item in list)
				{
					__builder.OpenElement(98, "div");
					__builder.AddAttribute(99, "class", "tl-entry " + Match(item));
					__builder.AddAttribute(100, "title", Tip(item, t));
					__builder.SetKey(item.Id);
					if (flag2)
					{
						__builder.OpenElement(101, "span");
						__builder.AddAttribute(102, "class", "tl-face");
						__builder.AddAttribute(103, "aria-hidden", "true");
						__builder.OpenElement(104, "span");
						__builder.AddAttribute(105, "class", "tl-face__mono");
						__builder.AddContent(106, Initials(item.Name));
						__builder.CloseElement();
						if (item.ImageUrl != null)
						{
							__builder.OpenElement(107, "img");
							__builder.AddAttribute(108, "src", item.ImageUrl);
							__builder.AddAttribute(109, "alt");
							__builder.AddAttribute(110, "loading", "lazy");
							__builder.AddAttribute(111, "decoding", "async");
							__builder.AddAttribute(112, "onerror", "this.remove()");
							__builder.CloseElement();
						}
						__builder.CloseElement();
					}
					__builder.OpenElement(113, "span");
					__builder.AddAttribute(114, "class", "tl-entry__name");
					__builder.AddContent(115, item.Name);
					__builder.CloseElement();
					if (item.IsCustom)
					{
						__builder.AddMarkupContent(116, "<span class=\"tl-flag\">Fan-made</span>");
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			if (!string.IsNullOrWhiteSpace(query) && source.All((PublicTierEntryDto e) => Match(e) != "is-hit"))
			{
				__builder.OpenElement(117, "p");
				__builder.AddAttribute(118, "class", "tl-note");
				__builder.AddContent(119, "Nothing called \"");
				__builder.AddContent(120, query);
				__builder.AddContent(121, "\" on this list. It needs ");
				__builder.AddContent(122, report.MinimumGames);
				__builder.AddContent(123, " games from 5 players to be ranked.");
				__builder.CloseElement();
			}
			__builder.OpenElement(124, "div");
			__builder.AddAttribute(125, "class", "tl-foot");
			__builder.OpenElement(126, "span");
			__builder.AddAttribute(127, "class", "tl-foot__text");
			__builder.AddMarkupContent(128, "\n                    Rebuilt every 6 hours from ");
			__builder.AddContent(129, report.Games.ToString("N0"));
			__builder.AddContent(130, " games played here, last ");
			__builder.AddContent(131, Ago(report.BuiltAtUtc));
			__builder.AddMarkupContent(132, ".\n                    ");
			__builder.AddContent(133, custom ? "Fan-made content included." : "Official content only.");
			__builder.CloseElement();
			__builder.AddMarkupContent(134, "\n                ");
			__builder.OpenElement(135, "span");
			__builder.AddAttribute(136, "class", "tl-foot__acts");
			__builder.OpenElement(137, "label");
			__builder.AddAttribute(138, "class", "tl-switch");
			__builder.OpenElement(139, "input");
			__builder.AddAttribute(140, "type", "checkbox");
			__builder.AddAttribute(141, "checked", custom);
			__builder.AddAttribute(142, "onchange", EventCallback.Factory.Create((object)this, (Action<ChangeEventArgs>)ToggleCustom));
			__builder.CloseElement();
			__builder.AddMarkupContent(143, "\n                        <span class=\"tl-switch__track\" aria-hidden=\"true\"></span>\n                        ");
			__builder.AddMarkupContent(144, "<span>Include fan-made</span>");
			__builder.CloseElement();
			__builder.AddMarkupContent(145, "\n                    ");
			__builder.OpenElement(146, "button");
			__builder.AddAttribute(147, "type", "button");
			__builder.AddAttribute(148, "class", "tl-btn");
			__builder.AddAttribute(149, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)CopyLink));
			__builder.AddContent(150, copied ? "Link copied" : "Copy link");
			__builder.CloseElement();
			__builder.AddMarkupContent(151, "\n                    ");
			__builder.OpenElement(152, "a");
			__builder.AddAttribute(153, "class", "tl-btn tl-btn--ghost");
			__builder.AddAttribute(154, "href", ImageHref);
			__builder.AddAttribute(155, "download", "marvel-champions-" + Key + "-tier-list.jpg");
			__builder.AddAttribute(156, "title", "The whole list as one picture, as shown here");
			__builder.AddContent(157, "Save image");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.OpenElement(158, "details");
		__builder.AddAttribute(159, "class", "tl-how");
		__builder.AddMarkupContent(160, "<summary>How these are ranked</summary>\n            ");
		__builder.OpenElement(161, "div");
		__builder.AddAttribute(162, "class", "tl-how__body");
		__builder.AddMarkupContent(163, "<p>Every finished game on this site counts, solo and multiplayer, from launch to now.</p>\n                ");
		__builder.AddMarkupContent(164, "<p>\n                    Win rates alone would mislead. New players start on the core set and Standard, strong\n                    players gather on a few heroes and play them on Expert. The ranking takes out who was\n                    playing, how many players were at the table and what they faced, then compares what\n                    is left. A villain is judged against the heroes and difficulty it was played with, and\n                    a modular set against the villain it came with.\n                </p>\n                ");
		__builder.AddMarkupContent(165, "<p>\n                    Tiers come from how far an entry sits from the middle of its list. B is the middle of\n                    the pack, S and D are the outliers at either end. Heroes and aspects put the strongest\n                    in S. Villains, sets and difficulty put the hardest in S.\n                </p>\n                ");
		__builder.OpenElement(166, "p");
		__builder.AddMarkupContent(167, "\n                    To be ranked, something needs ");
		__builder.AddContent(168, report?.MinimumGames ?? 30);
		__builder.AddMarkupContent(169, " games from at least 5 different\n                    players. Heroes that haven't been released here yet are left out.\n                ");
		__builder.CloseElement();
		__builder.AddMarkupContent(170, "\n                ");
		__builder.AddMarkupContent(171, "<p>\n                    Fan-made heroes, villains and sets are ranked against the official ones, so showing them\n                    doesn't move anything else on the list.\n                </p>");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
	}

	protected override async Task OnInitializedAsync()
	{
		await Load();
	}

	protected override void OnParametersSet()
	{
		bool flag;
		switch (CustomQuery)
		{
		case "1":
		case "true":
		case "on":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		custom = flag;
		query = "";
		copied = false;
	}

	private async Task Load()
	{
		error = null;
		try
		{
			report = await Http.GetFromJsonAsync<PublicTierReportDto>("api/tiers");
		}
		catch (Exception)
		{
			error = "Check your connection and try again.";
		}
	}

	private List<PublicTierEntryDto> Visible(PublicTierListDto list)
	{
		return list.Entries.Where((PublicTierEntryDto e) => custom || !e.IsCustom).ToList();
	}

	private string Match(PublicTierEntryDto e)
	{
		if (string.IsNullOrWhiteSpace(query))
		{
			return "";
		}
		if (!e.Name.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase))
		{
			return "is-dim";
		}
		return "is-hit";
	}

	private static string Href(string key, bool withCustom)
	{
		return "/tiers/" + key + (withCustom ? "?custom=1" : "");
	}

	private void ToggleCustom(ChangeEventArgs e)
	{
		NavigationManager nav = Nav;
		string key = Key;
		object value = e.Value;
		nav.NavigateTo(Href(key, value is bool && (bool)value), forceLoad: false, replace: true);
	}

	private async Task CopyLink()
	{
		_ = 1;
		try
		{
			await JS.InvokeVoidAsync("navigator.clipboard.writeText", new Uri(new Uri(Nav.BaseUri), Href(Key, custom).TrimStart('/')).ToString());
			copied = true;
			StateHasChanged();
			await Task.Delay(2000);
			copied = false;
		}
		catch
		{
		}
	}

	private string Noun(int n)
	{
		if (n != 1)
		{
			return Meta.Many;
		}
		return Meta.One;
	}

	private string Note(string tier)
	{
		bool item = Meta.Hardest;
		switch (tier)
		{
		case "S":
			if (!item)
			{
				return "Strongest";
			}
			return "Hardest";
		case "A":
			if (!item)
			{
				return "Strong";
			}
			return "Hard";
		case "C":
			if (!item)
			{
				return "Behind";
			}
			return "Easier";
		case "D":
			if (!item)
			{
				return "Weakest";
			}
			return "Easiest";
		default:
			return "Middle of the pack";
		}
	}

	private string Tip(PublicTierEntryDto e, string tier)
	{
		string text = $"{e.Name}: {tier} tier, from {e.Games:N0} games";
		if (Key == "heroes" && e.Aspect != null)
		{
			text = text + ". Does best in " + e.Aspect;
		}
		if (!e.IsCustom)
		{
			return text;
		}
		return text + ". Fan-made";
	}

	private static string Initials(string name)
	{
		List<string> list = (from w in name.Split(new char[4] { ' ', '-', '(', ')' }, StringSplitOptions.RemoveEmptyEntries)
			where char.IsLetterOrDigit(w[0])
			select w).ToList();
		return list.Count switch
		{
			0 => "?",
			1 => list[0].Substring(0, Math.Min(2, list[0].Length)).ToUpperInvariant(),
			_ => string.Concat(from w in list.Take(2)
				select char.ToUpperInvariant(w[0])),
		};
	}

	private static string Ago(DateTime utc)
	{
		TimeSpan timeSpan = DateTime.UtcNow - utc;
		if (timeSpan.TotalMinutes < 2.0)
		{
			return "just now";
		}
		if (timeSpan.TotalHours < 1.0)
		{
			return $"{(int)timeSpan.TotalMinutes} minutes ago";
		}
		if (timeSpan.TotalHours < 2.0)
		{
			return "an hour ago";
		}
		if (timeSpan.TotalDays < 1.0)
		{
			return $"{(int)timeSpan.TotalHours} hours ago";
		}
		return "on " + utc.ToLocalTime().ToString("MMM d");
	}
}
