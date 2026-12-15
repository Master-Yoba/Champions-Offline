using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Pages;

[AllowAnonymous]
[Route("/d/{Code}")]
[Route("/decks/view/{Id:guid}")]
[Route("/admin/deck/{Id:guid}")]
public class SharedDeck : ComponentBase, IHandleEvent
{
	private record FanCard(string Url, int K);

	private SharedDeckDto? deck;

	private bool loading = true;

	private bool copying;

	private bool saving;

	private bool reacting;

	private bool editingNotes;

	private const int MaxKeyCards = 5;

	private SharedDeckPanel? panel;

	private bool skipRender;

	private const string PrivateChoice = "Private";

	private const string LinkChoice = "Link";

	private const string ListedChoice = "Listed";

	private static readonly (string Value, string Label)[] VisibilityChoices = new (string, string)[3]
	{
		("Private", "Only me"),
		("Link", "Anyone with the link"),
		("Listed", "Everyone")
	};

	private bool showPreview;

	[Parameter]
	public string Code { get; set; } = "";

	[Parameter]
	public Guid? Id { get; set; }

	private int GamesPlayed
	{
		get
		{
			if (deck != null)
			{
				return deck.Record.Wins + deck.Record.Losses;
			}
			return 0;
		}
	}

	private string CurrentVisibility
	{
		get
		{
			if (deck != null && !deck.IsPrivate)
			{
				if (!deck.IsListed)
				{
					return "Link";
				}
				return "Listed";
			}
			return "Private";
		}
	}

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private NavigationManager Nav { get; set; }

	[Inject]
	private IToastService Toast { get; set; }

