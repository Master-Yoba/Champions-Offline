using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Pages;

[AllowAnonymous]
[Route("/decks/shared")]
public class SharedDecks : ComponentBase
{
	private static readonly (string Key, string Label)[] Aspects = new (string, string)[5]
	{
		("aggression", "Aggression"),
		("justice", "Justice"),
		("leadership", "Leadership"),
		("protection", "Protection"),
		("pool", "'Pool")
	};

	private static readonly (string Key, string Label)[] Sorts = new (string, string)[4]
	{
		("popular", "Popular this week"),
		("played", "Most played"),
		("record", "Best record"),
		("new", "Newest")
	};

	private string? hero;

	private string? aspect;

	private string sort = "popular";

	private string query = "";

	private bool saved;

	private bool signedIn;

	private List<SharedDeckSummaryDto>? decks;

	private List<SharedDeckHeroDto> heroes = new List<SharedDeckHeroDto>();

	private bool hasMore;

	private bool loading;

	private bool failed;

	private const int TopChips = 5;

	private const int MaxSuggestions = 8;

	private string heroSearch = "";

	private bool heroFocus;

	private int active;

	private bool Filtered
	{
		get
		{
			if (hero == null && aspect == null)
			{
				return !string.IsNullOrWhiteSpace(query);
			}
			return true;
		}
	}

	private List<SharedDeckHeroDto> ChipHeroes
	{
		get
		{
			List<SharedDeckHeroDto> list = (from h in heroes
				orderby h.Count descending, h.Name
				select h).Take(5).ToList();
			if (hero != null && list.All((SharedDeckHeroDto h) => !string.Equals(h.Name, hero, StringComparison.OrdinalIgnoreCase)))
			{
				SharedDeckHeroDto sharedDeckHeroDto = heroes.FirstOrDefault((SharedDeckHeroDto h) => string.Equals(h.Name, hero, StringComparison.OrdinalIgnoreCase));
				if (sharedDeckHeroDto != null)
				{
					list.Insert(0, sharedDeckHeroDto);
				}
			}
			return list;
		}
	}

	private List<SharedDeckHeroDto> Suggestions
	{
		get
		{
			string q = heroSearch.Trim();
			if (q.Length == 0)
			{
				return new List<SharedDeckHeroDto>();
			}
			return (from x in (from h in heroes
					select (h: h, r: Rank(h.Name)) into x
					where x.r < 3
					orderby x.r, x.h.Count descending, x.h.Name
					select x).Take(8)
				select x.h).ToList();
			int Rank(string name)
			{
				if (!name.StartsWith(q, StringComparison.OrdinalIgnoreCase))
				{
					if (!name.Split(' ', '-', '(', '/').Any((string w) => w.StartsWith(q, StringComparison.OrdinalIgnoreCase)))
					{
						if (!name.Contains(q, StringComparison.OrdinalIgnoreCase))
						{
							return 3;
						}
						return 2;
					}
					return 1;
				}
				return 0;
			}
		}
	}

	private bool SuggestOpen
	{
		get
		{
			if (heroFocus)
			{
				return Suggestions.Count > 0;
			}
			return false;
		}
	}

	[Inject]
	private AuthenticationStateProvider AuthState { get; set; }

	[Inject]
	private NavigationManager Nav { get; set; }

