using System;
using System.Collections.Generic;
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
[Route("/admin/tiers")]
public class AdminTiers : ComponentBase
{
	private PlayerTierReportDto? report;

	private DeckFinderResultDto? decks;

	private bool loading = true;

	private bool decksLoading;

	private string? error;

	private int days;

	private string hero = "";

	private int players = 1;

	private string? aspect;

	private static readonly (string Label, int Days)[] Windows = new (string, int)[4]
	{
		("All time", 0),
		("Last 90 days", 90),
		("Last 30 days", 30),
		("Last 7 days", 7)
	};

	private List<DeckRecordDto> VisibleDecks
	{
		get
		{
			if (decks != null)
			{
				return decks.Decks.Where((DeckRecordDto d) => aspect == null || d.Aspects.Contains(aspect)).ToList();
			}
			return new List<DeckRecordDto>();
		}
	}

	private List<string> AspectOptions
	{
		get
		{
			if (decks != null)
			{
				return (from a in decks.Decks.SelectMany((DeckRecordDto d) => d.Aspects)
					group a by a into g
					orderby g.Count() descending
					select g.Key).ToList();
			}
			return new List<string>();
		}
	}

	[Inject]
	private HttpClient Http { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(2, "Admin · Find a deck");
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
		__builder.AddMarkupContent(16, "\n\n        ");
		__builder.AddMarkupContent(17, "<header class=\"cyc__head\"><div><div class=\"page__eyebrow\">Admin</div>\n            <h1 class=\"page__title\">Find a deck</h1>\n            <p class=\"page__sub\">\n                Decks that have actually won with a hero at a given seat count, from games played\n                here rather than simulations. Heroes that have not shipped are excluded.\n                The tier lists further down are what the results are measured against: they say\n                what people find hard, which is the fair yardstick for judging a deck's record.\n            </p></div></header>\n\n        ");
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
		__builder.CloseElement();
		if (loading)
		{
			__builder.AddMarkupContent(25, "<p class=\"admb-note\">Loading…</p>");
		}
		else if (error != null)
		{
			__builder.OpenElement(26, "p");
			__builder.AddAttribute(27, "class", "t-small t-danger");
			__builder.AddContent(28, error);
			__builder.CloseElement();
		}
		else if (report != null)
		{
			__builder.OpenElement(29, "div");
			__builder.AddAttribute(30, "class", "admb-controls");
			__builder.OpenElement(31, "select");
			__builder.AddAttribute(32, "class", "field__input admb-select");
			__builder.AddAttribute(33, "aria-label", "Hero");
			__builder.AddAttribute(34, "value", BindConverter.FormatValue(hero));
			__builder.AddAttribute(35, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((string __value) =>
			{
				hero = __value;
				return RuntimeHelpers.InvokeAsynchronousDelegate((Func<Task>)LoadDecks);
			}, hero), hero));
			__builder.SetUpdatesAttributeName("value");
			__builder.OpenElement(36, "option");
			__builder.AddAttribute(37, "value");
			__builder.AddMarkupContent(38, "Pick a hero…");
			__builder.CloseElement();
			foreach (HeroOptionDto heroOption in report.HeroOptions)
			{
				__builder.OpenElement(39, "option");
				__builder.AddAttribute(40, "value", heroOption.Name);
				__builder.AddContent(41, heroOption.Name);
				__builder.AddContent(42, " (");
				__builder.AddContent(43, heroOption.Games);
				__builder.AddContent(44, ")");
				__builder.CloseElement();
			}
			__builder.CloseElement();
			foreach (int n in report.PlayerCounts)
			{
				__builder.OpenElement(45, "button");
				__builder.AddAttribute(46, "type", "button");
				__builder.AddAttribute(47, "class", "cyc__filter " + ((players == n) ? "is-on" : ""));
				__builder.AddAttribute(48, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SetPlayers(n)));
				__builder.SetKey(n);
				__builder.AddContent(49, n);
				__builder.AddContent(50, " ");
				__builder.AddContent(51, (n == 1) ? "player" : "players");
				__builder.CloseElement();
			}
			__builder.CloseElement();
			if (AspectOptions.Count > 1)
			{
				__builder.OpenElement(52, "div");
				__builder.AddAttribute(53, "class", "admb-controls");
				__builder.OpenElement(54, "button");
				__builder.AddAttribute(55, "type", "button");
				__builder.AddAttribute(56, "class", "cyc__filter " + ((aspect == null) ? "is-on" : ""));
				__builder.AddAttribute(57, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					aspect = null;
				}));
				__builder.AddContent(58, "All aspects");
				__builder.CloseElement();
				foreach (string a in AspectOptions)
				{
					__builder.OpenElement(59, "button");
					__builder.AddAttribute(60, "type", "button");
					__builder.AddAttribute(61, "class", "cyc__filter " + ((aspect == a) ? "is-on" : ""));
					__builder.AddAttribute(62, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						aspect = a;
					}));
					__builder.SetKey(a);
					__builder.AddContent(63, a);
					__builder.AddContent(64, " ");
					__builder.OpenElement(65, "span");
					__builder.AddAttribute(66, "class", "tiers-count");
					__builder.AddContent(67, CountFor(a));
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			if (string.IsNullOrEmpty(hero))
			{
				__builder.AddMarkupContent(68, "<p class=\"admb-note\">Pick a hero to see what has won with them.</p>");
			}
			else if (decksLoading)
			{
				__builder.AddMarkupContent(69, "<p class=\"admb-note\">Loading…</p>");
			}
			else if (decks == null || VisibleDecks.Count == 0)
			{
				__builder.OpenElement(70, "p");
				__builder.AddAttribute(71, "class", "admb-note");
				__builder.AddMarkupContent(72, "\n                    Nothing has won with ");
				__builder.AddContent(73, hero);
				__builder.AddContent(74, " at ");
				__builder.AddContent(75, players);
				__builder.AddContent(76, " ");
				__builder.AddContent(77, (players == 1) ? "player" : "players");
				__builder.AddContent(78, (aspect == null) ? "" : (" in " + aspect));
				__builder.AddMarkupContent(79, ".\n");
				if (decks != null && decks.Decks.Count > 0)
				{
					__builder.AddMarkupContent(80, "Other aspects have winning decks — pick All aspects to see them.");
				}
				else if (decks != null && decks.GamesConsidered > 0)
				{
					__builder.AddContent(81, decks.GamesConsidered);
					__builder.AddContent(82, " games were played at that count without a win.");
				}
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(83, "p");
				__builder.AddAttribute(84, "class", "admb-note");
				__builder.AddContent(85, VisibleDecks.Count);
				__builder.AddContent(86, " ");
				__builder.AddContent(87, (VisibleDecks.Count == 1) ? "deck has" : "decks have");
				__builder.AddMarkupContent(88, " won with\n                    ");
				__builder.AddContent(89, hero);
				__builder.AddContent(90, " at ");
				__builder.AddContent(91, players);
				__builder.AddContent(92, " ");
				__builder.AddContent(93, (players == 1) ? "player" : "players");
				__builder.AddContent(94, (aspect == null) ? "" : (" in " + aspect));
				__builder.AddMarkupContent(95, ", out of\n                    ");
				__builder.AddContent(96, decks.GamesConsidered);
				__builder.AddMarkupContent(97, " games. Best evidence first: repeated wins count for more\n                    than one, a hard scenario more than an easy one, Expert more than Standard. Win\n                    rate is only a tiebreak, so one lucky night does not outrank a long record.\n                ");
				__builder.CloseElement();
				__builder.AddMarkupContent(98, "\n                ");
				__builder.OpenElement(99, "div");
				__builder.AddAttribute(100, "class", "tbl-wrap");
				__builder.OpenElement(101, "table");
				__builder.AddAttribute(102, "class", "tbl");
				__builder.AddMarkupContent(103, "<thead><tr><th>#</th><th>Deck</th><th>Aspect</th><th>Record</th>\n                                <th>Beat</th><th>Why</th><th>Last played</th></tr></thead>\n                        ");
				__builder.OpenElement(104, "tbody");
				int num2 = 0;
				foreach (DeckRecordDto visibleDeck in VisibleDecks)
				{
					num2++;
					__builder.OpenElement(105, "tr");
					__builder.SetKey(visibleDeck.DeckRef);
					__builder.OpenElement(106, "td");
					__builder.AddContent(107, num2);
					__builder.CloseElement();
					__builder.AddMarkupContent(108, "\n                                    ");
					__builder.OpenElement(109, "td");
					long? deckRef = visibleDeck.DeckRef;
					long valueOrDefault;
					bool flag;
					string value2;
					if (deckRef.HasValue)
					{
						valueOrDefault = deckRef.GetValueOrDefault();
						flag = DeckReference.IsLocal(valueOrDefault);
						__builder.OpenElement(110, "a");
						if (flag)
						{
							Guid? builtDeckId = visibleDeck.BuiltDeckId;
							if (builtDeckId.HasValue)
							{
								Guid valueOrDefault2 = builtDeckId.GetValueOrDefault();
								value2 = $"/admin/deck/{valueOrDefault2}";
								goto IL_0b21;
							}
						}
						value2 = DeckReference.WebUrl(valueOrDefault);
						goto IL_0b21;
					}
					__builder.AddContent(115, visibleDeck.DeckName ?? "—");
					goto IL_0b96;
					IL_0b96:
					__builder.CloseElement();
					__builder.AddMarkupContent(116, "\n                                    ");
					__builder.OpenElement(117, "td");
					__builder.AddContent(118, string.Join(", ", visibleDeck.Aspects));
					__builder.CloseElement();
					__builder.AddMarkupContent(119, "\n                                    ");
					__builder.OpenElement(120, "td");
					__builder.AddContent(121, visibleDeck.Wins);
					__builder.AddContent(122, " / ");
					__builder.AddContent(123, visibleDeck.Games);
					__builder.AddMarkupContent(124, "\n                                        ");
					__builder.OpenElement(125, "span");
					__builder.AddAttribute(126, "class", "tiers-sub");
					__builder.AddContent(127, visibleDeck.WinRate);
					__builder.AddContent(128, "%");
					int? fastestWin = visibleDeck.FastestWin;
					string textContent2;
					if (fastestWin.HasValue)
					{
						int valueOrDefault3 = fastestWin.GetValueOrDefault();
						textContent2 = $" · fastest {valueOrDefault3} turns";
					}
					else
					{
						textContent2 = "";
					}
					__builder.AddContent(129, textContent2);
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(130, "\n                                    ");
					__builder.OpenElement(131, "td");
					foreach (BeatenScenarioDto item in visibleDeck.Beat.Take(4))
					{
						__builder.OpenElement(132, "span");
						__builder.AddAttribute(133, "class", "tiers-item");
						__builder.AddContent(134, item.Scenario);
						if (!string.IsNullOrEmpty(item.Tier))
						{
							__builder.OpenElement(135, "span");
							__builder.AddAttribute(136, "class", "tiers-badge");
							__builder.AddContent(137, item.Tier);
							__builder.CloseElement();
						}
						__builder.OpenElement(138, "span");
						__builder.AddAttribute(139, "class", "tiers-sub");
						__builder.AddContent(140, item.Wins);
						__builder.AddContent(141, " ");
						__builder.AddContent(142, (item.Wins == 1) ? "win" : "wins");
						__builder.AddContent(143, item.Expert ? ", Expert" : "");
						__builder.CloseElement();
						__builder.CloseElement();
					}
					if (visibleDeck.Beat.Count > 4)
					{
						__builder.OpenElement(144, "span");
						__builder.AddAttribute(145, "class", "tiers-sub");
						__builder.AddContent(146, "+");
						__builder.AddContent(147, visibleDeck.Beat.Count - 4);
						__builder.AddContent(148, " more");
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.AddMarkupContent(149, "\n                                    ");
					__builder.OpenElement(150, "td");
					__builder.AddContent(151, string.Join(" · ", visibleDeck.Why));
					__builder.CloseElement();
					__builder.AddMarkupContent(152, "\n                                    ");
					__builder.OpenElement(153, "td");
					__builder.AddContent(154, visibleDeck.LastPlayed.ToString("yyyy-MM-dd"));
					__builder.CloseElement();
					__builder.CloseElement();
					continue;
					IL_0b21:
					__builder.AddAttribute(111, "href", value2);
					__builder.AddAttribute(112, "target", flag ? "_self" : "_blank");
					__builder.AddAttribute(113, "rel", flag ? null : "noopener");
					__builder.AddContent(114, visibleDeck.DeckName ?? DeckReference.FallbackName(valueOrDefault));
					__builder.CloseElement();
					goto IL_0b96;
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.AddMarkupContent(155, "<h2 class=\"cyc__sub t-label t-label--lg\">What the results are measured against</h2>\n            ");
			__builder.OpenElement(156, "p");
			__builder.AddAttribute(157, "class", "admb-note");
			__builder.AddContent(158, report.GamesConsidered.ToString("N0"));
			__builder.AddContent(159, " games, ");
			__builder.AddContent(160, report.Victories.ToString("N0"));
			__builder.AddMarkupContent(161, " won.\n                A hero, scenario or module needs ");
			__builder.AddContent(162, report.MinimumGames);
			__builder.AddMarkupContent(163, " games before it is tiered at\n                all — anything rarer is noise rather than a measurement, so it is left out.\n");
			if (report.UnreleasedGamesExcluded > 0)
			{
				__builder.AddContent(164, report.UnreleasedGamesExcluded.ToString("N0"));
				__builder.AddMarkupContent(165, " more were dropped for being\n                        played with a hero that has not shipped.\n                    ");
			}
			__builder.AddMarkupContent(166, "                Scenario difficulty is grouped by the scenario a player chose, not by whichever\n                stage happened to be face up when the game ended.\n            ");
			__builder.CloseElement();
			__builder.AddMarkupContent(167, "<h3 class=\"t-h3 admb-h3\">Heroes</h3>\n            ");
			__builder.AddMarkupContent(168, "<p class=\"admb-note\">\n                S is the strongest. Each row reads win rate of games played, then the true rate,\n                so \"49% of 1,000 · true 36%\" is 1,000 games with 49% won, and an average player\n                against the scenarios people play would win 36% with that hero. The true rate\n                takes out who plays the hero and what they take it into, and it sets the tier.\n                Deck and aspect stay part of the hero. Games that were quit aren't recorded, so\n                every rate reads high.\n            </p>");
			__builder.AddContent(169, RenderTiers(report.Heroes));
			__builder.AddMarkupContent(170, "<h3 class=\"t-h3 admb-h3\">Scenarios</h3>\n            ");
			__builder.AddMarkupContent(171, "<p class=\"admb-note\">S is the hardest: the scenarios people win least against.</p>");
			__builder.AddContent(172, RenderTiers(report.Villains));
			__builder.AddMarkupContent(173, "<h3 class=\"t-h3 admb-h3\">Modules</h3>\n            ");
			__builder.AddMarkupContent(174, "<p class=\"admb-note\">S is the hardest modular set to have on the table.</p>");
			__builder.AddContent(175, RenderTiers(report.Modules));
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private int CountFor(string a)
	{
		return decks?.Decks.Count((DeckRecordDto d) => d.Aspects.Contains(a)) ?? 0;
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

	private async Task SetPlayers(int value)
	{
		if (players != value)
		{
			players = value;
			await LoadDecks();
		}
	}

	private async Task Load()
	{
		loading = true;
		error = null;
		try
		{
			report = await Http.GetFromJsonAsync<PlayerTierReportDto>($"api/admin/tiers?days={days}&topWins=1");
		}
		catch (Exception ex)
		{
			error = "Could not load the tiers: " + ex.Message;
			report = null;
		}
		loading = false;
		if (!string.IsNullOrWhiteSpace(hero))
		{
			await LoadDecks();
		}
	}

	private async Task LoadDecks()
	{
		if (string.IsNullOrWhiteSpace(hero))
		{
			decks = null;
			return;
		}
		aspect = null;
		decksLoading = true;
		try
		{
			decks = await Http.GetFromJsonAsync<DeckFinderResultDto>($"api/admin/tiers/decks?hero={Uri.EscapeDataString(hero)}&players={players}&days={days}");
		}
		catch (Exception ex)
		{
			error = "Could not load decks: " + ex.Message;
			decks = null;
		}
		decksLoading = false;
	}

	private RenderFragment RenderTiers(List<TierRowDto> rows)
	{
		return (RenderTreeBuilder __builder2) =>
		{
			__builder2.OpenElement(176, "div");
			__builder2.AddAttribute(177, "class", "tiers-bands");
			if (rows.Count == 0)
			{
				__builder2.AddMarkupContent(178, "<p class=\"admb-note\">Nothing has enough games yet.</p>");
			}
			else
			{
				string[] array = new string[5] { "S", "A", "B", "C", "D" };
				foreach (string tier in array)
				{
					List<TierRowDto> list = rows.Where((TierRowDto r) => r.Tier == tier).ToList();
					__builder2.OpenElement(179, "div");
					__builder2.AddAttribute(180, "class", "tiers-band");
					__builder2.OpenElement(181, "div");
					__builder2.AddAttribute(182, "class", "tiers-bandname tiers-bandname--" + tier.ToLowerInvariant());
					__builder2.AddContent(183, tier);
					__builder2.CloseElement();
					__builder2.AddMarkupContent(184, "\n                    ");
					__builder2.OpenElement(185, "div");
					__builder2.AddAttribute(186, "class", "tiers-bandbody");
					if (list.Count == 0)
					{
						__builder2.AddMarkupContent(187, "<span class=\"tiers-sub\">—</span>");
					}
					else
					{
						foreach (TierRowDto item in list)
						{
							__builder2.OpenElement(188, "span");
							__builder2.AddAttribute(189, "class", "tiers-item");
							__builder2.SetKey(item.Name);
							__builder2.AddContent(190, item.Name);
							__builder2.AddMarkupContent(191, "\n                                    ");
							__builder2.OpenElement(192, "span");
							__builder2.AddAttribute(193, "class", "tiers-sub");
							__builder2.AddContent(194, item.WinRate);
							__builder2.AddContent(195, "% of ");
							__builder2.AddContent(196, item.Games);
							double? trueWinRate = item.TrueWinRate;
							string textContent;
							if (trueWinRate.HasValue)
							{
								double valueOrDefault = trueWinRate.GetValueOrDefault();
								textContent = $" · true {valueOrDefault:0}%";
							}
							else
							{
								textContent = "";
							}
							__builder2.AddContent(197, textContent);
							__builder2.CloseElement();
							__builder2.CloseElement();
						}
					}
					__builder2.CloseElement();
					__builder2.CloseElement();
				}
			}
			__builder2.CloseElement();
		};
	}
}