	[Inject]
	private IDeckBuilderApiService Builder { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(2, deck?.Name ?? "Shared deck");
			renderTreeBuilder.AddMarkupContent(3, " · Marvel Champions");
		}));
		__builder.CloseComponent();
		if (loading)
		{
			__builder.AddMarkupContent(4, "<div class=\"page\"><div class=\"page__inner\"><p class=\"t-small t-ink-3\">Loading…</p></div></div>");
		}
		else if (deck == null)
		{
			__builder.OpenElement(5, "div");
			__builder.AddAttribute(6, "class", "page");
			__builder.OpenElement(7, "div");
			__builder.AddAttribute(8, "class", "page__inner");
			__builder.AddMarkupContent(9, "<div class=\"page__head\"><div class=\"page__eyebrow\">Shared deck</div>\n          <h1 class=\"page__title\">This link doesn't lead anywhere</h1>\n          <p class=\"page__sub\">\n            The deck may have been unshared or deleted. If someone sent you this, ask them for\n            a fresh link.\n          </p></div>\n        ");
			__builder.OpenComponent<Button>(10);
			__builder.AddComponentParameter(11, "Href", "/decks/shared");
			__builder.AddAttribute(12, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(13, "Browse shared decks");
			}));
			__builder.CloseComponent();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		else
		{
			List<FanCard> list = Fan();
			__builder.OpenElement(14, "div");
			__builder.AddAttribute(15, "class", "sd " + AspectClass(deck.Aspect));
			__builder.OpenElement(16, "nav");
			__builder.AddAttribute(17, "class", "sd__crumbs");
			__builder.AddAttribute(18, "aria-label", "Breadcrumb");
			if (deck.IsOwner)
			{
				__builder.OpenElement(19, "span");
				__builder.AddMarkupContent(20, "<a href=\"/decks\">Your decks</a> / ");
				__builder.AddContent(21, deck.HeroName);
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(22, "span");
				__builder.AddMarkupContent(23, "<a href=\"/decks/shared\">Shared decks</a> / ");
				__builder.AddContent(24, deck.HeroName);
				__builder.CloseElement();
			}
			__builder.AddMarkupContent(25, "<a href=\"/decks\">Build your own deck</a>");
			__builder.CloseElement();
			if (deck.IsPrivate && !deck.IsOwner)
			{
				__builder.AddMarkupContent(26, "<p class=\"t-small t-ink-3 sd__adminnote\">Private deck: not shared by its owner. You can see it as an admin.</p>");
			}
			__builder.OpenElement(27, "header");
			__builder.AddAttribute(28, "class", "sd__head");
			__builder.OpenElement(29, "div");
			__builder.AddAttribute(30, "class", "sd__fan");
			foreach (FanCard item3 in list)
			{
				__builder.OpenElement(31, "div");
				__builder.AddAttribute(32, "class", "sd__fancard " + ((item3.K == 0) ? "is-center" : "") + " " + ((Math.Abs(item3.K) == 3) ? "is-outer" : ""));
				__builder.AddAttribute(33, "style", "--k:" + item3.K + "; --k2:" + item3.K * item3.K + "; z-index:" + (10 - Math.Abs(item3.K)));
				__builder.SetKey($"{item3.K}:{item3.Url}");
				__builder.OpenElement(34, "img");
				__builder.AddAttribute(35, "src", item3.Url);
				__builder.AddAttribute(36, "alt", (item3.K == 0) ? deck.HeroName : "");
				__builder.AddAttribute(37, "aria-hidden", (item3.K == 0) ? null : "true");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(38, "\n\n        ");
			__builder.OpenElement(39, "div");
			__builder.AddAttribute(40, "class", "sd__tagline");
			__builder.OpenElement(41, "span");
			__builder.AddAttribute(42, "class", "sd__heroname");
			__builder.AddContent(43, deck.HeroName);
			__builder.CloseElement();
			__builder.AddMarkupContent(44, "\n          ");
			__builder.OpenElement(45, "span");
			__builder.AddAttribute(46, "class", "sd__aspect");
			__builder.AddContent(47, deck.Aspect);
			__builder.CloseElement();
			if (!deck.IsLegal)
			{
				__builder.AddMarkupContent(48, "<span class=\"sd__flag\">incomplete</span>");
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(49, "\n        ");
			__builder.OpenElement(50, "h1");
			__builder.AddAttribute(51, "class", "sd__title");
			__builder.AddContent(52, deck.Name);
			__builder.CloseElement();
			__builder.AddMarkupContent(53, "\n        ");
			__builder.OpenElement(54, "p");
			__builder.AddAttribute(55, "class", "sd__byline");
			__builder.AddMarkupContent(56, "\n          Built by\n");
			if (!string.IsNullOrEmpty(deck.OwnerSlug))
			{
				__builder.OpenElement(57, "a");
				__builder.AddAttribute(58, "class", "sd__owner-link");
				__builder.AddAttribute(59, "href", "/u/" + deck.OwnerSlug);
				__builder.OpenElement(60, "strong");
				__builder.AddContent(61, deck.OwnerName);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(62, "strong");
				__builder.AddContent(63, deck.OwnerName);
				__builder.CloseElement();
			}
			__builder.AddMarkupContent(64, "          · updated ");
			__builder.AddContent(65, deck.ModifiedAt.ToLocalTime().ToString("MMM d, yyyy"));
			__builder.AddMarkupContent(66, "\n          · ");
			__builder.AddContent(67, deck.CountedCards);
			__builder.AddMarkupContent(68, " cards\n");
			double? num = AverageCost();
			if (num.HasValue)
			{
				double valueOrDefault = num.GetValueOrDefault();
				__builder.OpenElement(69, "span");
				__builder.AddMarkupContent(70, "· average cost ");
				__builder.AddContent(71, valueOrDefault.ToString("0.0"));
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(72, "\n\n      ");
			__builder.OpenElement(73, "div");
			__builder.AddAttribute(74, "class", "sd__bar");
			__builder.OpenElement(75, "div");
			__builder.AddAttribute(76, "class", "sd__barin");
			if (deck.IsLegal && (!deck.IsPrivate || deck.IsOwner))
			{
				__builder.OpenComponent<Button>(77);
				__builder.AddComponentParameter(78, "Weight", "primary");
				__builder.AddComponentParameter(79, "Size", "lg");
				__builder.AddComponentParameter(80, "Href", RuntimeHelpers.TypeCheck($"/test?deck={deck.DeckRef}"));
				__builder.AddAttribute(81, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(82, "Play this deck");
				}));
				__builder.CloseComponent();
			}
			if (deck.IsOwner)
			{
				__builder.OpenComponent<Button>(83);
				__builder.AddComponentParameter(84, "Size", "lg");
				Guid? deckId = deck.DeckId;
				string value;
				if (deckId.HasValue)
				{
					Guid valueOrDefault2 = deckId.GetValueOrDefault();
					value = $"/decks/edit/{valueOrDefault2}";
				}
				else
				{
					value = "/decks";
				}
				__builder.AddComponentParameter(85, "Href", RuntimeHelpers.TypeCheck(value));
				__builder.AddAttribute(86, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(87, "Edit in the builder");
				}));
				__builder.CloseComponent();
			}
			else
			{
				__builder.OpenComponent<Button>(88);
				__builder.AddComponentParameter(89, "Size", "lg");
				__builder.AddComponentParameter(90, "Disabled", RuntimeHelpers.TypeCheck(copying));
				__builder.AddComponentParameter(91, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Copy)));
				__builder.AddAttribute(92, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(93, copying ? "Copying…" : "Copy to my decks");
				}));
				__builder.CloseComponent();
			}
			if (!deck.IsPrivate)
			{
				__builder.OpenComponent<Button>(94);
				__builder.AddComponentParameter(95, "Size", "lg");
				__builder.AddComponentParameter(96, "Class", RuntimeHelpers.TypeCheck("sd__react " + (deck.ViewerLiked ? "is-liked" : "")));
				__builder.AddComponentParameter(97, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)ToggleLike)));
				__builder.AddComponentParameter(98, "aria-pressed", deck.ViewerLiked ? "true" : "false");
				__builder.AddAttribute(99, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.OpenElement(100, "svg");
					renderTreeBuilder.AddAttribute(101, "width", "16");
					renderTreeBuilder.AddAttribute(102, "height", "16");
					renderTreeBuilder.AddAttribute(103, "viewBox", "0 0 24 24");
					renderTreeBuilder.AddAttribute(104, "fill", deck.ViewerLiked ? "currentColor" : "none");
					renderTreeBuilder.AddAttribute(105, "stroke", "currentColor");
					renderTreeBuilder.AddAttribute(106, "stroke-width", "2");
					renderTreeBuilder.AddAttribute(107, "stroke-linecap", "round");
					renderTreeBuilder.AddAttribute(108, "stroke-linejoin", "round");
					renderTreeBuilder.AddAttribute(109, "aria-hidden", "true");
					renderTreeBuilder.AddMarkupContent(110, "<path d=\"M20.8 4.6a5.5 5.5 0 0 0-7.8 0L12 5.7l-1-1.1a5.5 5.5 0 0 0-7.8 7.8l1 1.1L12 21l7.8-7.5 1-1.1a5.5 5.5 0 0 0 0-7.8z\"></path>");
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.AddMarkupContent(111, "\n              ");
					renderTreeBuilder.AddContent(112, deck.ViewerLiked ? "Liked" : "Like");
					if (deck.LikeCount > 0)
					{
						renderTreeBuilder.OpenElement(113, "span");
						renderTreeBuilder.AddAttribute(114, "class", "sd__reactn");
						renderTreeBuilder.AddContent(115, deck.LikeCount);
						renderTreeBuilder.CloseElement();
					}
				}));
				__builder.CloseComponent();
				__builder.AddMarkupContent(116, "\n            ");
				__builder.OpenComponent<Button>(117);
				__builder.AddComponentParameter(118, "Size", "lg");
				__builder.AddComponentParameter(119, "Class", RuntimeHelpers.TypeCheck("sd__react " + (deck.ViewerSaved ? "is-saved" : "")));
				__builder.AddComponentParameter(120, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)ToggleSave)));
				__builder.AddComponentParameter(121, "aria-pressed", deck.ViewerSaved ? "true" : "false");
				__builder.AddAttribute(122, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.OpenElement(123, "svg");
					renderTreeBuilder.AddAttribute(124, "width", "16");
					renderTreeBuilder.AddAttribute(125, "height", "16");
					renderTreeBuilder.AddAttribute(126, "viewBox", "0 0 24 24");
					renderTreeBuilder.AddAttribute(127, "fill", deck.ViewerSaved ? "currentColor" : "none");
					renderTreeBuilder.AddAttribute(128, "stroke", "currentColor");
					renderTreeBuilder.AddAttribute(129, "stroke-width", "2");
					renderTreeBuilder.AddAttribute(130, "stroke-linecap", "round");
					renderTreeBuilder.AddAttribute(131, "stroke-linejoin", "round");
					renderTreeBuilder.AddAttribute(132, "aria-hidden", "true");
					renderTreeBuilder.AddMarkupContent(133, "<path d=\"M19 21l-7-5-7 5V5a2 2 0 0 1 2-2h10a2 2 0 0 1 2 2z\"></path>");
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.AddMarkupContent(134, "\n              ");
					renderTreeBuilder.AddContent(135, deck.ViewerSaved ? "Saved" : "Save");
				}));
				__builder.CloseComponent();
			}
			if (!deck.IsPrivate)
			{
				__builder.OpenComponent<Button>(136);
				__builder.AddComponentParameter(137, "Weight", "quiet");
				__builder.AddComponentParameter(138, "Size", "lg");
				__builder.AddComponentParameter(139, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)CopyLink)));
				__builder.AddAttribute(140, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(141, "Copy link");
				}));
				__builder.CloseComponent();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(142, "\n\n      ");
			__builder.OpenElement(143, "main");
			__builder.AddAttribute(144, "class", "sd__body");
			__builder.OpenElement(145, "div");
			__builder.AddAttribute(146, "class", "sd__main");
			if (deck.IsOwner && deck.DeckId.HasValue)
			{
				__builder.OpenElement(147, "section");
				__builder.AddAttribute(148, "class", "sd__owner");
				__builder.OpenElement(149, "div");
				__builder.AddAttribute(150, "class", "sd__vis");
				__builder.AddAttribute(151, "role", "radiogroup");
				__builder.AddAttribute(152, "aria-label", "Who can see this deck");
				(string, string)[] visibilityChoices = VisibilityChoices;
				for (int num2 = 0; num2 < visibilityChoices.Length; num2++)
				{
					(string, string) tuple = visibilityChoices[num2];
					string value2 = tuple.Item1;
					string label = tuple.Item2;
					bool flag = CurrentVisibility == value2;
					__builder.OpenComponent<Button>(153);
					__builder.AddComponentParameter(154, "Size", "sm");
					__builder.AddComponentParameter(155, "Weight", RuntimeHelpers.TypeCheck(flag ? "primary" : "normal"));
					__builder.AddComponentParameter(156, "Disabled", RuntimeHelpers.TypeCheck(saving));
					__builder.AddComponentParameter(157, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => SetVisibility(value2))));
					__builder.AddAttribute(158, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(159, label);
					}));
					__builder.CloseComponent();
				}
				if (!deck.IsPrivate)
				{
					__builder.OpenComponent<Button>(160);
					__builder.AddComponentParameter(161, "Size", "sm");
					__builder.AddComponentParameter(162, "Weight", "quiet");
					__builder.AddComponentParameter(163, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)CopyLink)));
					__builder.AddAttribute(164, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(165, "Copy link");
					}));
					__builder.CloseComponent();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(166, "\n              ");
				__builder.OpenElement(167, "p");
				__builder.AddAttribute(168, "class", "sd__ownerhint");
				if (deck.IsPrivate)
				{
					__builder.AddContent(169, "Only you can open this page.");
				}
				else if (deck.IsListed)
				{
					__builder.AddContent(170, "Listed on the shared decks page with your name, for anyone to find.");
				}
				else if (deck.ShowsOwnerName)
				{
					__builder.AddMarkupContent(171, "Anyone with the link can open it, and it shows your name.\n                  ");
					__builder.OpenElement(172, "button");
					__builder.AddAttribute(173, "type", "button");
					__builder.AddAttribute(174, "class", "sd__inline");
					__builder.AddAttribute(175, "disabled", saving);
					__builder.AddAttribute(176, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SetVisibility("Link", false)));
					__builder.AddContent(177, "Hide my name");
					__builder.CloseElement();
				}
				else
				{
					__builder.AddMarkupContent(178, "Anyone with the link can open it, without your name.\n                  ");
					__builder.OpenElement(179, "button");
					__builder.AddAttribute(180, "type", "button");
					__builder.AddAttribute(181, "class", "sd__inline");
					__builder.AddAttribute(182, "disabled", saving);
					__builder.AddAttribute(183, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SetVisibility("Link", true)));
					__builder.AddContent(184, "Show my name");
					__builder.CloseElement();
				}
				__builder.CloseElement();
				if (!deck.IsPrivate)
				{
					__builder.OpenElement(185, "p");
					__builder.AddAttribute(186, "class", "sd__ownerhint");
					__builder.AddMarkupContent(187, "\n                  Star up to 5 key cards in the list. They lead the hand at the top of this page\n                  and on the shared decks page. ");
					__builder.AddContent(188, deck.KeyCardIds.Count);
					__builder.AddMarkupContent(189, " of 5 starred.\n                ");
					__builder.CloseElement();
				}
				if (showPreview && !deck.IsPrivate && !string.IsNullOrEmpty(deck.ShareCode))
				{
					__builder.OpenElement(190, "figure");
					__builder.AddAttribute(191, "class", "sd__preview");
					__builder.OpenElement(192, "img");
					__builder.AddAttribute(193, "src", "/d/" + deck.ShareCode + "/preview.jpg");
					__builder.AddAttribute(194, "alt", "The picture Discord shows for this deck's link");
					__builder.AddAttribute(195, "loading", "lazy");
					__builder.CloseElement();
					__builder.AddMarkupContent(196, "\n                  ");
					__builder.AddMarkupContent(197, "<figcaption class=\"t-tiny t-ink-3\">The link is copied. Pasted into Discord, it shows this picture.</figcaption>");
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			if (editingNotes)
			{
				__builder.OpenElement(198, "section");
				__builder.AddAttribute(199, "class", "sd__notes");
				__builder.AddMarkupContent(200, "<h2 class=\"sd__label\">Notes</h2>\n              ");
				__builder.OpenComponent<DeckNotesEditor>(201);
				__builder.AddComponentParameter(202, "Notes", RuntimeHelpers.TypeCheck(deck.Notes));
				__builder.AddComponentParameter(203, "Saving", RuntimeHelpers.TypeCheck(saving));
				__builder.AddComponentParameter(204, "OnSave", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)SaveNotes)));
				__builder.AddComponentParameter(205, "OnCancel", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
				{
					editingNotes = false;
				})));
				__builder.CloseComponent();
				__builder.CloseElement();
			}
			else if (!string.IsNullOrWhiteSpace(deck.Notes))
			{
				__builder.OpenElement(206, "section");
				__builder.AddAttribute(207, "class", "sd__notes");
				__builder.OpenElement(208, "h2");
				__builder.AddAttribute(209, "class", "sd__label");
				__builder.AddContent(210, (deck.OwnerName == "Anonymous") ? "Notes" : ("Notes from " + deck.OwnerName));
				__builder.CloseElement();
				__builder.AddMarkupContent(211, "\n              ");
				__builder.OpenComponent<DeckNotesView>(212);
				__builder.AddComponentParameter(213, "Text", RuntimeHelpers.TypeCheck(deck.Notes));
				__builder.CloseComponent();
				if (deck.IsOwner)
				{
					__builder.OpenComponent<Button>(214);
					__builder.AddComponentParameter(215, "Weight", "quiet");
					__builder.AddComponentParameter(216, "Size", "sm");
					__builder.AddComponentParameter(217, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)StartNotes)));
					__builder.AddAttribute(218, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(219, "Edit notes");
					}));
					__builder.CloseComponent();
				}
				__builder.CloseElement();
			}
			else if (deck.IsOwner && !deck.IsPrivate)
			{
				__builder.OpenElement(220, "section");
				__builder.AddAttribute(221, "class", "sd__notes sd__notes--empty");
				__builder.AddMarkupContent(222, "<h2 class=\"sd__label\">Notes</h2>\n              ");
				__builder.AddMarkupContent(223, "<p class=\"sd__ownerhint\">\n                Say how the deck plays: what to mulligan for, which villains it handles, what\n                you'd swap for Expert. Notes show here and in the Discord preview.\n              </p>\n              ");
				__builder.OpenComponent<Button>(224);
				__builder.AddComponentParameter(225, "Size", "sm");
				__builder.AddComponentParameter(226, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)StartNotes)));
				__builder.AddAttribute(227, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(228, "Write notes");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
			}
			__builder.OpenElement(229, "div");
			__builder.AddAttribute(230, "class", "sd__stats");
			__builder.OpenElement(231, "section");
			__builder.AddAttribute(232, "class", "sd__panel");
			__builder.AddMarkupContent(233, "<h2 class=\"sd__label\">Record on this site</h2>");
			if (GamesPlayed == 0)
			{
				__builder.AddMarkupContent(234, "<p class=\"sd__panelnote\">\n                No finished games with this deck yet. Every game anyone plays with it here\n                counts toward this record.\n              </p>");
			}
			else
			{
				foreach (DeckRecordText.Part item4 in DeckRecordText.Parts(deck.Record.StandardWins, deck.Record.StandardLosses, deck.Record.ExpertWins, deck.Record.ExpertLosses))
				{
					__builder.OpenElement(235, "div");
					__builder.AddAttribute(236, "class", "sd__record");
					__builder.AddAttribute(237, "title", item4.Title);
					__builder.OpenElement(238, "span");
					__builder.AddAttribute(239, "class", "sd__recordwl");
					__builder.AddContent(240, item4.Score);
					__builder.CloseElement();
					__builder.AddMarkupContent(241, "\n                  ");
					__builder.OpenElement(242, "span");
					__builder.AddAttribute(243, "class", "sd__panelnote");
					__builder.AddContent(244, "on ");
					__builder.AddContent(245, item4.Difficulty);
					__builder.AddContent(246, ", in ");
					__builder.AddContent(247, item4.Games);
					__builder.AddContent(248, " ");
					__builder.AddContent(249, (item4.Games == 1) ? "game" : "games");
					__builder.CloseElement();
					__builder.CloseElement();
				}
				if (deck.Record.ByVillain.Count > 0)
				{
					__builder.OpenElement(250, "ul");
					__builder.AddAttribute(251, "class", "sd__villains");
					foreach (DeckVillainRecordDto item5 in deck.Record.ByVillain)
					{
						int num3 = item5.Wins + item5.Losses;
						int num4 = ((num3 != 0) ? ((int)Math.Round((double)item5.Wins * 100.0 / (double)num3)) : 0);
						List<DeckRecordText.Part> list2 = DeckRecordText.Parts(item5.StandardWins, item5.StandardLosses, item5.ExpertWins, item5.ExpertLosses);
						__builder.OpenElement(252, "li");
						__builder.AddAttribute(253, "class", "sd__villain");
						__builder.AddAttribute(254, "title", "Against " + item5.VillainName + ": " + string.Join(", ", list2.Select((DeckRecordText.Part p) => p.Title)));
						__builder.OpenElement(255, "span");
						__builder.AddAttribute(256, "class", "sd__vname");
						__builder.AddContent(257, item5.VillainName);
						__builder.CloseElement();
						__builder.AddMarkupContent(258, "\n                      ");
						__builder.OpenElement(259, "span");
						__builder.AddAttribute(260, "class", "sd__vbar");
						__builder.OpenElement(261, "i");
						__builder.AddAttribute(262, "style", "width:" + num4 + "%");
						__builder.CloseElement();
						__builder.CloseElement();
						__builder.AddMarkupContent(263, "\n                      ");
						__builder.OpenElement(264, "span");
						__builder.AddAttribute(265, "class", "sd__vwl");
						foreach (DeckRecordText.Part item6 in list2)
						{
							__builder.OpenElement(266, "span");
							__builder.AddAttribute(267, "class", "sd__vpart");
							__builder.AddContent(268, item6);
							__builder.CloseElement();
						}
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(269, "\n\n          ");
			__builder.OpenElement(270, "section");
			__builder.AddAttribute(271, "class", "sd__panel");
			__builder.AddMarkupContent(272, "<h2 class=\"sd__label\">Cost curve</h2>\n            ");
			__builder.OpenElement(273, "div");
			__builder.AddAttribute(274, "class", "sd__bars");
			foreach (var item7 in Curve())
			{
				string item = item7.Label;
				int item2 = item7.Count;
				int num5 = ((MaxCurve() != 0) ? ((int)Math.Round((double)item2 * 100.0 / (double)MaxCurve())) : 0);
				__builder.OpenElement(275, "div");
				__builder.AddAttribute(276, "class", "sd__bar1");
				__builder.AddAttribute(277, "title", item2 + " at cost " + item);
				__builder.OpenElement(278, "span");
				__builder.AddAttribute(279, "class", "sd__barn");
				__builder.AddContent(280, (item2 > 0) ? item2.ToString() : "");
				__builder.CloseElement();
				__builder.AddMarkupContent(281, "\n                  ");
				__builder.OpenElement(282, "div");
				__builder.AddAttribute(283, "class", "sd__barfill");
				__builder.AddAttribute(284, "style", "height:" + num5 + "%");
				__builder.CloseElement();
				__builder.AddMarkupContent(285, "\n                  ");
				__builder.OpenElement(286, "span");
				__builder.AddAttribute(287, "class", "sd__barlabel");
				__builder.AddContent(288, item);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(289, "\n            ");
			__builder.OpenElement(290, "ul");
			__builder.AddAttribute(291, "class", "sd__reslist");
			foreach (var (text, num6) in Resources())
			{
				__builder.OpenElement(292, "li");
				__builder.AddAttribute(293, "class", "sd__resrow");
				__builder.OpenComponent<Glyph>(294);
				__builder.AddComponentParameter(295, "Name", RuntimeHelpers.TypeCheck(ResGlyph(text)));
				__builder.AddComponentParameter(296, "Size", RuntimeHelpers.TypeCheck(14));
				__builder.AddComponentParameter(297, "Class", RuntimeHelpers.TypeCheck("sd__resicon is-" + text.ToLowerInvariant()));
				__builder.CloseComponent();
				__builder.AddMarkupContent(298, "\n                  ");
				__builder.OpenElement(299, "span");
				__builder.AddAttribute(300, "class", "sd__reslabel");
				__builder.AddContent(301, text);
				__builder.CloseElement();
				__builder.AddMarkupContent(302, "\n                  ");
				__builder.OpenElement(303, "span");
				__builder.AddAttribute(304, "class", "sd__resn");
				__builder.AddContent(305, num6);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			if (deck.Changes.Count > 0)
			{
				__builder.OpenElement(306, "section");
				__builder.AddAttribute(307, "class", "sd__panel");
				__builder.AddMarkupContent(308, "<h2 class=\"sd__label\">Changes</h2>\n              ");
				__builder.OpenElement(309, "ul");
				__builder.AddAttribute(310, "class", "sd__changes");
				foreach (DeckChangeDto change in deck.Changes)
				{
					__builder.OpenElement(311, "li");
					__builder.OpenElement(312, "div");
					__builder.AddAttribute(313, "class", "sd__changedate");
					__builder.AddContent(314, change.At.ToLocalTime().ToString("MMM d, yyyy"));
					__builder.CloseElement();
					__builder.AddMarkupContent(315, "\n                    ");
					__builder.OpenElement(316, "div");
					__builder.AddAttribute(317, "class", "sd__changelines");
					foreach (DeckChangeLineDto line in change.Lines)
					{
						__builder.OpenElement(318, "span");
						__builder.AddAttribute(319, "class", (line.Delta > 0) ? "is-add" : "is-cut");
						__builder.AddContent(320, (line.Delta > 0) ? "+" : "−");
						__builder.AddContent(321, Math.Abs(line.Delta));
						__builder.AddContent(322, " ");
						__builder.AddContent(323, line.Name);
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (deck.CopyCount > 0 || deck.CopiedFrom != null)
			{
				__builder.OpenElement(324, "section");
				__builder.AddAttribute(325, "class", "sd__panel sd__origin");
				if (deck.CopyCount > 0)
				{
					__builder.OpenElement(326, "p");
					__builder.AddContent(327, "Copied ");
					__builder.AddContent(328, deck.CopyCount);
					__builder.AddContent(329, " ");
					__builder.AddContent(330, (deck.CopyCount == 1) ? "time" : "times");
					__builder.AddContent(331, " into other players' decks.");
					__builder.CloseElement();
				}
				SharedDeckOriginDto copiedFrom = deck.CopiedFrom;
				if (copiedFrom != null)
				{
					__builder.OpenElement(332, "p");
					__builder.AddContent(333, "Started as a copy of ");
					__builder.OpenElement(334, "a");
					__builder.AddAttribute(335, "href", "/d/" + copiedFrom.ShareCode);
					__builder.AddContent(336, copiedFrom.Name);
					__builder.CloseElement();
					__builder.AddContent(337, " by ");
					__builder.AddContent(338, copiedFrom.OwnerName);
					__builder.AddContent(339, ".");
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(340, "\n\n          ");
			__builder.OpenElement(341, "div");
			__builder.AddAttribute(342, "class", "sd__lists");
			if (IdentityFaces().Count > 0)
			{
				__builder.OpenElement(343, "section");
				__builder.AddAttribute(344, "class", "sd__group");
				__builder.AddMarkupContent(345, "<h2 class=\"sd__h2\">Identity\n                  <span class=\"sd__h2note\">not counted in the deck</span></h2>\n                ");
				__builder.OpenElement(346, "ul");
				__builder.AddAttribute(347, "class", "sd__rows");
				foreach (var item8 in IdentityFaces().Select((IdentityFaceDto f, int item3) => (f: f, i: item3)))
				{
					var (identityFaceDto, i) = item8;
					__builder.OpenElement(348, "li");
					__builder.AddAttribute(349, "class", "sd__li");
					__builder.SetKey($"id:{i}:{identityFaceDto.ImageUrl}");
					__builder.OpenElement(350, "button");
					__builder.AddAttribute(351, "type", "button");
					__builder.AddAttribute(352, "class", "sd__row");
					__builder.AddAttribute(353, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						ShowFace(i);
					}));
					__builder.AddAttribute(354, "onfocus", EventCallback.Factory.Create<FocusEventArgs>(this, () =>
					{
						ShowFace(i);
					}));
					__builder.AddAttribute(355, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						ZoomFace(i);
					}));
					__builder.AddAttribute(356, "aria-label", string.IsNullOrEmpty(identityFaceDto.Kind) ? identityFaceDto.Name : (identityFaceDto.Kind + ": " + identityFaceDto.Name));
					if (!string.IsNullOrEmpty(identityFaceDto.ImageUrl))
					{
						__builder.OpenElement(357, "img");
						__builder.AddAttribute(358, "class", "sd__rart");
						__builder.AddAttribute(359, "src", identityFaceDto.ImageUrl);
						__builder.AddAttribute(360, "alt");
						__builder.AddAttribute(361, "aria-hidden", "true");
						__builder.AddAttribute(362, "loading", "lazy");
						__builder.CloseElement();
					}
					__builder.OpenElement(363, "span");
					__builder.AddAttribute(364, "class", "sd__rn");
					__builder.AddContent(365, identityFaceDto.Name);
					__builder.CloseElement();
					if (!string.IsNullOrEmpty(identityFaceDto.Kind))
					{
						__builder.OpenElement(366, "span");
						__builder.AddAttribute(367, "class", "sd__rq");
						__builder.AddContent(368, identityFaceDto.Kind);
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (deck.SignatureCards.Count > 0)
			{
				__builder.OpenElement(369, "section");
				__builder.AddAttribute(370, "class", "sd__group");
				__builder.OpenElement(371, "h2");
				__builder.AddAttribute(372, "class", "sd__h2");
				__builder.AddContent(373, deck.HeroName);
				__builder.AddMarkupContent(374, " kit\n                  ");
				__builder.OpenElement(375, "span");
				__builder.AddAttribute(376, "class", "sd__h2count");
				__builder.AddContent(377, deck.SignatureCards.Sum((SharedDeckCardDto c) => c.Quantity));
				__builder.CloseElement();
				__builder.AddMarkupContent(378, "\n                  ");
				__builder.AddMarkupContent(379, "<span class=\"sd__h2note\">comes with the hero</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(380, "\n                ");
				__builder.AddContent(381, RenderRows((from c in deck.SignatureCards
					orderby c.Cost, c.Name
					select c).ToList()));
				__builder.CloseElement();
			}
			foreach (IGrouping<string, SharedDeckCardDto> item9 in from c in deck.Cards
				group c by c.Type into g
				orderby TypeRank(g.Key)
				select g)
			{
				__builder.OpenElement(382, "section");
				__builder.AddAttribute(383, "class", "sd__group");
				__builder.OpenElement(384, "h2");
				__builder.AddAttribute(385, "class", "sd__h2");
				__builder.AddContent(386, TypeLabel(item9.Key));
				__builder.AddMarkupContent(387, "\n                  ");
				__builder.OpenElement(388, "span");
				__builder.AddAttribute(389, "class", "sd__h2count");
				__builder.AddContent(390, item9.Sum((SharedDeckCardDto c) => c.Quantity));
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(391, "\n                ");
				__builder.AddContent(392, RenderRows((from c in item9
					orderby c.Cost, c.Name
					select c).ToList()));
				__builder.CloseElement();
			}
			__builder.CloseElement();
			if (deck.MoreFromHero.Count > 0)
			{
				__builder.OpenElement(393, "section");
				__builder.AddAttribute(394, "class", "sd__more");
				__builder.OpenElement(395, "div");
				__builder.AddAttribute(396, "class", "sd__morehead");
				__builder.OpenElement(397, "h2");
				__builder.AddAttribute(398, "class", "sd__moretitle");
				__builder.AddContent(399, "More ");
				__builder.AddContent(400, deck.HeroName);
				__builder.AddContent(401, " decks");
				__builder.CloseElement();
				__builder.AddMarkupContent(402, "\n                ");
				__builder.OpenElement(403, "a");
				__builder.AddAttribute(404, "href", "/decks/shared?hero=" + Uri.EscapeDataString(deck.HeroName));
				__builder.AddContent(405, "See all");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(406, "\n              ");
				__builder.OpenElement(407, "div");
				__builder.AddAttribute(408, "class", "sd__moregrid");
				foreach (SharedDeckSummaryDto item10 in deck.MoreFromHero)
				{
					string value3 = item10.FanImageUrls.FirstOrDefault() ?? item10.HeroImageUrl;
					int num7 = item10.Wins + item10.Losses;
					__builder.OpenElement(409, "a");
					__builder.AddAttribute(410, "class", "sd__moretile " + AspectClass(item10.Aspect));
					__builder.AddAttribute(411, "href", "/d/" + item10.ShareCode);
					__builder.SetKey(item10.ShareCode);
					if (!string.IsNullOrEmpty(value3))
					{
						__builder.OpenElement(412, "img");
						__builder.AddAttribute(413, "src", value3);
						__builder.AddAttribute(414, "alt");
						__builder.AddAttribute(415, "aria-hidden", "true");
						__builder.AddAttribute(416, "loading", "lazy");
						__builder.CloseElement();
					}
					__builder.AddMarkupContent(417, "<i class=\"sd__morebar\"></i>\n                    ");
					__builder.OpenElement(418, "span");
					__builder.AddAttribute(419, "class", "sd__moretext");
					__builder.OpenElement(420, "span");
					__builder.AddAttribute(421, "class", "sd__morename");
					__builder.AddContent(422, item10.Name);
					__builder.CloseElement();
					__builder.AddMarkupContent(423, "\n                      ");
					__builder.OpenElement(424, "span");
					__builder.AddAttribute(425, "class", "sd__moremeta");
					__builder.AddContent(426, item10.Aspect);
					__builder.AddMarkupContent(427, " · by ");
					__builder.AddContent(428, item10.OwnerName);
					__builder.AddMarkupContent(429, " · ");
					__builder.AddContent(430, item10.LikeCount);
					__builder.AddContent(431, " ");
					__builder.AddContent(432, (item10.LikeCount == 1) ? "like" : "likes");
					__builder.AddContent(433, (num7 > 0) ? (" · " + DeckRecordText.Line(item10.StandardWins, item10.StandardLosses, item10.ExpertWins, item10.ExpertLosses)) : "");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(434, "\n\n        ");
			__builder.OpenComponent<SharedDeckPanel>(435);
			__builder.AddComponentParameter(436, "Deck", RuntimeHelpers.TypeCheck(deck));
			__builder.AddComponentReferenceCapture(437, (object __value) =>
			{
				panel = (SharedDeckPanel)__value;
			});
			__builder.CloseComponent();
			__builder.CloseElement();
			__builder.AddMarkupContent(438, "\n\n\n      ");
			__builder.AddMarkupContent(439, "<p class=\"sd__foot t-tiny t-ink-3\">\n        Built in the Marvel Champions deck builder. <a href=\"/decks\">Build your own</a>\n        or <a href=\"/decks/shared\">browse shared decks</a>.\n      </p>");
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(440, "<style>\n    /* The aspect is this page's one accent, set once and referenced throughout, so a Justice\n       deck and an Aggression deck are recognisably different pages. */\n    .sd { --sd-accent: var(--aspect-basic); }\n    .sd.is-aggression { --sd-accent: var(--aspect-aggression); }\n    .sd.is-justice    { --sd-accent: var(--aspect-justice); }\n    .sd.is-leadership { --sd-accent: var(--aspect-leadership); }\n    .sd.is-protection { --sd-accent: var(--aspect-protection); }\n    .sd.is-pool       { --sd-accent: var(--accent); }\n\n    /* One pool of the aspect's colour behind the hand, falling off into the table. */\n    .sd {\n        background:\n            radial-gradient(900px 520px at 50% 0%,\n                color-mix(in srgb, var(--sd-accent) 18%, transparent), transparent 70%),\n            var(--surface-table);\n        min-height: 100%;\n        /* The hand's outer cards bleed past a phone's edges on purpose; clip, not scroll. */\n        overflow-x: clip;\n    }\n\n    .sd__crumbs {\n        max-width: 1280px; margin: 0 auto;\n        padding: var(--s-4) var(--s-6) 0;\n        display: flex; justify-content: space-between; gap: var(--s-4); flex-wrap: wrap;\n        font-size: var(--fs-body); color: var(--ink-3);\n    }\n    .sd__crumbs a { color: var(--ink-2); text-decoration: none; }\n    .sd__crumbs a:hover { color: var(--ink-1); }\n    .sd__crumbs > a { color: var(--hero-ink); font-weight: var(--wt-label); }\n    .sd__adminnote { max-width: 1280px; margin: var(--s-2) auto 0; padding: 0 var(--s-6); }\n\n    /* -------------------------------------------------------------- the hand -- */\n    .sd__head {\n        max-width: 1280px; margin: 0 auto;\n        padding: var(--s-2) var(--s-6) var(--s-6);\n        text-align: center;\n        --fan-w: 170px;      /* one card */\n        --fan-step: 12%;     /* horizontal spread per slot */\n        --fan-drop: 8px;     /* how far each slot falls, by the square of its distance */\n        --fan-tilt: 8deg;\n    }\n    /* Tall enough for the outer cards' rotated corners: the title sits under the hand,\n       never behind it. */\n    .sd__fan { position: relative; height: 372px; max-width: 980px; margin: 0 auto; }\n    .sd__fancard {\n        position: absolute;\n        left: calc(50% + var(--k) * var(--fan-step));\n        top: calc(var(--k2) * var(--fan-drop) + 20px);\n        width: var(--fan-w); margin-left: calc(var(--fan-w) / -2);\n        transition: transform .2s ease;\n    }\n    .sd__fancard.is-center { top: 0; }\n    .sd__fancard:hover { transform: translateY(-14px); }\n    .sd__fancard img {\n        width: 100%; display: block;\n        border-radius: var(--r-card);\n        aspect-ratio: 710 / 1030; object-fit: cover;\n        transform: rotate(calc(var(--k) * var(--fan-tilt)));\n        box-shadow: var(--e-lift);\n        background: var(--surface-inset);\n    }\n    @media (max-width: 760px) {\n        .sd__head { --fan-w: 120px; --fan-step: 19%; --fan-drop: 7px; --fan-tilt: 9deg; }\n        .sd__fan { height: 244px; }\n        .sd__fancard.is-outer { display: none; }\n    }\n    @media (max-width: 420px) {\n        .sd__head { --fan-w: 104px; --fan-step: 21%; }\n        .sd__fan { height: 218px; }\n    }\n\n    .sd__tagline, .sd__title { position: relative; z-index: 11; }\n    .sd__title:focus { outline: none; }\n    .sd__tagline {\n        display: inline-flex; align-items: center; gap: var(--s-3);\n        margin-top: var(--s-2);\n    }\n    .sd__heroname {\n        font-size: var(--fs-lead); font-weight: var(--wt-label);\n        letter-spacing: var(--track-caps); text-transform: uppercase;\n        color: var(--ink-1);\n    }\n    .sd__aspect {\n        padding: 4px 10px; border-radius: var(--r-chip);\n        background: color-mix(in srgb, var(--sd-accent) 16%, transparent);\n        color: var(--sd-accent);\n        font-size: var(--fs-small); font-weight: var(--wt-strong);\n        letter-spacing: var(--track-caps); text-transform: uppercase;\n    }\n    .sd__flag {\n        font-size: var(--fs-tiny); text-transform: uppercase;\n        letter-spacing: var(--track-label); color: var(--crisis);\n        border: 1px solid var(--crisis); padding: 2px 6px;\n    }\n    .sd__title {\n        margin: var(--s-3) 0 0;\n        font-family: var(--font-display); font-weight: var(--wt-max);\n        font-size: clamp(40px, 8vw, 96px); line-height: .9;\n        letter-spacing: .01em; text-transform: uppercase;\n        color: var(--ink-1); overflow-wrap: anywhere;\n    }\n    .sd__byline { margin: var(--s-4) 0 0; font-size: var(--fs-lead); color: var(--ink-3); }\n    .sd__byline strong { color: var(--ink-1); font-weight: var(--wt-label); }\n\n    /* ---------------------------------------------------------- action bar -- */\n    .sd__bar {\n        position: sticky; top: 0; z-index: 5;\n        background: var(--scrim); backdrop-filter: blur(8px);\n        border-top: 1px solid var(--line-1); border-bottom: 1px solid var(--line-1);\n    }\n    .sd__barin {\n        max-width: 1280px; margin: 0 auto; padding: var(--s-3) var(--s-6);\n        display: flex; justify-content: center; gap: var(--s-2); flex-wrap: wrap;\n    }\n    .sd__react svg { flex: none; }\n    /* Set here, not as the svg's fill attribute: a site-wide rule forces svg fill to none,\n       and it outranks a presentation attribute. */\n    .sd__react.is-liked svg, .sd__react.is-saved svg, .sd__star.is-on svg { fill: currentColor; }\n    .sd__react.is-liked { color: var(--danger-ink); border-color: var(--danger); }\n    .sd__react.is-saved { color: var(--hero-ink); border-color: var(--hero); }\n    .sd__reactn { font-weight: var(--wt-strong); color: var(--ink-2); font-variant-numeric: tabular-nums; }\n\n    /* ------------------------------------------------------- list beside panel -- */\n    .sd__body {\n        max-width: 1280px; margin: 0 auto;\n        padding: var(--s-6) var(--s-6) var(--s-4);\n        display: grid; gap: var(--s-6);\n        grid-template-columns: minmax(0, 1fr);\n    }\n    @media (min-width: 980px) {\n        /* Fixed panel width, because the card in it is a fixed size: letting it flex made the\n           preview resize as the list beside it changed length. */\n        .sd__body { grid-template-columns: minmax(0, 1fr) 340px; align-items: start; }\n        /* The panel sticks only as far as this column runs. On a short screen with nothing\n           under the list, the column ended before the panel could, so the preview slid up under\n           the action bar right as you reached the last cards. Room enough to keep it whole. */\n        .sd__main:not(:has(.sd__more)) { padding-bottom: max(0px, calc(1060px - 100vh)); }\n    }\n    .sd__main { min-width: 0; }\n\n    .sd__label {\n        margin: 0 0 var(--s-2);\n        font-size: var(--fs-small); font-weight: var(--wt-strong);\n        letter-spacing: var(--track-label); text-transform: uppercase; color: var(--ink-3);\n    }\n\n    .sd__owner, .sd__notes, .sd__panel {\n        background: var(--surface-raised); border: 1px solid var(--line-1);\n        padding: var(--s-4) var(--s-5);\n    }\n    .sd__owner, .sd__notes { margin-bottom: var(--s-5); }\n    .sd__owner { border-left: 3px solid var(--hero); display: grid; gap: var(--s-2); }\n    .sd__vis { display: flex; flex-wrap: wrap; gap: var(--s-2); align-items: center; }\n    .sd__inline { background: none; border: 0; padding: 0; margin-left: var(--s-1); font: inherit; color: var(--ink-1); text-decoration: underline; cursor: pointer; }\n    .sd__inline:disabled { opacity: .5; cursor: default; }\n    .sd__preview { margin: 0; display: grid; gap: var(--s-1); max-width: 420px; }\n    .sd__preview img { width: 100%; height: auto; border-radius: 6px; border: 1px solid var(--line-2); }\n    .sd__ownerhint { margin: 0; font-size: var(--fs-body); color: var(--ink-3); line-height: var(--lh-prose); }\n\n    .sd__notes--empty { border-style: dashed; background: transparent; display: grid; gap: var(--s-2); justify-items: start; }\n\n    /* Columns rather than a grid: groups are different lengths, and columns let a short one\n       sit under a tall one instead of every row being as tall as its tallest member. */\n    .sd__lists { column-width: 320px; column-gap: var(--s-5); }\n    .sd__group { break-inside: avoid; margin-bottom: var(--s-5); }\n\n    .sd__h2 {\n        display: flex; align-items: baseline; gap: var(--s-2);\n        margin: 0 0 var(--s-2);\n        font-size: var(--fs-small); font-weight: var(--wt-strong);\n        letter-spacing: var(--track-label); text-transform: uppercase; color: var(--ink-2);\n    }\n    .sd__h2count { font-size: var(--fs-body); color: var(--sd-accent); letter-spacing: 0; font-variant-numeric: tabular-nums; }\n    .sd__h2note {\n        font-weight: var(--wt-body); text-transform: none; letter-spacing: 0;\n        font-size: var(--fs-small); color: var(--ink-3);\n    }\n\n    /* The art strip: the card's art bleeding in from the right behind the name, so the\n       list reads like the deck rather than like a spreadsheet of it. */\n    .sd__rows { list-style: none; margin: 0; padding: 0; }\n    .sd__li { display: flex; gap: var(--s-1); margin-bottom: 6px; }\n    .sd__row {\n        position: relative; overflow: hidden; flex: 1; min-width: 0;\n        height: 46px; display: flex; align-items: center; gap: var(--s-3);\n        padding: 0 var(--s-2) 0 7px;\n        background: var(--g-3b); border: 1px solid var(--line-1);\n        color: var(--ink-1); font: inherit; text-align: left; cursor: default;\n        transition: transform .12s ease, border-color .12s ease;\n    }\n    .sd__row:hover, .sd__row:focus-visible {\n        border-color: var(--sd-accent); transform: translateX(3px); outline: none;\n    }\n    .sd__row.is-key { box-shadow: inset 3px 0 0 var(--hero); }\n    .sd__rart {\n        position: absolute; right: 0; top: 0; width: 62%; height: 100%;\n        object-fit: cover; object-position: 50% 22%;\n        -webkit-mask-image: linear-gradient(90deg, transparent, #000 60%);\n        mask-image: linear-gradient(90deg, transparent, #000 60%);\n        opacity: .8; pointer-events: none;\n    }\n    .sd__rc {\n        position: relative; flex: none;\n        width: 28px; height: 28px; border-radius: 50%;\n        display: flex; align-items: center; justify-content: center;\n        background: var(--surface-void); border: 2px solid var(--aspect-basic);\n        font-weight: var(--wt-strong); font-size: var(--fs-body);\n        color: var(--ink-1); font-variant-numeric: tabular-nums;\n    }\n    .sd__rc.is-aggression { border-color: var(--aspect-aggression); }\n    .sd__rc.is-justice    { border-color: var(--aspect-justice); }\n    .sd__rc.is-leadership { border-color: var(--aspect-leadership); }\n    .sd__rc.is-protection { border-color: var(--aspect-protection); }\n    .sd__rc.is-pool       { border-color: var(--accent); }\n    /* A hero's own cards are not an aspect, so they take the quietest ring there is. */\n    .sd__rc.is-hero       { border-color: var(--ink-3); }\n\n    /* The scrim shadow keeps the name readable where it runs onto the art, in either theme:\n       dark ink on a pale halo on paper, pale ink on a dark one on the table. */\n    .sd__rn {\n        position: relative; flex: 1; min-width: 0;\n        overflow: hidden; text-overflow: ellipsis; white-space: nowrap;\n        font-size: var(--fs-lead); font-weight: var(--wt-label);\n        text-shadow: 0 0 6px var(--scrim), 0 0 2px var(--scrim);\n    }\n    .sd__ru { color: var(--crisis); font-style: normal; font-size: var(--fs-tiny); margin-left: 2px; }\n    .sd__rp {\n        position: relative; display: flex; gap: 3px; flex: none;\n        padding: 4px 5px; border-radius: var(--r-chip); background: var(--scrim-soft);\n    }\n    .sd__rp:empty { display: none; }\n    .sd__pip { width: 7px; height: 7px; border-radius: 50%; display: block; }\n    .sd__pip.is-physical { background: var(--res-physical); }\n    .sd__pip.is-mental   { background: var(--res-mental); }\n    .sd__pip.is-energy   { background: var(--res-energy); }\n    .sd__pip.is-wild     { background: var(--res-wild); }\n    .sd__rq {\n        position: relative; flex: none;\n        font-weight: var(--wt-strong); font-size: var(--fs-small);\n        font-variant-numeric: tabular-nums;\n        background: var(--scrim); padding: 3px 7px; color: var(--ink-1);\n    }\n\n    .sd__star {\n        flex: none; width: 36px;\n        display: flex; align-items: center; justify-content: center;\n        background: transparent; border: 1px solid var(--line-1);\n        color: var(--ink-3); cursor: pointer;\n    }\n    .sd__star:hover { color: var(--ink-1); border-color: var(--line-3); }\n    .sd__star.is-on { color: var(--hero); border-color: var(--hero); }\n    .sd__star:disabled { cursor: progress; }\n\n    /* ------------------------------------------------------------------- panel -- */\n    /* The shell's main element is overflow-y:auto for the board's sake, which makes it the scroll\n       container every sticky element here measures against. On a page like this one it never\n       scrolls (the window does), so nothing stuck: the preview and the action bar rode off the\n       top with everything else. Visible here, and the window is what they stick to. */\n    .app__main:has(.sd) { overflow: visible; }\n\n    /* Sticky so the card stays put while the list scrolls past it. Offset clears the\n       action bar, which is sticky too. */\n    .sd__aside { position: sticky; top: 84px; display: grid; gap: var(--s-3); }\n    /* On a phone a tapped row opens the card over the page instead (.sd__zoom). */\n    @media (max-width: 979px) { .sd__aside { display: none; } }\n\n    .sd__stats {\n        display: grid; gap: var(--s-4); align-items: start;\n        grid-template-columns: repeat(auto-fit, minmax(250px, 1fr));\n        margin-bottom: var(--s-5);\n    }\n    /* Big enough to READ: 470px tall puts the card at ~324px wide, still downscaling the\n       710x1030 source and so still crisp. */\n    .sd__preview { display: flex; justify-content: center; }\n    /* Capped by the window so a short laptop screen still shows the whole card under the bar. */\n    .sd__preview .card { --card-h: min(470px, calc(100vh - 150px)); }\n    /* A scheme is landscape, so ITS width is the --card-h: sized separately or it would run\n       out of the column. */\n    .sd__preview .card--wide { --card-h: 324px; }\n\n    /* One row of quiet chips under the card. Named rather than numbered, because \"Mr. Knight\"\n       tells you what you are about to see and \"2\" does not. */\n    .sd__faces { display: flex; flex-wrap: wrap; gap: 4px; justify-content: center; }\n    .sd__face {\n        background: transparent; border: 1px solid var(--line-2); color: var(--ink-3);\n        font: inherit; font-size: var(--fs-small); line-height: 1; cursor: pointer;\n        padding: 5px 8px;\n    }\n    .sd__face:hover { color: var(--ink-1); border-color: var(--line-3); }\n    .sd__face--back { color: var(--ink-2); border-style: dashed; }\n    .sd__face.is-on { color: var(--ink-1); border-color: var(--sd-accent); }\n\n    .sd__panel { padding: var(--s-4); }\n    .sd__panelnote { margin: 0; font-size: var(--fs-body); color: var(--ink-3); line-height: var(--lh-prose); }\n\n    .sd__record { display: flex; align-items: baseline; gap: var(--s-3); }\n    .sd__recordwl {\n        font-family: var(--font-display); font-weight: var(--wt-max);\n        font-size: 44px; line-height: 1; color: var(--ink-1);\n    }\n    .sd__villains { list-style: none; margin: var(--s-3) 0 0; padding: 0; display: grid; gap: var(--s-2); }\n    .sd__villain { display: grid; grid-template-columns: 96px 1fr auto; align-items: center; gap: var(--s-2); font-size: var(--fs-body); }\n    .sd__vname { color: var(--ink-2); overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }\n    .sd__vbar { height: 7px; background: var(--surface-inset); border-radius: 4px; overflow: hidden; }\n    .sd__vbar i { display: block; height: 100%; background: var(--ok); }\n    .sd__vwl { display: grid; justify-items: end; font-weight: var(--wt-label); color: var(--ink-2); font-variant-numeric: tabular-nums; }\n    .sd__vpart { white-space: nowrap; }\n\n    .sd__bars { display: flex; align-items: flex-end; gap: 6px; height: 88px; }\n    .sd__bar1 {\n        flex: 1; height: 100%;\n        display: flex; flex-direction: column; justify-content: flex-end; align-items: center; gap: 3px;\n    }\n    .sd__barfill { width: 100%; background: var(--sd-accent); min-height: 2px; border-radius: 3px 3px 1px 1px; }\n    .sd__barn, .sd__barlabel { font-size: var(--fs-small); font-variant-numeric: tabular-nums; }\n    .sd__barn { color: var(--ink-1); font-weight: var(--wt-strong); }\n    .sd__barlabel { color: var(--ink-3); }\n\n    .sd__reslist {\n        list-style: none; margin: var(--s-4) 0 0; padding: 0;\n        display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: var(--s-2) var(--s-4);\n    }\n    .sd__resrow { display: flex; align-items: center; gap: var(--s-2); font-size: var(--fs-body); }\n    .sd__resicon.is-physical { color: var(--res-physical); }\n    .sd__resicon.is-mental   { color: var(--res-mental); }\n    .sd__resicon.is-energy   { color: var(--res-energy); }\n    .sd__resicon.is-wild     { color: var(--res-wild); }\n    .sd__reslabel { color: var(--ink-2); }\n    .sd__resn { margin-left: auto; font-weight: var(--wt-strong); color: var(--ink-1); font-variant-numeric: tabular-nums; }\n\n    .sd__origin { display: grid; gap: var(--s-2); }\n    .sd__origin p { margin: 0; font-size: var(--fs-body); color: var(--ink-3); }\n    .sd__origin a { color: var(--hero-ink); }\n\n    .sd__zoom { display: none; }\n    @media (max-width: 979px) {\n        .sd__zoom {\n            position: fixed; inset: 0; z-index: 50;\n            display: flex; flex-direction: column; align-items: center; justify-content: center;\n            gap: var(--s-3); padding: var(--s-4);\n            background: var(--scrim);\n        }\n        .sd__zoom .card { --card-h: min(70dvh, 480px); }\n        .sd__zoom .card--wide { --card-h: min(88vw, 480px); }\n    }\n\n    .sd__owner-link { color: inherit; text-decoration: none; }\n    .sd__owner-link:hover strong { text-decoration: underline; text-underline-offset: 3px; }\n\n    .sd__changes { list-style: none; margin: 0; padding: 0; display: grid; gap: var(--s-3); }\n    .sd__changedate { font-size: var(--fs-body); font-weight: var(--wt-label); color: var(--ink-1); }\n    .sd__changelines { display: flex; flex-wrap: wrap; gap: 2px var(--s-3); margin-top: 2px; font-size: var(--fs-body); }\n    .sd__changelines .is-add { color: var(--ok-ink); }\n    .sd__changelines .is-cut { color: var(--danger-ink); }\n\n    /* --------------------------------------------------- more for this hero -- */\n    .sd__more {\n        margin-top: var(--s-6); padding-top: var(--s-5);\n        border-top: 1px solid var(--line-1);\n    }\n    .sd__morehead { display: flex; justify-content: space-between; align-items: baseline; gap: var(--s-3); flex-wrap: wrap; margin-bottom: var(--s-4); }\n    .sd__moretitle {\n        margin: 0; font-family: var(--font-display); font-weight: var(--wt-max);\n        font-size: var(--fs-h1); text-transform: uppercase; letter-spacing: .01em; color: var(--ink-1);\n    }\n    .sd__morehead a { color: var(--hero-ink); font-weight: var(--wt-label); text-decoration: none; }\n    .sd__moregrid { display: grid; grid-template-columns: repeat(auto-fit, minmax(280px, 1fr)); gap: var(--s-3); }\n    .sd__moretile {\n        --tile: var(--aspect-basic);\n        position: relative; overflow: hidden;\n        display: flex; align-items: center; gap: var(--s-3);\n        height: 76px; padding: 0 var(--s-4);\n        text-decoration: none; color: inherit;\n        background: var(--g-3b); border: 1px solid var(--line-1);\n        transition: transform .12s ease, border-color .12s ease;\n    }\n    .sd__moretile:hover, .sd__moretile:focus-visible { border-color: var(--tile); transform: translateX(3px); outline: none; }\n    .sd__moretile.is-aggression { --tile: var(--aspect-aggression); }\n    .sd__moretile.is-justice    { --tile: var(--aspect-justice); }\n    .sd__moretile.is-leadership { --tile: var(--aspect-leadership); }\n    .sd__moretile.is-protection { --tile: var(--aspect-protection); }\n    .sd__moretile.is-pool       { --tile: var(--accent); }\n    .sd__moretile img {\n        position: absolute; right: 0; top: 0; width: 55%; height: 100%;\n        object-fit: cover; object-position: 50% 22%;\n        -webkit-mask-image: linear-gradient(90deg, transparent, #000 60%);\n        mask-image: linear-gradient(90deg, transparent, #000 60%);\n        opacity: .75; pointer-events: none;\n    }\n    .sd__morebar { position: relative; flex: none; width: 4px; height: 44px; border-radius: 2px; background: var(--tile); }\n    .sd__moretext { position: relative; display: grid; gap: 2px; min-width: 0; }\n    .sd__morename {\n        font-size: var(--fs-lead); font-weight: var(--wt-strong); color: var(--ink-1);\n        overflow: hidden; text-overflow: ellipsis; white-space: nowrap;\n        text-shadow: 0 0 6px var(--scrim), 0 0 2px var(--scrim);\n    }\n    .sd__moremeta {\n        font-size: var(--fs-body); color: var(--ink-2);\n        overflow: hidden; text-overflow: ellipsis; white-space: nowrap;\n        text-shadow: 0 0 6px var(--scrim);\n    }\n\n    .sd__foot { text-align: center; padding: var(--s-4) var(--s-4) var(--s-7); }\n    .sd__foot a { color: var(--hero-ink); }\n\n    @media (max-width: 640px) {\n        /* Two rows of buttons is too much screen to pin on a phone. */\n        .sd__bar { position: static; }\n        .sd__crumbs, .sd__head, .sd__barin, .sd__body { padding-left: var(--s-4); padding-right: var(--s-4); }\n        .sd__adminnote { padding: 0 var(--s-4); }\n        .sd__byline { font-size: var(--fs-body); }\n        .sd__lists { column-width: auto; column-count: 1; }\n    }\n</style>");
	}

	protected override async Task OnParametersSetAsync()
	{
		loading = true;
		editingNotes = false;
		Guid? id = Id;
		SharedDeckDto sharedDeckDto;
		if (id.HasValue)
		{
			Guid valueOrDefault = id.GetValueOrDefault();
			sharedDeckDto = await Builder.GetAdminDeckAsync(valueOrDefault);
		}
		else
		{
			sharedDeckDto = await Builder.GetSharedAsync(Code);
		}
		deck = sharedDeckDto;
		loading = false;
	}

	private void Show(SharedDeckCardDto card)
	{
		skipRender = true;
		panel?.Show(card);
	}

	private void Zoom(SharedDeckCardDto card)
	{
		skipRender = true;
		panel?.Zoom(card);
	}

	private List<IdentityFaceDto> IdentityFaces()
	{
		if (deck != null)
		{
			if (deck.Faces.Count <= 0)
			{
				if (!string.IsNullOrEmpty(deck.HeroImageUrl))
				{
					return new List<IdentityFaceDto>
					{
						new IdentityFaceDto
						{
							Name = deck.HeroName,
							ImageUrl = deck.HeroImageUrl,
							Kind = "Hero"
						}
					};
				}
				return new List<IdentityFaceDto>();
			}
			return deck.Faces;
		}
		return new List<IdentityFaceDto>();
	}

	private void ShowFace(int face)
	{
		skipRender = true;
		panel?.ShowIdentityFace(face, zoom: false);
	}

	private void ZoomFace(int face)
	{
		skipRender = true;
		panel?.ShowIdentityFace(face, zoom: true);
	}

	async Task IHandleEvent.HandleEventAsync(EventCallbackWorkItem callback, object? arg)
	{
		Task task = callback.InvokeAsync(arg);
		bool flag = skipRender;
		skipRender = false;
		if (flag)
		{
			await task;
			return;
		}
		if (!task.IsCompleted)
		{
			StateHasChanged();
		}
		await task;
		StateHasChanged();
	}

	private List<FanCard> Fan()
	{
		if (deck == null)
		{
			return new List<FanCard>();
		}
		List<SharedDeckCardDto> source = (from c in AllCards()
			where !string.IsNullOrEmpty(c.ImageUrl) && c.ImageUrl != deck.HeroImageUrl
			select c).ToList();
		List<string> list = new List<string>();
		foreach (string id in deck.KeyCardIds)
		{
			SharedDeckCardDto sharedDeckCardDto = source.FirstOrDefault((SharedDeckCardDto c) => c.Id == id);
			if (sharedDeckCardDto != null && !list.Contains(sharedDeckCardDto.ImageUrl))
			{
				list.Add(sharedDeckCardDto.ImageUrl);
			}
		}
		foreach (SharedDeckCardDto item in from c in source
			where c.Type != "Resource" && !CardShape.IsWide(c.Type)
			orderby c.Cost descending, c.Name
			select c)
		{
			if (list.Count >= 6)
			{
				break;
			}
			if (!list.Contains(item.ImageUrl))
			{
				list.Add(item.ImageUrl);
			}
		}
		int[] array = new int[6] { 1, -1, 2, -2, 3, -3 };
		List<FanCard> list2 = new List<FanCard>();
		if (!string.IsNullOrEmpty(deck.HeroImageUrl))
		{
			list2.Add(new FanCard(deck.HeroImageUrl, 0));
		}
		for (int num = 0; num < list.Count && num < array.Length; num++)
		{
			list2.Add(new FanCard(list[num], array[num]));
		}
		return list2;
	}

	private RenderFragment RenderRows(List<SharedDeckCardDto> cards)
	{
		return (RenderTreeBuilder __builder2) =>
		{
			__builder2.OpenElement(441, "ul");
			__builder2.AddAttribute(442, "class", "sd__rows");
			foreach (SharedDeckCardDto card in cards)
			{
				bool flag = deck.KeyCardIds.Contains(card.Id);
				__builder2.OpenElement(443, "li");
				__builder2.AddAttribute(444, "class", "sd__li");
				__builder2.SetKey(card.Id);
				__builder2.OpenElement(445, "button");
				__builder2.AddAttribute(446, "type", "button");
				__builder2.AddAttribute(447, "class", "sd__row " + (flag ? "is-key" : ""));
				__builder2.AddAttribute(448, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					Show(card);
				}));
				__builder2.AddAttribute(449, "onfocus", EventCallback.Factory.Create<FocusEventArgs>(this, () =>
				{
					Show(card);
				}));
				__builder2.AddAttribute(450, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					Zoom(card);
				}));
				__builder2.AddAttribute(451, "aria-label", $"{card.Quantity} {card.Name}, cost {CostText(card)}");
				if (!string.IsNullOrEmpty(card.ImageUrl))
				{
					__builder2.OpenElement(452, "img");
					__builder2.AddAttribute(453, "class", "sd__rart");
					__builder2.AddAttribute(454, "src", card.ImageUrl);
					__builder2.AddAttribute(455, "alt");
					__builder2.AddAttribute(456, "aria-hidden", "true");
					__builder2.AddAttribute(457, "loading", "lazy");
					__builder2.CloseElement();
				}
				__builder2.OpenElement(458, "span");
				__builder2.AddAttribute(459, "class", "sd__rc " + AspectClass(card.Aspect));
				__builder2.AddAttribute(460, "title", card.Aspect);
				__builder2.AddContent(461, CostText(card));
				__builder2.CloseElement();
				__builder2.AddMarkupContent(462, "\n                        ");
				__builder2.OpenElement(463, "span");
				__builder2.AddAttribute(464, "class", "sd__rn");
				__builder2.AddContent(465, card.Name);
				if (card.IsUnique)
				{
					__builder2.AddMarkupContent(466, "<i class=\"sd__ru\" title=\"Unique\">&#9670;</i>");
				}
				__builder2.CloseElement();
				__builder2.AddMarkupContent(467, "\n                        ");
				__builder2.OpenElement(468, "span");
				__builder2.AddAttribute(469, "class", "sd__rp");
				foreach (string resource in card.Resources)
				{
					__builder2.OpenElement(470, "i");
					__builder2.AddAttribute(471, "class", "sd__pip is-" + resource.ToLowerInvariant());
					__builder2.AddAttribute(472, "title", resource);
					__builder2.CloseElement();
				}
				__builder2.CloseElement();
				__builder2.AddMarkupContent(473, "\n                        ");
				__builder2.OpenElement(474, "span");
				__builder2.AddAttribute(475, "class", "sd__rq");
				__builder2.AddMarkupContent(476, "×");
				__builder2.AddContent(477, card.Quantity);
				__builder2.CloseElement();
				__builder2.CloseElement();
				if (deck.IsOwner && !deck.IsPrivate)
				{
					__builder2.OpenElement(478, "button");
					__builder2.AddAttribute(479, "type", "button");
					__builder2.AddAttribute(480, "class", "sd__star " + (flag ? "is-on" : ""));
					__builder2.AddAttribute(481, "aria-pressed", flag ? "true" : "false");
					__builder2.AddAttribute(482, "aria-label", "Key card: " + card.Name);
					__builder2.AddAttribute(483, "title", flag ? "Unstar" : "Star as a key card");
					__builder2.AddAttribute(484, "disabled", saving);
					__builder2.AddAttribute(485, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ToggleKey(card)));
					__builder2.OpenElement(486, "svg");
					__builder2.AddAttribute(487, "width", "16");
					__builder2.AddAttribute(488, "height", "16");
					__builder2.AddAttribute(489, "viewBox", "0 0 24 24");
					__builder2.AddAttribute(490, "fill", flag ? "currentColor" : "none");
					__builder2.AddAttribute(491, "stroke", "currentColor");
					__builder2.AddAttribute(492, "stroke-width", "2");
					__builder2.AddAttribute(493, "stroke-linejoin", "round");
					__builder2.AddAttribute(494, "aria-hidden", "true");
					__builder2.AddMarkupContent(495, "<path d=\"M12 2.5l2.9 6 6.6.9-4.8 4.6 1.2 6.5L12 17.4l-5.9 3.1 1.2-6.5-4.8-4.6 6.6-.9z\"></path>");
					__builder2.CloseElement();
					__builder2.CloseElement();
				}
				__builder2.CloseElement();
			}
			__builder2.CloseElement();
		};
	}

	private static string CostText(SharedDeckCardDto card)
	{
		if (!(card.Type == "Resource"))
		{
			if (card.Cost >= 0)
			{
				return card.Cost.ToString();
			}
			return "X";
		}
		return "·";
	}

	private IEnumerable<SharedDeckCardDto> AllCards()
	{
		return (deck?.SignatureCards ?? new List<SharedDeckCardDto>()).Concat(deck?.Cards ?? new List<SharedDeckCardDto>());
	}

	private double? AverageCost()
	{
		List<SharedDeckCardDto> source = (from c in AllCards()
			where c.Type != "Resource" && c.Cost >= 0
			select c).ToList();
		int num = source.Sum((SharedDeckCardDto c) => c.Quantity);
		if (num != 0)
		{
			return (double)source.Sum((SharedDeckCardDto c) => c.Cost * c.Quantity) / (double)num;
		}
		return null;
	}

	private List<(string Label, int Count)> Curve()
	{
		string[] source = new string[7] { "0", "1", "2", "3", "4", "5", "6+" };
		Dictionary<string, int> counts = source.ToDictionary((string b) => b, (string _) => 0);
		foreach (SharedDeckCardDto item in from c in AllCards()
			where c.Type != "Resource"
			select c)
		{
			string key = ((item.Cost >= 6) ? "6+" : Math.Max(0, item.Cost).ToString());
			if (counts.ContainsKey(key))
			{
				counts[key] += item.Quantity;
			}
		}
		return source.Select((string b) => (b: b, counts[b])).ToList();
	}

	private int MaxCurve()
	{
		return Curve().Max(((string Label, int Count) x) => x.Count);
	}

	private List<(string Symbol, int Count)> Resources()
	{
		string[] source = new string[4] { "Physical", "Mental", "Energy", "Wild" };
		Dictionary<string, int> counts = source.ToDictionary((string o) => o, (string _) => 0);
		foreach (SharedDeckCardDto item in AllCards())
		{
			foreach (string resource in item.Resources)
			{
				if (counts.ContainsKey(resource))
				{
					counts[resource] += item.Quantity;
				}
			}
		}
		return source.Select((string o) => (o: o, counts[o])).ToList();
	}

	private static string ResGlyph(string symbol)
	{
		return symbol switch
		{
			"Physical" => "res-physical",
			"Mental" => "res-mental",
			"Energy" => "res-energy",
			_ => "res-wild",
		};
	}

	private static int TypeRank(string type)
	{
		return type switch
		{
			"Ally" => 0,
			"Event" => 1,
			"Player Side Scheme" => 2,
			"Path" => -1,
			"Support" => 3,
			"Upgrade" => 4,
			"Resource" => 5,
			_ => 6,
		};
	}

	private static string TypeLabel(string type)
	{
		return type switch
		{
			"Ally" => "Allies",
			"Event" => "Events",
			"Support" => "Supports",
			"Upgrade" => "Upgrades",
			"Resource" => "Resources",
			"Player Side Scheme" => "Side schemes",
			_ => type,
		};
	}

	private static string AspectClass(string aspect)
	{
		return aspect?.ToLowerInvariant().Replace("'", "").Replace("’", "") switch
		{
			"aggression" => "is-aggression",
			"justice" => "is-justice",
			"leadership" => "is-leadership",
			"protection" => "is-protection",
			"pool" => "is-pool",
			"hero" => "is-hero",
			_ => "is-basic",
		};
	}

	private async Task Copy()
	{
		if (!copying && deck != null)
		{
			copying = true;
			SavedDraftDto savedDraftDto = await Builder.CopySharedAsync(deck.ShareCode);
			copying = false;
			if (savedDraftDto == null)
			{
				Toast.ShowError("Couldn't copy this deck. Sign in and try again.");
				return;
			}
			deck.CopyCount++;
			Toast.ShowSuccess("Copied \"" + savedDraftDto.Name + "\" to your decks.");
			Nav.NavigateTo("/decks");
		}
	}

	private async Task ToggleLike()
	{
		if (deck != null && !reacting)
		{
			reacting = true;
			DeckReactionResultDto deckReactionResultDto = await Builder.ToggleLikeAsync(deck.ShareCode);
			reacting = false;
			if (deckReactionResultDto == null)
			{
				Toast.ShowInfo("Sign in to like decks.");
				return;
			}
			deck.LikeCount = deckReactionResultDto.LikeCount;
			deck.ViewerLiked = deckReactionResultDto.Liked;
			deck.ViewerSaved = deckReactionResultDto.Saved;
		}
	}

	private async Task ToggleSave()
	{
		if (deck == null || reacting)
		{
			return;
		}
		reacting = true;
		DeckReactionResultDto deckReactionResultDto = await Builder.ToggleSaveAsync(deck.ShareCode);
		reacting = false;
		if (deckReactionResultDto == null)
		{
			Toast.ShowInfo("Sign in to save decks.");
			return;
		}
		deck.LikeCount = deckReactionResultDto.LikeCount;
		deck.ViewerLiked = deckReactionResultDto.Liked;
		deck.ViewerSaved = deckReactionResultDto.Saved;
		if (deckReactionResultDto.Saved)
		{
			Toast.ShowSuccess("Saved. Find it under Saved on the shared decks page.");
		}
	}

	private void StartNotes()
	{
		editingNotes = true;
	}

	private async Task SaveNotes(string notes)
	{
		if (deck != null && await SaveShowcase(notes, deck.KeyCardIds))
		{
			editingNotes = false;
		}
	}

	private async Task ToggleKey(SharedDeckCardDto card)
	{
		if (deck == null)
		{
			return;
		}
		List<string> list = deck.KeyCardIds.ToList();
		if (!list.Remove(card.Id))
		{
			if (list.Count >= 5)
			{
				Toast.ShowInfo($"{5} key cards at most. Unstar one first.");
				return;
			}
			list.Add(card.Id);
		}
		await SaveShowcase(deck.Notes, list);
	}

	private async Task<bool> SaveShowcase(string notes, List<string> keys)
	{
		if (deck == null || saving)
		{
			return false;
		}
		saving = true;
		SharedDeckDto sharedDeckDto = await Builder.UpdateShowcaseAsync(deck.ShareCode, new UpdateShowcaseRequest
		{
			Notes = notes,
			KeyCardIds = keys
		});
		saving = false;
		if (sharedDeckDto == null)
		{
			Toast.ShowError("Couldn't save that. Try again in a moment.");
			return false;
		}
		deck.IsListed = sharedDeckDto.IsListed;
		deck.Notes = sharedDeckDto.Notes;
		deck.KeyCardIds = sharedDeckDto.KeyCardIds;
		return true;
	}

	private async Task SetVisibility(string value, bool? showName = null)
	{
		Guid? guid = deck?.DeckId;
		if (!guid.HasValue)
		{
			return;
		}
		Guid valueOrDefault = guid.GetValueOrDefault();
		if (saving || (value == CurrentVisibility && !showName.HasValue))
		{
			return;
		}
		bool wasPrivate = deck.IsPrivate;
		saving = true;
		SharedDeckDto sharedDeckDto = await Builder.SetVisibilityAsync(valueOrDefault, new SetDeckVisibilityRequest
		{
			Visibility = value,
			ShowName = showName
		});
		saving = false;
		if (sharedDeckDto == null)
		{
			Toast.ShowError("Couldn't change who can see this deck. Try again in a moment.");
			return;
		}
		deck = sharedDeckDto;
		if (deck.IsPrivate)
		{
			showPreview = false;
			Toast.ShowInfo("Only you can open this deck now. The link stops working.");
		}
		else if (wasPrivate)
		{
			showPreview = true;
			await CopyLink();
		}
	}

	private async Task CopyLink()
	{
		SharedDeckDto sharedDeckDto = deck;
		string text;
		if (sharedDeckDto != null)
		{
			string shareCode = sharedDeckDto.ShareCode;
			if (shareCode != null && shareCode.Length > 0)
			{
				text = Nav.BaseUri + "d/" + deck.ShareCode;
				goto IL_005e;
			}
		}
		text = Nav.Uri;
		goto IL_005e;
		IL_005e:
		string text2 = text;
		try
		{
			await JS.InvokeVoidAsync("navigator.clipboard.writeText", text2);
			Toast.ShowSuccess("Link copied. Pasted into Discord, it shows the hero and your notes.");
		}
		catch (Exception)
		{
			Toast.ShowInfo("Copy the address bar to share this deck.");
		}
	}
}