	[Inject]
	private IDeckBuilderApiService Builder { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(2, "Shared decks · Marvel Champions");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\n\n");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "sf");
		__builder.OpenElement(6, "header");
		__builder.AddAttribute(7, "class", "sf__head");
		__builder.AddMarkupContent(8, "<h1 class=\"sf__title\">Shared decks</h1>\n    ");
		__builder.AddMarkupContent(9, "<p class=\"sf__sub\">Decks players have shared here. Open one to see the list, or play it against any villain. To add one of yours, press Deck page on it in the deck builder.</p>\n    ");
		__builder.OpenElement(10, "form");
		__builder.AddAttribute(11, "class", "sf__search");
		__builder.AddAttribute(12, "onsubmit", EventCallback.Factory.Create<EventArgs>((object)this, (Func<Task>)Search));
		__builder.AddEventPreventDefaultAttribute(13, "onsubmit", value: true);
		__builder.AddMarkupContent(14, "<label class=\"sf__sr\" for=\"sf-q\">Search decks</label>\n      ");
		__builder.OpenElement(15, "input");
		__builder.AddAttribute(16, "id", "sf-q");
		__builder.AddAttribute(17, "type", "search");
		__builder.AddAttribute(18, "placeholder", "Search by deck, hero, card or player");
		__builder.AddAttribute(19, "value", BindConverter.FormatValue(query));
		__builder.AddAttribute(20, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
		{
			query = __value;
		}, query));
		__builder.SetUpdatesAttributeName("value");
		__builder.CloseElement();
		__builder.AddMarkupContent(21, "\n      ");
		__builder.OpenComponent<Button>(22);
		__builder.AddComponentParameter(23, "Weight", "primary");
		__builder.AddComponentParameter(24, "Size", "lg");
		__builder.AddComponentParameter(25, "Href", "/decks");
		__builder.AddAttribute(26, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(27, "Build a deck");
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(28, "\n\n  ");
		__builder.OpenElement(29, "div");
		__builder.AddAttribute(30, "class", "sf__bar");
		__builder.OpenElement(31, "div");
		__builder.AddAttribute(32, "class", "sf__barin");
		__builder.OpenElement(33, "div");
		__builder.AddAttribute(34, "class", "sf__herorow");
		__builder.OpenElement(35, "div");
		__builder.AddAttribute(36, "class", "sf__find");
		__builder.AddMarkupContent(37, "<label class=\"sf__sr\" for=\"sf-hero\">Find a hero</label>\n        ");
		__builder.OpenElement(38, "input");
		__builder.AddAttribute(39, "id", "sf-hero");
		__builder.AddAttribute(40, "type", "search");
		__builder.AddAttribute(41, "autocomplete", "off");
		__builder.AddAttribute(42, "placeholder", "Type a hero name");
		__builder.AddAttribute(43, "role", "combobox");
		__builder.AddAttribute(44, "aria-autocomplete", "list");
		__builder.AddAttribute(45, "aria-controls", "sf-hero-list");
		__builder.AddAttribute(46, "aria-expanded", SuggestOpen ? "true" : "false");
		__builder.AddAttribute(47, "aria-activedescendant", SuggestOpen ? $"sf-hero-{active}" : null);
		__builder.AddAttribute(48, "value", heroSearch);
		__builder.AddAttribute(49, "oninput", EventCallback.Factory.Create((object)this, (Action<ChangeEventArgs>)HeroTyped));
		__builder.AddAttribute(50, "onkeydown", EventCallback.Factory.Create((object)this, (Func<KeyboardEventArgs, Task>)HeroKey));
		__builder.AddAttribute(51, "onfocus", EventCallback.Factory.Create<FocusEventArgs>(this, () =>
		{
			heroFocus = true;
		}));
		__builder.AddAttribute(52, "onblur", EventCallback.Factory.Create<FocusEventArgs>(this, () =>
		{
			heroFocus = false;
		}));
		__builder.CloseElement();
		if (SuggestOpen)
		{
			__builder.OpenElement(53, "ul");
			__builder.AddAttribute(54, "id", "sf-hero-list");
			__builder.AddAttribute(55, "class", "sf__suggest");
			__builder.AddAttribute(56, "role", "listbox");
			__builder.AddAttribute(57, "aria-label", "Heroes");
			foreach (var item2 in Suggestions.Select((SharedDeckHeroDto item2, int item3) => (h: item2, i: item3)))
			{
				var (h, i) = item2;
				__builder.OpenElement(58, "li");
				__builder.AddAttribute(59, "id", $"sf-hero-{i}");
				__builder.AddAttribute(60, "role", "option");
				__builder.AddAttribute(61, "aria-selected", (i == active) ? "true" : "false");
				__builder.AddAttribute(62, "class", "sf__option " + ((i == active) ? "is-active" : ""));
				__builder.AddAttribute(63, "onmousedown", EventCallback.Factory.Create<MouseEventArgs>(this, () => PickHero(h.Name)));
				__builder.AddEventPreventDefaultAttribute(64, "onmousedown", value: true);
				__builder.AddAttribute(65, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					active = i;
				}));
				__builder.SetKey(h.Name);
				__builder.OpenElement(66, "span");
				__builder.AddAttribute(67, "class", "sf__face");
				__builder.AddAttribute(68, "aria-hidden", "true");
				if (!string.IsNullOrEmpty(h.ImageUrl))
				{
					__builder.OpenElement(69, "img");
					__builder.AddAttribute(70, "src", h.ImageUrl);
					__builder.AddAttribute(71, "alt");
					__builder.AddAttribute(72, "loading", "lazy");
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(73, "span");
					__builder.AddContent(74, h.Name.Substring(0, 1));
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(75, "\n                ");
				__builder.OpenElement(76, "span");
				__builder.AddAttribute(77, "class", "sf__chipname");
				__builder.AddContent(78, h.Name);
				__builder.CloseElement();
				__builder.AddMarkupContent(79, "\n                ");
				__builder.OpenElement(80, "span");
				__builder.AddAttribute(81, "class", "sf__chipcount");
				__builder.AddContent(82, h.Count);
				__builder.AddContent(83, " ");
				__builder.AddContent(84, (h.Count == 1) ? "deck" : "decks");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		else if (heroFocus && !string.IsNullOrWhiteSpace(heroSearch))
		{
			__builder.AddMarkupContent(85, "<div class=\"sf__suggest sf__nomatch\">No shared decks for a hero called that.</div>");
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(86, "\n      ");
		__builder.OpenElement(87, "div");
		__builder.AddAttribute(88, "class", "sf__heroes");
		__builder.AddAttribute(89, "role", "group");
		__builder.AddAttribute(90, "aria-label", "Hero");
		__builder.OpenElement(91, "button");
		__builder.AddAttribute(92, "type", "button");
		__builder.AddAttribute(93, "class", "sf__all " + ((hero == null) ? "is-on" : ""));
		__builder.AddAttribute(94, "aria-pressed", (hero == null) ? "true" : "false");
		__builder.AddAttribute(95, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SetHero(null)));
		__builder.AddContent(96, "All heroes");
		__builder.CloseElement();
		foreach (SharedDeckHeroDto h2 in ChipHeroes)
		{
			bool on = string.Equals(hero, h2.Name, StringComparison.OrdinalIgnoreCase);
			__builder.OpenElement(97, "button");
			__builder.AddAttribute(98, "type", "button");
			__builder.AddAttribute(99, "class", "sf__chip " + (on ? "is-on" : ""));
			__builder.AddAttribute(100, "aria-pressed", on ? "true" : "false");
			__builder.AddAttribute(101, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SetHero(on ? null : h2.Name)));
			__builder.SetKey(h2.Name);
			__builder.OpenElement(102, "span");
			__builder.AddAttribute(103, "class", "sf__face");
			__builder.AddAttribute(104, "aria-hidden", "true");
			if (!string.IsNullOrEmpty(h2.ImageUrl))
			{
				__builder.OpenElement(105, "img");
				__builder.AddAttribute(106, "src", h2.ImageUrl);
				__builder.AddAttribute(107, "alt");
				__builder.AddAttribute(108, "loading", "lazy");
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(109, "span");
				__builder.AddContent(110, h2.Name.Substring(0, 1));
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(111, "\n            ");
			__builder.OpenElement(112, "span");
			__builder.AddAttribute(113, "class", "sf__chipname");
			__builder.AddContent(114, h2.Name);
			__builder.CloseElement();
			__builder.AddMarkupContent(115, "\n            ");
			__builder.OpenElement(116, "span");
			__builder.AddAttribute(117, "class", "sf__chipcount");
			__builder.AddContent(118, h2.Count);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(119, "\n\n      ");
		__builder.OpenElement(120, "div");
		__builder.AddAttribute(121, "class", "sf__filters");
		__builder.OpenElement(122, "div");
		__builder.AddAttribute(123, "class", "sf__aspects");
		__builder.AddAttribute(124, "role", "group");
		__builder.AddAttribute(125, "aria-label", "Aspect");
		(string, string)[] aspects = Aspects;
		for (int num = 0; num < aspects.Length; num++)
		{
			(string, string) tuple2 = aspects[num];
			string key = tuple2.Item1;
			string item = tuple2.Item2;
			bool on2 = aspect == key;
			__builder.OpenElement(126, "button");
			__builder.AddAttribute(127, "type", "button");
			__builder.AddAttribute(128, "class", "sf__pill is-" + key + " " + (on2 ? "is-on" : ""));
			__builder.AddAttribute(129, "aria-pressed", on2 ? "true" : "false");
			__builder.AddAttribute(130, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SetAspect(on2 ? null : key)));
			__builder.SetKey(key);
			__builder.AddMarkupContent(131, "<i></i>");
			__builder.AddContent(132, item);
			__builder.CloseElement();
		}
		if (signedIn)
		{
			__builder.OpenElement(133, "button");
			__builder.AddAttribute(134, "type", "button");
			__builder.AddAttribute(135, "class", "sf__pill sf__pill--saved " + (saved ? "is-on" : ""));
			__builder.AddAttribute(136, "aria-pressed", saved ? "true" : "false");
			__builder.AddAttribute(137, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ToggleSaved));
			__builder.OpenElement(138, "svg");
			__builder.AddAttribute(139, "width", "13");
			__builder.AddAttribute(140, "height", "13");
			__builder.AddAttribute(141, "viewBox", "0 0 24 24");
			__builder.AddAttribute(142, "fill", saved ? "currentColor" : "none");
			__builder.AddAttribute(143, "stroke", "currentColor");
			__builder.AddAttribute(144, "stroke-width", "2");
			__builder.AddAttribute(145, "stroke-linecap", "round");
			__builder.AddAttribute(146, "stroke-linejoin", "round");
			__builder.AddAttribute(147, "aria-hidden", "true");
			__builder.AddMarkupContent(148, "<path d=\"M19 21l-7-5-7 5V5a2 2 0 0 1 2-2h10a2 2 0 0 1 2 2z\"></path>");
			__builder.CloseElement();
			__builder.AddMarkupContent(149, "\n              Saved\n            ");
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(150, "\n        ");
		__builder.OpenElement(151, "label");
		__builder.AddAttribute(152, "class", "sf__sort");
		__builder.AddMarkupContent(153, "Sort\n          ");
		__builder.OpenElement(154, "select");
		__builder.AddAttribute(155, "value", sort);
		__builder.AddAttribute(156, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)SetSort));
		aspects = Sorts;
		for (int num = 0; num < aspects.Length; num++)
		{
			var (value, textContent) = aspects[num];
			__builder.OpenElement(157, "option");
			__builder.AddAttribute(158, "value", value);
			__builder.AddContent(159, textContent);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(160, "\n\n  ");
		__builder.OpenElement(161, "main");
		__builder.AddAttribute(162, "class", "sf__body");
		if (decks == null && loading)
		{
			__builder.AddMarkupContent(163, "<p class=\"sf__note\">Loading…</p>");
		}
		else if (failed && (decks == null || decks.Count == 0))
		{
			__builder.OpenElement(164, "div");
			__builder.AddAttribute(165, "class", "sf__empty");
			__builder.AddMarkupContent(166, "<p>Couldn't load shared decks. Try again in a moment.</p>\n        ");
			__builder.OpenComponent<Button>(167);
			__builder.AddComponentParameter(168, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Reload)));
			__builder.AddAttribute(169, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(170, "Try again");
			}));
			__builder.CloseComponent();
			__builder.CloseElement();
		}
		else if (decks == null || decks.Count == 0)
		{
			__builder.OpenElement(171, "div");
			__builder.AddAttribute(172, "class", "sf__empty");
			if (saved)
			{
				__builder.AddMarkupContent(173, "<p>You haven't saved any decks yet. Press Save on a shared deck and it shows up here.</p>\n          ");
				__builder.OpenComponent<Button>(174);
				__builder.AddComponentParameter(175, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)ToggleSaved)));
				__builder.AddAttribute(176, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(177, "Show all shared decks");
				}));
				__builder.CloseComponent();
			}
			else if (Filtered)
			{
				__builder.AddMarkupContent(178, "<p>No shared decks match.</p>\n          ");
				__builder.OpenComponent<Button>(179);
				__builder.AddComponentParameter(180, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)ClearFilters)));
				__builder.AddAttribute(181, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(182, "Clear the filters");
				}));
				__builder.CloseComponent();
			}
			else
			{
				__builder.AddMarkupContent(183, "<p>\n            No decks are listed yet. To list one of yours, press Deck page on it in the deck\n            builder, then Share and list it.\n          </p>\n          ");
				__builder.OpenComponent<Button>(184);
				__builder.AddComponentParameter(185, "Weight", "primary");
				__builder.AddComponentParameter(186, "Href", "/decks");
				__builder.AddAttribute(187, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(188, "Open the deck builder");
				}));
				__builder.CloseComponent();
			}
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(189, "div");
			__builder.AddAttribute(190, "class", "sf__grid");
			foreach (SharedDeckSummaryDto deck in decks)
			{
				int num2 = deck.Wins + deck.Losses;
				__builder.OpenElement(191, "a");
				__builder.AddAttribute(192, "class", "sf__tile is-" + AspectKey(deck.Aspect));
				__builder.AddAttribute(193, "href", "/d/" + deck.ShareCode);
				__builder.SetKey(deck.ShareCode);
				__builder.OpenElement(194, "div");
				__builder.AddAttribute(195, "class", "sf__hand");
				if (deck.FanImageUrls.Count > 0)
				{
					__builder.OpenElement(196, "div");
					__builder.AddAttribute(197, "class", "sf__fan sf__fan--l");
					__builder.OpenElement(198, "img");
					__builder.AddAttribute(199, "src", deck.FanImageUrls[0]);
					__builder.AddAttribute(200, "alt");
					__builder.AddAttribute(201, "aria-hidden", "true");
					__builder.AddAttribute(202, "loading", "lazy");
					__builder.CloseElement();
					__builder.CloseElement();
				}
				if (deck.FanImageUrls.Count > 1)
				{
					__builder.OpenElement(203, "div");
					__builder.AddAttribute(204, "class", "sf__fan sf__fan--r");
					__builder.OpenElement(205, "img");
					__builder.AddAttribute(206, "src", deck.FanImageUrls[1]);
					__builder.AddAttribute(207, "alt");
					__builder.AddAttribute(208, "aria-hidden", "true");
					__builder.AddAttribute(209, "loading", "lazy");
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.OpenElement(210, "div");
				__builder.AddAttribute(211, "class", "sf__fan sf__fan--c");
				__builder.OpenElement(212, "img");
				__builder.AddAttribute(213, "src", deck.HeroImageUrl);
				__builder.AddAttribute(214, "alt");
				__builder.AddAttribute(215, "aria-hidden", "true");
				__builder.AddAttribute(216, "loading", "lazy");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(217, "\n            ");
				__builder.OpenElement(218, "div");
				__builder.AddAttribute(219, "class", "sf__info");
				__builder.OpenElement(220, "div");
				__builder.AddAttribute(221, "class", "sf__meta");
				__builder.AddContent(222, deck.HeroName);
				__builder.AddContent(223, " ");
				__builder.OpenElement(224, "span");
				__builder.AddAttribute(225, "class", "sf__asp");
				__builder.AddMarkupContent(226, "<i></i>");
				__builder.AddContent(227, deck.Aspect);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(228, "\n              ");
				__builder.OpenElement(229, "div");
				__builder.AddAttribute(230, "class", "sf__name");
				__builder.AddContent(231, deck.Name);
				__builder.CloseElement();
				__builder.AddMarkupContent(232, "\n              ");
				__builder.OpenElement(233, "div");
				__builder.AddAttribute(234, "class", "sf__by");
				__builder.AddContent(235, "by ");
				__builder.AddContent(236, deck.OwnerName);
				__builder.CloseElement();
				__builder.AddMarkupContent(237, "\n              ");
				__builder.OpenElement(238, "div");
				__builder.AddAttribute(239, "class", "sf__stats");
				__builder.OpenElement(240, "span");
				__builder.AddAttribute(241, "title", "Likes");
				__builder.AddMarkupContent(242, "<svg width=\"12\" height=\"12\" viewBox=\"0 0 24 24\" fill=\"currentColor\" aria-hidden=\"true\"><path d=\"M20.8 4.6a5.5 5.5 0 0 0-7.8 0L12 5.7l-1-1.1a5.5 5.5 0 0 0-7.8 7.8l1 1.1L12 21l7.8-7.5 1-1.1a5.5 5.5 0 0 0 0-7.8z\"></path></svg>\n                  ");
				__builder.AddContent(243, deck.LikeCount);
				__builder.CloseElement();
				if (num2 == 0)
				{
					__builder.AddMarkupContent(244, "<span>No games yet</span>");
				}
				else
				{
					foreach (DeckRecordText.Part item3 in DeckRecordText.Parts(deck.StandardWins, deck.StandardLosses, deck.ExpertWins, deck.ExpertLosses))
					{
						__builder.OpenElement(245, "span");
						__builder.AddAttribute(246, "title", item3.Title);
						__builder.AddContent(247, item3.Difficulty);
						__builder.AddContent(248, " ");
						__builder.OpenElement(249, "b");
						__builder.AddAttribute(250, "class", "sf__wl");
						__builder.AddContent(251, item3.Score);
						__builder.CloseElement();
						__builder.CloseElement();
					}
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			if (hasMore)
			{
				__builder.OpenElement(252, "div");
				__builder.AddAttribute(253, "class", "sf__more");
				__builder.OpenComponent<Button>(254);
				__builder.AddComponentParameter(255, "Size", "lg");
				__builder.AddComponentParameter(256, "Disabled", RuntimeHelpers.TypeCheck(loading));
				__builder.AddComponentParameter(257, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)ShowMore)));
				__builder.AddAttribute(258, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(259, loading ? "Loading…" : "Show more decks");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
			}
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(260, "\n\n\n");
		__builder.AddMarkupContent(261, "<style>\n    /* The shell's main element is overflow-y:auto for the board; on this page the window scrolls,\n       so that made the filter bar's sticky measure against a box that never moves. */\n    .app__main:has(.sf) { overflow: visible; }\n    .sf {\n        background:\n            radial-gradient(900px 480px at 50% 0%, var(--hero-soft), transparent 70%),\n            var(--surface-table);\n        min-height: 100%;\n    }\n    .sf__sr { position: absolute; width: 1px; height: 1px; overflow: hidden; clip: rect(0 0 0 0); white-space: nowrap; }\n\n    .sf__head { max-width: 1280px; margin: 0 auto; padding: var(--s-7) var(--s-6) var(--s-2); text-align: center; }\n    .sf__title:focus { outline: none; }\n    .sf__title {\n        margin: 0;\n        font-family: var(--font-display); font-weight: var(--wt-max);\n        font-size: clamp(48px, 8vw, 88px); line-height: .92;\n        letter-spacing: .01em; text-transform: uppercase; color: var(--ink-1);\n    }\n    .sf__sub { margin: var(--s-3) 0 0; font-size: var(--fs-lead); color: var(--ink-3); }\n    .sf__search { display: flex; justify-content: center; gap: var(--s-2); flex-wrap: wrap; margin-top: var(--s-5); }\n    .sf__search input {\n        flex: 1 1 0; width: auto; max-width: 420px; min-width: 0; box-sizing: border-box; min-height: 44px;\n        font: inherit; font-size: var(--fs-lead); color: var(--ink-1);\n        background: var(--surface-raised); border: 1px solid var(--line-2);\n        padding: 0 var(--s-4);\n    }\n    .sf__search input:focus { outline: 2px solid var(--hero); outline-offset: -1px; }\n\n    /* ------------------------------------------------------------- filters -- */\n    .sf__bar {\n        position: sticky; top: 0; z-index: 5; margin-top: var(--s-5);\n        background: var(--scrim); backdrop-filter: blur(8px);\n        border-top: 1px solid var(--line-1); border-bottom: 1px solid var(--line-1);\n    }\n    .sf__barin { max-width: 1280px; margin: 0 auto; padding: var(--s-3) var(--s-6); display: grid; grid-template-columns: minmax(0, 1fr); gap: var(--s-3); }\n\n    /* One scrolling row of faces: the list grows with every hero someone lists a deck for,\n       and wrapping it would push the decks off the first screen. */\n    .sf__heroes {\n        display: flex; gap: var(--s-2); align-items: center;\n        overflow-x: auto; scrollbar-width: thin; padding-bottom: 2px;\n    }\n    .sf__all {\n        flex: none; height: 40px; padding: 0 var(--s-4);\n        font: inherit; font-size: var(--fs-body); font-weight: var(--wt-label);\n        color: var(--ink-2); background: transparent;\n        border: 1px solid var(--line-2); border-radius: var(--r-chip); cursor: pointer;\n    }\n    .sf__all.is-on { color: var(--surface-table); background: var(--ink-1); border-color: var(--ink-1); }\n    .sf__chip {\n        flex: none; display: inline-flex; align-items: center; gap: var(--s-2);\n        height: 40px; padding: 0 var(--s-3) 0 4px;\n        font: inherit; font-size: var(--fs-body); font-weight: var(--wt-label); color: var(--ink-2);\n        background: transparent; border: 1px solid var(--line-2); border-radius: var(--r-chip); cursor: pointer;\n    }\n    .sf__chip:hover { border-color: var(--line-3); color: var(--ink-1); }\n\n    /* The type-ahead box sits outside the scrolling chips, so it is always on screen. */\n    .sf__herorow { display: flex; gap: var(--s-3); align-items: center; min-width: 0; }\n    .sf__herorow .sf__heroes { flex: 1; min-width: 0; }\n    .sf__find { position: relative; flex: none; width: 240px; }\n    .sf__find input {\n        width: 100%; height: 40px; padding: 0 var(--s-4);\n        font: inherit; font-size: var(--fs-body); color: var(--ink-1);\n        background: var(--surface-inset); border: 1px solid var(--line-2); border-radius: var(--r-chip);\n    }\n    .sf__find input:focus { outline: 2px solid var(--hero); outline-offset: -1px; }\n    .sf__suggest {\n        position: absolute; z-index: 20; top: calc(100% + 4px); left: 0; min-width: 100%; width: max-content; max-width: min(360px, 90vw);\n        margin: 0; padding: var(--s-1); list-style: none;\n        background: var(--surface-raised, var(--surface-table)); border: 1px solid var(--line-2);\n        border-radius: var(--r-card, 8px); box-shadow: var(--e-lift);\n    }\n    .sf__option {\n        display: flex; align-items: center; gap: var(--s-2);\n        padding: var(--s-1) var(--s-3) var(--s-1) var(--s-1); border-radius: var(--r-chip);\n        color: var(--ink-2); cursor: pointer;\n    }\n    .sf__option.is-active { background: var(--surface-inset); color: var(--ink-1); }\n    .sf__option .sf__chipcount { margin-left: auto; padding-left: var(--s-3); }\n    .sf__nomatch { padding: var(--s-3); color: var(--ink-3); font-size: var(--fs-small, 14px); }\n    .sf__chip.is-on { color: var(--ink-1); border-color: var(--hero); box-shadow: 0 0 0 1px var(--hero); }\n    .sf__face {\n        position: relative; overflow: hidden; flex: none;\n        width: 30px; height: 30px; border-radius: 50%;\n        background: var(--surface-inset); display: grid; place-items: center;\n        font-weight: var(--wt-strong);\n    }\n    /* The hero card's art, cropped to the face: the card is 710x1030 and the portrait sits\n       in its upper middle. */\n    .sf__face img { position: absolute; width: 78px; left: -24px; top: -9px; max-width: none; }\n    .sf__chipname { white-space: nowrap; }\n    .sf__chipcount { color: var(--ink-3); font-variant-numeric: tabular-nums; }\n\n    .sf__filters { display: flex; gap: var(--s-3); flex-wrap: wrap; align-items: center; justify-content: space-between; }\n    .sf__aspects { display: flex; gap: var(--s-2); flex-wrap: wrap; }\n    .sf__pill {\n        --pill: var(--aspect-basic);\n        display: inline-flex; align-items: center; gap: 7px;\n        height: 36px; padding: 0 var(--s-3);\n        font: inherit; font-size: var(--fs-body); font-weight: var(--wt-label);\n        color: var(--ink-2); background: transparent;\n        border: 1px solid var(--line-2); border-radius: var(--r-chip); cursor: pointer;\n    }\n    .sf__pill i { width: 9px; height: 9px; border-radius: 50%; background: var(--pill); }\n    .sf__pill:hover { color: var(--ink-1); border-color: var(--line-3); }\n    .sf__pill.is-on { color: var(--ink-1); border-color: var(--pill); background: color-mix(in srgb, var(--pill) 16%, transparent); }\n    .sf__pill.is-aggression { --pill: var(--aspect-aggression); }\n    .sf__pill.is-justice    { --pill: var(--aspect-justice); }\n    .sf__pill.is-leadership { --pill: var(--aspect-leadership); }\n    .sf__pill.is-protection { --pill: var(--aspect-protection); }\n    .sf__pill.is-pool       { --pill: var(--accent); }\n    .sf__pill--saved { --pill: var(--hero); }\n\n    .sf__sort { display: inline-flex; align-items: center; gap: var(--s-2); font-size: var(--fs-body); color: var(--ink-3); }\n    .sf__sort select {\n        height: 36px; padding: 0 var(--s-3);\n        font: inherit; font-weight: var(--wt-label); color: var(--ink-1);\n        background: var(--surface-raised); border: 1px solid var(--line-2);\n    }\n\n    /* --------------------------------------------------------------- tiles -- */\n    .sf__body { max-width: 1280px; margin: 0 auto; padding: var(--s-6) var(--s-6) var(--s-8); }\n    .sf__note { color: var(--ink-3); text-align: center; }\n    .sf__empty { display: grid; justify-items: center; gap: var(--s-3); padding: var(--s-7) 0; text-align: center; }\n    .sf__empty p { margin: 0; max-width: 520px; font-size: var(--fs-lead); color: var(--ink-2); line-height: var(--lh-prose); }\n\n    .sf__grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(260px, 1fr)); gap: var(--s-5); }\n\n    .sf__tile {\n        --tile: var(--aspect-basic);\n        display: block; overflow: hidden;\n        text-decoration: none; color: inherit;\n        background: var(--surface-raised); border: 1px solid var(--line-1);\n        transition: border-color .2s ease;\n    }\n    .sf__tile.is-aggression { --tile: var(--aspect-aggression); }\n    .sf__tile.is-justice    { --tile: var(--aspect-justice); }\n    .sf__tile.is-leadership { --tile: var(--aspect-leadership); }\n    .sf__tile.is-protection { --tile: var(--aspect-protection); }\n    .sf__tile.is-pool       { --tile: var(--accent); }\n    .sf__tile:hover, .sf__tile:focus-visible { border-color: var(--line-3); outline: none; }\n    .sf__tile:focus-visible { box-shadow: 0 0 0 2px var(--hero); }\n\n    .sf__hand {\n        position: relative; height: 230px; overflow: hidden;\n        background: radial-gradient(260px 180px at 50% 75%,\n            color-mix(in srgb, var(--tile) 30%, transparent), transparent 70%);\n    }\n    .sf__fan { position: absolute; left: 50%; transform-origin: 50% 100%; transition: transform .25s ease; }\n    .sf__fan img {\n        width: 100%; display: block; border-radius: var(--r-card);\n        aspect-ratio: 710 / 1030; object-fit: cover; background: var(--surface-inset);\n    }\n    .sf__fan--l, .sf__fan--r { top: 46px; width: 108px; }\n    .sf__fan--l { margin-left: -118px; transform: rotate(-11deg); }\n    .sf__fan--r { margin-left: 10px; transform: rotate(11deg); }\n    .sf__fan--l img, .sf__fan--r img { box-shadow: var(--e-card); filter: brightness(.85); }\n    .sf__fan--c { top: 22px; width: 132px; margin-left: -66px; z-index: 2; }\n    .sf__fan--c img { box-shadow: var(--e-lift); }\n    .sf__tile:hover .sf__fan--l, .sf__tile:focus-visible .sf__fan--l { transform: translateX(-18px) rotate(-18deg); }\n    .sf__tile:hover .sf__fan--r, .sf__tile:focus-visible .sf__fan--r { transform: translateX(18px) rotate(18deg); }\n    .sf__tile:hover .sf__fan--c, .sf__tile:focus-visible .sf__fan--c { transform: translateY(-8px); }\n    @media (prefers-reduced-motion: reduce) { .sf__fan { transition: none; } }\n\n    .sf__info { padding: var(--s-3) var(--s-4) var(--s-4); border-top: 1px solid var(--line-1); }\n    .sf__meta {\n        display: flex; align-items: center; gap: var(--s-2);\n        font-size: var(--fs-small); font-weight: var(--wt-label);\n        letter-spacing: var(--track-caps); text-transform: uppercase; color: var(--ink-3);\n    }\n    .sf__asp { display: inline-flex; align-items: center; gap: 5px; color: var(--tile); }\n    .sf__asp i { width: 7px; height: 7px; border-radius: 50%; background: var(--tile); }\n    .sf__name {\n        margin-top: 6px; font-size: var(--fs-h3); font-weight: var(--wt-strong); color: var(--ink-1);\n        overflow: hidden; text-overflow: ellipsis; white-space: nowrap;\n    }\n    .sf__by { margin-top: 2px; font-size: var(--fs-body); color: var(--ink-3); }\n    .sf__stats {\n        display: flex; gap: var(--s-4); margin-top: var(--s-3);\n        font-weight: var(--wt-label); font-size: var(--fs-body); color: var(--ink-2);\n        font-variant-numeric: tabular-nums;\n    }\n    .sf__stats span { display: inline-flex; align-items: center; gap: 5px; }\n    .sf__wl { color: var(--ink-1); font-weight: var(--wt-strong); font-variant-numeric: tabular-nums; }\n    /* fill in CSS: a site-wide rule forces svg fill to none over the attribute. */\n    .sf__stats svg { color: var(--danger-ink); fill: currentColor; }\n    .sf__pill--saved.is-on svg { fill: currentColor; }\n\n    .sf__more { display: flex; justify-content: center; margin-top: var(--s-6); }\n\n    @media (max-width: 640px) {\n        .sf__head { padding: var(--s-6) var(--s-4) var(--s-2); }\n        .sf__barin, .sf__body { padding-left: var(--s-4); padding-right: var(--s-4); }\n        /* Pinned, three rows of filters were half a phone screen. */\n        .sf__bar { position: static; }\n        .sf__aspects { flex-wrap: nowrap; overflow-x: auto; scrollbar-width: none; max-width: 100%; }\n        .sf__pill { flex: none; }\n        .sf__herorow { flex-wrap: wrap; }\n        .sf__find { width: 100%; }\n        .sf__herorow .sf__heroes { flex-basis: 100%; }\n        .sf__sub { font-size: var(--fs-body); }\n    }\n</style>");
	}

	protected override async Task OnInitializedAsync()
	{
		ReadQuery();
		signedIn = (await AuthState.GetAuthenticationStateAsync()).User.Identity?.IsAuthenticated ?? false;
		if (!signedIn)
		{
			saved = false;
		}
		await Load(append: false);
	}

	private void ReadQuery()
	{
		string[] array = new Uri(Nav.Uri).Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries);
		foreach (string obj in array)
		{
			string[] array2 = obj.Split('=', 2);
			string value = ((array2.Length > 1) ? Uri.UnescapeDataString(array2[1].Replace('+', ' ')) : "");
			switch (array2[0])
			{
			case "hero":
				hero = (string.IsNullOrWhiteSpace(value) ? null : value);
				break;
			case "aspect":
				aspect = (Aspects.Any(((string Key, string Label) a) => a.Key == value) ? value : null);
				break;
			case "sort":
				if (Sorts.Any(((string Key, string Label) s) => s.Key == value))
				{
					sort = value;
				}
				break;
			case "q":
				query = value;
				break;
			case "saved":
				saved = value == "true";
				break;
			}
		}
	}

	private void WriteQuery()
	{
		List<string> list = new List<string>();
		if (hero != null)
		{
			list.Add("hero=" + Uri.EscapeDataString(hero));
		}
		if (aspect != null)
		{
			list.Add("aspect=" + aspect);
		}
		if (sort != "popular")
		{
			list.Add("sort=" + sort);
		}
		if (!string.IsNullOrWhiteSpace(query))
		{
			list.Add("q=" + Uri.EscapeDataString(query.Trim()));
		}
		if (saved)
		{
			list.Add("saved=true");
		}
		Nav.NavigateTo("/decks/shared" + ((list.Count > 0) ? ("?" + string.Join("&", list)) : ""), forceLoad: false, replace: true);
	}

	private async Task Load(bool append)
	{
		loading = true;
		failed = false;
		SharedDeckPageDto sharedDeckPageDto = await Builder.GetShowcaseAsync(hero, aspect, sort, query, saved, append ? (decks?.Count ?? 0) : 0);
		loading = false;
		if (sharedDeckPageDto == null)
		{
			failed = true;
			return;
		}
		decks = ((append && decks != null) ? decks.Concat(sharedDeckPageDto.Decks).ToList() : sharedDeckPageDto.Decks);
		hasMore = sharedDeckPageDto.HasMore;
		if (!append)
		{
			heroes = sharedDeckPageDto.Heroes;
		}
	}

	private async Task Reload()
	{
		WriteQuery();
		await Load(append: false);
	}

	private Task ShowMore()
	{
		return Load(append: true);
	}

	private Task SetHero(string? name)
	{
		hero = name;
		return Reload();
	}

	private void HeroTyped(ChangeEventArgs e)
	{
		heroSearch = e.Value?.ToString() ?? "";
		active = 0;
	}

	private async Task HeroKey(KeyboardEventArgs e)
	{
		List<SharedDeckHeroDto> suggestions = Suggestions;
		switch (e.Key)
		{
		case "ArrowDown":
			if (suggestions.Count > 0)
			{
				active = (active + 1) % suggestions.Count;
			}
			break;
		case "ArrowUp":
			if (suggestions.Count > 0)
			{
				active = (active - 1 + suggestions.Count) % suggestions.Count;
			}
			break;
		case "Enter":
			if (suggestions.Count > 0)
			{
				await PickHero(suggestions[Math.Clamp(active, 0, suggestions.Count - 1)].Name);
			}
			break;
		case "Escape":
			heroSearch = "";
			active = 0;
			break;
		}
	}

	private Task PickHero(string name)
	{
		heroSearch = "";
		active = 0;
		return SetHero(name);
	}

	private Task SetAspect(string? key)
	{
		aspect = key;
		return Reload();
	}

	private Task SetSort(ChangeEventArgs e)
	{
		string v = e.Value?.ToString();
		sort = ((v != null && Sorts.Any(((string Key, string Label) s) => s.Key == v)) ? v : "popular");
		return Reload();
	}

	private Task Search()
	{
		return Reload();
	}

	private Task ToggleSaved()
	{
		saved = !saved;
		hero = null;
		return Reload();
	}

	private Task ClearFilters()
	{
		hero = null;
		aspect = null;
		query = "";
		return Reload();
	}

	private static string AspectKey(string? aspect)
	{
		string k = new string((aspect ?? "").Where(char.IsLetter).ToArray()).ToLowerInvariant();
		if (!Aspects.Any(((string Key, string Label) a) => a.Key == k))
		{
			return "basic";
		}
		return k;
	}
}
