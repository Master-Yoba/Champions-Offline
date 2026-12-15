using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.Home.V2;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Pages;

[Authorize(Roles = "Admin")]
[Route("/admin/games")]
public class AdminGames : ComponentBase, IDisposable
{
	private class ActiveGameSummaryDto
	{
		public string GameId { get; set; } = "";

		public string HeroName { get; set; } = "";

		public string VillainName { get; set; } = "";

		public int Turn { get; set; }

		public string Phase { get; set; } = "";

		public string Status { get; set; } = "";

		public bool GameOver { get; set; }

		public string Difficulty { get; set; } = "Standard";

		public int PlayerCount { get; set; }

		public string Mode { get; set; } = "Solo";

		public string? UserId { get; set; }

		public string? Username { get; set; }

		public string? PlayerId { get; set; }

		public DateTime CreatedAt { get; set; }

		public DateTime LastActivityAt { get; set; }

		public int? Excitement { get; set; }

		public string? ExcitementWhy { get; set; }

		public string GameType { get; set; } = "Normal";

		public string? Source { get; set; }

		public bool IsCustom { get; set; }

		public string? CustomWhy { get; set; }

		public List<string> Modules { get; set; } = new List<string>();

		public List<string> Heroes { get; set; } = new List<string>();
	}

	private List<AnnouncementDto> currentAnnouncements = new List<AnnouncementDto>();

	private string broadcastMessage = "";

	private string broadcastLevel = "warning";

	private string broadcastPlacement = "bar";

	private string? previewFeature;

	private readonly HashSet<string> broadcastReleases = new HashSet<string> { ReleaseSpotlights.All[0].Key };

	private string broadcastAudience = "everyone";

	private string broadcastLinkUrl = "";

	private string broadcastLinkText = "";

	private int broadcastDuration;

	private bool broadcastBusy;

	private string? broadcastError;

	private List<ActiveGameSummaryDto> games = new List<ActiveGameSummaryDto>();

	private bool loading;

	private string? listError;

	private bool hideFinished = true;

	private bool autoRefresh = true;

	private DateTime? lastUpdated;

	private Timer? refreshTimer;

	private bool sortByExcitement;

	private string? difficultyFilter;

	private string? modeFilter;

	private bool? contentFilter;

	private string? typeFilter;

	private string search = "";

	private static readonly string[] GameTypes = new string[4] { "Normal", "Endeavor", "Campaign", "PvP" };

	private List<string> PickedReleases => ReleaseSpotlights.All.Select((ReleaseSpotlights.Spotlight s) => s.Key).Where(broadcastReleases.Contains).ToList();

	private List<ActiveGameSummaryDto> FilteredGames => (from g in (from g in games
			where !hideFinished || !g.GameOver
			where difficultyFilter == null || g.Difficulty == difficultyFilter
			where modeFilter == null || g.Mode == modeFilter
			where !contentFilter.HasValue || g.IsCustom == contentFilter
			where typeFilter == null || g.GameType == typeFilter
			select g).Where(Matches)
		orderby sortByExcitement && IsIdle(g), sortByExcitement ? (g.Excitement ?? (-1)) : 0 descending
		select g).ToList();

	private List<string> Difficulties => (from d in (from g in games
			select g.Difficulty into d
			where !string.IsNullOrWhiteSpace(d)
			select d).Distinct()
		orderby d
		select d).ToList();

	private List<string> Modes => (from m in (from g in games
			select g.Mode into m
			where !string.IsNullOrWhiteSpace(m)
			select m).Distinct()
		orderby m
		select m).ToList();

	private int LiveGames => games.Count((ActiveGameSummaryDto g) => !g.GameOver);

	private int FinishedInMemory => games.Count((ActiveGameSummaryDto g) => g.GameOver);

	private int ActiveLast10Min => games.Count((ActiveGameSummaryDto g) => !g.GameOver && DateTime.UtcNow - g.LastActivityAt <= TimeSpan.FromMinutes(10L));

	private int ActiveLastHour => games.Count((ActiveGameSummaryDto g) => !g.GameOver && DateTime.UtcNow - g.LastActivityAt <= TimeSpan.FromMinutes(60L));

	[Inject]
	private HttpClient Http { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(2, "Admin · Live Games");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\n\n");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "page");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "page__inner cyc admgames");
		__builder.OpenElement(8, "a");
		__builder.AddAttribute(9, "class", "cyc__back t-label");
		__builder.AddAttribute(10, "href", "/test");
		__builder.OpenComponent<Glyph>(11);
		__builder.AddComponentParameter(12, "Name", "chevron-right");
		__builder.AddComponentParameter(13, "Size", RuntimeHelpers.TypeCheck(14));
		__builder.AddComponentParameter(14, "Class", "cyc__backicon");
		__builder.CloseComponent();
		__builder.AddContent(15, " Back");
		__builder.CloseElement();
		__builder.AddMarkupContent(16, "\n\n    ");
		__builder.AddMarkupContent(17, "<header class=\"cyc__head\"><div><div class=\"page__eyebrow\">Admin</div>\n        <h1 class=\"page__title\">Live Games</h1>\n        <p class=\"page__sub\">\n          Every active game session on the server, sorted by most recent activity.\n          Spectate opens the game in a new tab in view-only mode.\n        </p></div></header>");
		if (!loading || games.Count > 0)
		{
			__builder.OpenElement(18, "section");
			__builder.AddAttribute(19, "class", "adm__section");
			__builder.OpenElement(20, "div");
			__builder.AddAttribute(21, "class", "admgames__verdict " + ((ActiveLast10Min == 0) ? "is-safe" : "is-busy"));
			if (ActiveLast10Min == 0)
			{
				__builder.AddMarkupContent(22, "<span class=\"admgames__dot\"></span>");
				__builder.AddMarkupContent(23, "<strong>Safe to restart</strong>\n            ");
				__builder.AddMarkupContent(24, "<span class=\"t-small\">— no player activity in the last 10 minutes</span>");
			}
			else
			{
				__builder.AddMarkupContent(25, "<span class=\"admgames__dot\"></span>");
				__builder.OpenElement(26, "strong");
				__builder.AddContent(27, ActiveLast10Min);
				__builder.AddContent(28, " ");
				__builder.AddContent(29, (ActiveLast10Min == 1) ? "game" : "games");
				__builder.AddContent(30, " in active play");
				__builder.CloseElement();
				__builder.AddMarkupContent(31, "\n            ");
				__builder.AddMarkupContent(32, "<span class=\"t-small\">— a restart now would interrupt someone mid-turn</span>");
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(33, "\n        ");
			__builder.OpenElement(34, "dl");
			__builder.AddAttribute(35, "class", "tally");
			__builder.OpenElement(36, "div");
			__builder.AddMarkupContent(37, "<dt>Live games</dt>");
			__builder.OpenElement(38, "dd");
			__builder.AddAttribute(39, "class", "t-num");
			__builder.AddContent(40, LiveGames);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(41, "\n          ");
			__builder.OpenElement(42, "div");
			__builder.AddMarkupContent(43, "<dt>Active last 10 min</dt>");
			__builder.OpenElement(44, "dd");
			__builder.AddAttribute(45, "class", "t-num");
			__builder.AddContent(46, ActiveLast10Min);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(47, "\n          ");
			__builder.OpenElement(48, "div");
			__builder.AddMarkupContent(49, "<dt>Active last hour</dt>");
			__builder.OpenElement(50, "dd");
			__builder.AddAttribute(51, "class", "t-num");
			__builder.AddContent(52, ActiveLastHour);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(53, "\n          ");
			__builder.OpenElement(54, "div");
			__builder.AddMarkupContent(55, "<dt>Finished in memory</dt>");
			__builder.OpenElement(56, "dd");
			__builder.AddAttribute(57, "class", "t-num");
			__builder.AddContent(58, FinishedInMemory);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.OpenElement(59, "section");
		__builder.AddAttribute(60, "class", "adm__section");
		__builder.OpenElement(61, "div");
		__builder.AddAttribute(62, "class", "row row--3 row--wrap adm__sechead");
		__builder.AddMarkupContent(63, "<h2 class=\"t-label t-label--lg\">Player notices</h2>");
		if (currentAnnouncements.Count > 0)
		{
			__builder.AddMarkupContent(64, "<span class=\"adm__tag adm__tag--ok\">Showing now</span>");
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(65, "\n      ");
		__builder.AddMarkupContent(66, "<p class=\"t-small t-ink-2 adm__prose\">\n        Three places, one notice each. The <b>top bar</b> runs across the whole site, games\n        in progress included: \"wrap up, restart in 10 minutes\". The <b>Play page card</b>\n        is a welcome or what's-new that a player reads once and dismisses. The <b>release\n        modal</b> opens over the Play page once per player with every release you tick, as\n        equal tiles (one release opens straight on its spotlight); Preview shows it to you\n        without posting. Notices are\n        stored, so they survive a deploy; each one shows until it expires or is cleared,\n        and everyone sees a new one within 30 seconds. \"First-time visitors\" is judged per\n        browser: a newcomer keeps seeing it for their first week until they dismiss it.\n      </p>");
		foreach (AnnouncementDto currentAnnouncement in currentAnnouncements)
		{
			string placement = currentAnnouncement.Placement;
			__builder.OpenElement(67, "div");
			__builder.AddAttribute(68, "class", "admgames__notice is-" + currentAnnouncement.Level);
			__builder.OpenElement(69, "span");
			__builder.AddAttribute(70, "class", "admgames__noticetext");
			__builder.OpenElement(71, "b");
			__builder.AddContent(72, PlacementName(currentAnnouncement.Placement));
			__builder.CloseElement();
			__builder.AddMarkupContent(73, "\n            ");
			__builder.AddContent(74, (currentAnnouncement.Audience == "new") ? " · first-time visitors" : "");
			__builder.AddMarkupContent(75, " ·\n            ");
			__builder.AddContent(76, currentAnnouncement.Message);
			if (!string.IsNullOrEmpty(currentAnnouncement.LinkUrl))
			{
				__builder.AddMarkupContent(77, " → ");
				__builder.AddContent(78, currentAnnouncement.LinkText ?? currentAnnouncement.LinkUrl);
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(79, "\n          ");
			__builder.OpenElement(80, "span");
			__builder.AddAttribute(81, "class", "t-small t-ink-3");
			__builder.AddMarkupContent(82, "\n            posted ");
			__builder.AddContent(83, Relative(currentAnnouncement.CreatedAt));
			DateTime? expiresAt = currentAnnouncement.ExpiresAt;
			if (expiresAt.HasValue)
			{
				DateTime valueOrDefault = expiresAt.GetValueOrDefault();
				__builder.AddMarkupContent(84, " · clears in ");
				__builder.AddContent(85, Until(valueOrDefault));
			}
			else
			{
				__builder.AddMarkupContent(86, " · stays until cleared");
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(87, "\n          ");
			__builder.OpenElement(88, "button");
			__builder.AddAttribute(89, "class", "btn btn--sm");
			__builder.AddAttribute(90, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ClearAnnouncement(placement)));
			__builder.AddAttribute(91, "disabled", broadcastBusy);
			__builder.AddContent(92, "Clear");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.OpenElement(93, "div");
		__builder.AddAttribute(94, "class", "admgames__compose");
		if (broadcastPlacement == "modal")
		{
			__builder.OpenElement(95, "span");
			__builder.AddAttribute(96, "class", "admgames__also admgames__grow");
			__builder.AddMarkupContent(97, "<span class=\"t-tiny t-ink-3\">Releases:</span>");
			foreach (ReleaseSpotlights.Spotlight item in ReleaseSpotlights.All)
			{
				string key = item.Key;
				__builder.OpenElement(98, "label");
				__builder.AddAttribute(99, "class", "t-small");
				__builder.OpenElement(100, "input");
				__builder.AddAttribute(101, "type", "checkbox");
				__builder.AddAttribute(102, "checked", broadcastReleases.Contains(key));
				__builder.AddAttribute(103, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
				{
					AdminGames adminGames = this;
					string key2 = key;
					object value = e.Value;
					adminGames.ToggleRelease(key2, value is bool && (bool)value);
				}));
				__builder.CloseElement();
				__builder.AddContent(104, " ");
				__builder.AddContent(105, item.Name);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(106, "\n          ");
			__builder.OpenElement(107, "button");
			__builder.AddAttribute(108, "class", "btn");
			__builder.AddAttribute(109, "disabled", PickedReleases.Count == 0);
			__builder.AddAttribute(110, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				previewFeature = PickedReleases[0];
			}));
			__builder.AddContent(111, "Preview");
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(112, "input");
			__builder.AddAttribute(113, "class", "field__input admgames__grow");
			__builder.AddAttribute(114, "type", "text");
			__builder.AddAttribute(115, "maxlength", "500");
			__builder.AddAttribute(116, "aria-label", "Notice text");
			__builder.AddAttribute(117, "placeholder", (broadcastPlacement == "card") ? "e.g. Welcome! New here? Start with a daily challenge. Questions and bugs go to the Discord." : "e.g. Pushing an update in 10 minutes — please finish your turn.");
			__builder.AddAttribute(118, "onkeydown", EventCallback.Factory.Create((object)this, (Func<KeyboardEventArgs, Task>)OnBroadcastKeyDown));
			__builder.AddAttribute(119, "value", BindConverter.FormatValue(broadcastMessage));
			__builder.AddAttribute(120, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				broadcastMessage = __value;
			}, broadcastMessage));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
		}
		__builder.OpenElement(121, "select");
		__builder.AddAttribute(122, "class", "field__input admgames__select");
		__builder.AddAttribute(123, "title", "Where it shows");
		__builder.AddAttribute(124, "value", BindConverter.FormatValue(broadcastPlacement));
		__builder.AddAttribute(125, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
		{
			broadcastPlacement = __value;
		}, broadcastPlacement));
		__builder.SetUpdatesAttributeName("value");
		__builder.OpenElement(126, "option");
		__builder.AddAttribute(127, "value", "bar");
		__builder.AddContent(128, "Top bar, every page");
		__builder.CloseElement();
		__builder.AddMarkupContent(129, "\n          ");
		__builder.OpenElement(130, "option");
		__builder.AddAttribute(131, "value", "card");
		__builder.AddContent(132, "Play page card");
		__builder.CloseElement();
		__builder.AddMarkupContent(133, "\n          ");
		__builder.OpenElement(134, "option");
		__builder.AddAttribute(135, "value", "modal");
		__builder.AddContent(136, "Release modal, Play page");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(137, "\n        ");
		__builder.OpenElement(138, "select");
		__builder.AddAttribute(139, "class", "field__input admgames__select");
		__builder.AddAttribute(140, "title", "Who sees it");
		__builder.AddAttribute(141, "value", BindConverter.FormatValue(broadcastAudience));
		__builder.AddAttribute(142, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
		{
			broadcastAudience = __value;
		}, broadcastAudience));
		__builder.SetUpdatesAttributeName("value");
		__builder.OpenElement(143, "option");
		__builder.AddAttribute(144, "value", "everyone");
		__builder.AddContent(145, "Everyone");
		__builder.CloseElement();
		__builder.AddMarkupContent(146, "\n          ");
		__builder.OpenElement(147, "option");
		__builder.AddAttribute(148, "value", "new");
		__builder.AddContent(149, "First-time visitors");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(150, "\n        ");
		__builder.OpenElement(151, "select");
		__builder.AddAttribute(152, "class", "field__input admgames__select");
		__builder.AddAttribute(153, "title", "Level");
		__builder.AddAttribute(154, "value", BindConverter.FormatValue(broadcastLevel));
		__builder.AddAttribute(155, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
		{
			broadcastLevel = __value;
		}, broadcastLevel));
		__builder.SetUpdatesAttributeName("value");
		__builder.OpenElement(156, "option");
		__builder.AddAttribute(157, "value", "info");
		__builder.AddContent(158, "Info");
		__builder.CloseElement();
		__builder.AddMarkupContent(159, "\n          ");
		__builder.OpenElement(160, "option");
		__builder.AddAttribute(161, "value", "warning");
		__builder.AddContent(162, "Warning");
		__builder.CloseElement();
		__builder.AddMarkupContent(163, "\n          ");
		__builder.OpenElement(164, "option");
		__builder.AddAttribute(165, "value", "critical");
		__builder.AddContent(166, "Critical");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(167, "\n        ");
		__builder.OpenElement(168, "select");
		__builder.AddAttribute(169, "class", "field__input admgames__select");
		__builder.AddAttribute(170, "title", "How long it shows");
		__builder.AddAttribute(171, "value", BindConverter.FormatValue(broadcastDuration));
		__builder.AddAttribute(172, "onchange", EventCallback.Factory.CreateBinder(this, (int __value) =>
		{
			broadcastDuration = __value;
		}, broadcastDuration));
		__builder.SetUpdatesAttributeName("value");
		__builder.OpenElement(173, "option");
		__builder.AddAttribute(174, "value", "0");
		__builder.AddContent(175, "Until cleared");
		__builder.CloseElement();
		__builder.AddMarkupContent(176, "\n          ");
		__builder.OpenElement(177, "option");
		__builder.AddAttribute(178, "value", "5");
		__builder.AddContent(179, "5 min");
		__builder.CloseElement();
		__builder.AddMarkupContent(180, "\n          ");
		__builder.OpenElement(181, "option");
		__builder.AddAttribute(182, "value", "10");
		__builder.AddContent(183, "10 min");
		__builder.CloseElement();
		__builder.AddMarkupContent(184, "\n          ");
		__builder.OpenElement(185, "option");
		__builder.AddAttribute(186, "value", "15");
		__builder.AddContent(187, "15 min");
		__builder.CloseElement();
		__builder.AddMarkupContent(188, "\n          ");
		__builder.OpenElement(189, "option");
		__builder.AddAttribute(190, "value", "30");
		__builder.AddContent(191, "30 min");
		__builder.CloseElement();
		__builder.AddMarkupContent(192, "\n          ");
		__builder.OpenElement(193, "option");
		__builder.AddAttribute(194, "value", "60");
		__builder.AddContent(195, "1 hour");
		__builder.CloseElement();
		__builder.AddMarkupContent(196, "\n          ");
		__builder.OpenElement(197, "option");
		__builder.AddAttribute(198, "value", "1440");
		__builder.AddContent(199, "1 day");
		__builder.CloseElement();
		__builder.AddMarkupContent(200, "\n          ");
		__builder.OpenElement(201, "option");
		__builder.AddAttribute(202, "value", "4320");
		__builder.AddContent(203, "3 days");
		__builder.CloseElement();
		__builder.AddMarkupContent(204, "\n          ");
		__builder.OpenElement(205, "option");
		__builder.AddAttribute(206, "value", "10080");
		__builder.AddContent(207, "1 week");
		__builder.CloseElement();
		__builder.AddMarkupContent(208, "\n          ");
		__builder.OpenElement(209, "option");
		__builder.AddAttribute(210, "value", "20160");
		__builder.AddContent(211, "2 weeks");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(212, "\n        ");
		__builder.OpenElement(213, "button");
		__builder.AddAttribute(214, "class", "btn btn--primary");
		__builder.AddAttribute(215, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)PostAnnouncement));
		__builder.AddAttribute(216, "disabled", broadcastBusy || ((broadcastPlacement == "modal") ? (PickedReleases.Count == 0) : string.IsNullOrWhiteSpace(broadcastMessage)));
		__builder.AddContent(217, broadcastBusy ? "Sending…" : "Post");
		__builder.CloseElement();
		__builder.CloseElement();
		if (broadcastPlacement != "modal")
		{
			__builder.OpenElement(218, "div");
			__builder.AddAttribute(219, "class", "admgames__compose");
			__builder.OpenElement(220, "input");
			__builder.AddAttribute(221, "class", "field__input admgames__grow");
			__builder.AddAttribute(222, "type", "text");
			__builder.AddAttribute(223, "maxlength", "300");
			__builder.AddAttribute(224, "placeholder", "Optional link, e.g. https://discord.gg/…");
			__builder.AddAttribute(225, "aria-label", "Link URL");
			__builder.AddAttribute(226, "value", BindConverter.FormatValue(broadcastLinkUrl));
			__builder.AddAttribute(227, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				broadcastLinkUrl = __value;
			}, broadcastLinkUrl));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.AddMarkupContent(228, "\n        ");
			__builder.OpenElement(229, "input");
			__builder.AddAttribute(230, "class", "field__input admgames__grow");
			__builder.AddAttribute(231, "type", "text");
			__builder.AddAttribute(232, "maxlength", "80");
			__builder.AddAttribute(233, "placeholder", "Link text (optional)");
			__builder.AddAttribute(234, "aria-label", "Link text");
			__builder.AddAttribute(235, "value", BindConverter.FormatValue(broadcastLinkText));
			__builder.AddAttribute(236, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				broadcastLinkText = __value;
			}, broadcastLinkText));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		if (!string.IsNullOrEmpty(broadcastError))
		{
			__builder.OpenElement(237, "p");
			__builder.AddAttribute(238, "class", "t-small t-danger");
			__builder.AddContent(239, broadcastError);
			__builder.CloseElement();
		}
		if (previewFeature != null)
		{
			__builder.OpenComponent<ReleaseModal>(240);
			__builder.AddComponentParameter(241, "Preview", RuntimeHelpers.TypeCheck(previewFeature));
			__builder.AddComponentParameter(242, "PreviewAlso", RuntimeHelpers.TypeCheck(PickedReleases.Skip(1).ToList()));
			__builder.AddComponentParameter(243, "OnPreviewClosed", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
			{
				previewFeature = null;
			})));
			__builder.CloseComponent();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(244, "\n\n    ");
		__builder.OpenElement(245, "section");
		__builder.AddAttribute(246, "class", "adm__section");
		__builder.OpenElement(247, "div");
		__builder.AddAttribute(248, "class", "row row--3 row--wrap adm__sechead");
		__builder.OpenElement(249, "h2");
		__builder.AddAttribute(250, "class", "row row--2 t-label t-label--lg");
		__builder.AddMarkupContent(251, "\n          Active games\n");
		if (!loading)
		{
			__builder.OpenElement(252, "span");
			__builder.AddAttribute(253, "class", "adm__tag");
			__builder.AddContent(254, FilteredGames.Count);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(255, "\n        <span class=\"row__spacer\"></span>\n        ");
		__builder.OpenElement(256, "div");
		__builder.AddAttribute(257, "class", "row row--4 row--wrap");
		__builder.OpenElement(258, "label");
		__builder.AddAttribute(259, "class", "row row--2 t-small");
		__builder.AddAttribute(260, "title", "Closest to a finish either way first; idle games stay at the bottom");
		__builder.OpenElement(261, "input");
		__builder.AddAttribute(262, "type", "checkbox");
		__builder.AddAttribute(263, "checked", BindConverter.FormatValue(sortByExcitement));
		__builder.AddAttribute(264, "onchange", EventCallback.Factory.CreateBinder(this, (bool __value) =>
		{
			sortByExcitement = __value;
		}, sortByExcitement));
		__builder.SetUpdatesAttributeName("checked");
		__builder.CloseElement();
		__builder.AddMarkupContent(265, " Most exciting first\n          ");
		__builder.CloseElement();
		__builder.AddMarkupContent(266, "\n          ");
		__builder.OpenElement(267, "label");
		__builder.AddAttribute(268, "class", "row row--2 t-small");
		__builder.OpenElement(269, "input");
		__builder.AddAttribute(270, "type", "checkbox");
		__builder.AddAttribute(271, "checked", BindConverter.FormatValue(hideFinished));
		__builder.AddAttribute(272, "onchange", EventCallback.Factory.CreateBinder(this, (bool __value) =>
		{
			hideFinished = __value;
		}, hideFinished));
		__builder.SetUpdatesAttributeName("checked");
		__builder.CloseElement();
		__builder.AddMarkupContent(273, " Hide finished\n          ");
		__builder.CloseElement();
		__builder.AddMarkupContent(274, "\n          ");
		__builder.OpenElement(275, "label");
		__builder.AddAttribute(276, "class", "row row--2 t-small");
		__builder.OpenElement(277, "input");
		__builder.AddAttribute(278, "type", "checkbox");
		__builder.AddAttribute(279, "checked", BindConverter.FormatValue(autoRefresh));
		__builder.AddAttribute(280, "onchange", EventCallback.Factory.CreateBinder(this, (bool __value) =>
		{
			autoRefresh = __value;
		}, autoRefresh));
		__builder.SetUpdatesAttributeName("checked");
		__builder.CloseElement();
		__builder.AddMarkupContent(281, " Auto-refresh (10s)\n          ");
		__builder.CloseElement();
		__builder.AddMarkupContent(282, "\n          ");
		__builder.OpenElement(283, "button");
		__builder.AddAttribute(284, "class", "btn btn--sm");
		__builder.AddAttribute(285, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)LoadGames));
		__builder.AddAttribute(286, "disabled", loading);
		__builder.AddContent(287, loading ? "Loading…" : "Refresh");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(288, "\n\n      ");
		__builder.OpenElement(289, "div");
		__builder.AddAttribute(290, "class", "admgames__filters");
		__builder.AddMarkupContent(291, "<span class=\"t-label admgames__flabel\">Difficulty</span>\n        ");
		__builder.OpenElement(292, "button");
		__builder.AddAttribute(293, "class", "cyc__filter " + ((difficultyFilter == null) ? "is-on" : ""));
		__builder.AddAttribute(294, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			SetDifficulty(null);
		}));
		__builder.AddContent(295, "All");
		__builder.CloseElement();
		foreach (string d in Difficulties)
		{
			__builder.OpenElement(296, "button");
			__builder.AddAttribute(297, "class", "cyc__filter " + ((difficultyFilter == d) ? "is-on" : ""));
			__builder.AddAttribute(298, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				SetDifficulty(d);
			}));
			__builder.SetKey(d);
			__builder.AddContent(299, d);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(300, "\n      ");
		__builder.OpenElement(301, "div");
		__builder.AddAttribute(302, "class", "admgames__filters");
		__builder.AddMarkupContent(303, "<span class=\"t-label admgames__flabel\">Mode</span>\n        ");
		__builder.OpenElement(304, "button");
		__builder.AddAttribute(305, "class", "cyc__filter " + ((modeFilter == null) ? "is-on" : ""));
		__builder.AddAttribute(306, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			SetMode(null);
		}));
		__builder.AddContent(307, "All");
		__builder.CloseElement();
		foreach (string m in Modes)
		{
			__builder.OpenElement(308, "button");
			__builder.AddAttribute(309, "class", "cyc__filter " + ((modeFilter == m) ? "is-on" : ""));
			__builder.AddAttribute(310, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				SetMode(m);
			}));
			__builder.SetKey(m);
			__builder.AddContent(311, m);
			__builder.AddContent(312, " ");
			__builder.OpenElement(313, "span");
			__builder.AddAttribute(314, "class", "admgames__fcount");
			__builder.AddContent(315, games.Count((ActiveGameSummaryDto g) => g.Mode == m));
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(316, "\n\n      ");
		__builder.OpenElement(317, "div");
		__builder.AddAttribute(318, "class", "admgames__filters");
		__builder.AddMarkupContent(319, "<span class=\"t-label admgames__flabel\">Content</span>\n        ");
		__builder.OpenElement(320, "button");
		__builder.AddAttribute(321, "class", "cyc__filter " + ((!contentFilter.HasValue) ? "is-on" : ""));
		__builder.AddAttribute(322, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			contentFilter = null;
		}));
		__builder.AddContent(323, "All");
		__builder.CloseElement();
		__builder.AddMarkupContent(324, "\n        ");
		__builder.OpenElement(325, "button");
		__builder.AddAttribute(326, "class", "cyc__filter " + ((contentFilter == false) ? "is-on" : ""));
		__builder.AddAttribute(327, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			contentFilter = false;
		}));
		__builder.AddContent(328, "Official ");
		__builder.OpenElement(329, "span");
		__builder.AddAttribute(330, "class", "admgames__fcount");
		__builder.AddContent(331, games.Count((ActiveGameSummaryDto g) => !g.IsCustom));
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(332, "\n        ");
		__builder.OpenElement(333, "button");
		__builder.AddAttribute(334, "class", "cyc__filter " + ((contentFilter == true) ? "is-on" : ""));
		__builder.AddAttribute(335, "title", "A custom hero at any seat, or a fan-made villain or encounter set");
		__builder.AddAttribute(336, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			contentFilter = true;
		}));
		__builder.AddContent(337, "Custom ");
		__builder.OpenElement(338, "span");
		__builder.AddAttribute(339, "class", "admgames__fcount");
		__builder.AddContent(340, games.Count((ActiveGameSummaryDto g) => g.IsCustom));
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(341, "\n      ");
		__builder.OpenElement(342, "div");
		__builder.AddAttribute(343, "class", "admgames__filters");
		__builder.AddMarkupContent(344, "<span class=\"t-label admgames__flabel\">Game type</span>\n        ");
		__builder.OpenElement(345, "button");
		__builder.AddAttribute(346, "class", "cyc__filter " + ((typeFilter == null) ? "is-on" : ""));
		__builder.AddAttribute(347, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			typeFilter = null;
		}));
		__builder.AddContent(348, "All");
		__builder.CloseElement();
		string[] gameTypes = GameTypes;
		foreach (string t in gameTypes)
		{
			__builder.OpenElement(349, "button");
			__builder.AddAttribute(350, "class", "cyc__filter " + ((typeFilter == t) ? "is-on" : ""));
			__builder.AddAttribute(351, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				typeFilter = t;
			}));
			__builder.SetKey(t);
			__builder.AddContent(352, t);
			__builder.AddContent(353, " ");
			__builder.OpenElement(354, "span");
			__builder.AddAttribute(355, "class", "admgames__fcount");
			__builder.AddContent(356, games.Count((ActiveGameSummaryDto g) => g.GameType == t));
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(357, "\n      ");
		__builder.OpenElement(358, "div");
		__builder.AddAttribute(359, "class", "admgames__filters");
		__builder.AddMarkupContent(360, "<span class=\"t-label admgames__flabel\">Search</span>\n        ");
		__builder.OpenElement(361, "input");
		__builder.AddAttribute(362, "class", "field__input admgames__search");
		__builder.AddAttribute(363, "placeholder", "Hero, villain, set or player");
		__builder.AddAttribute(364, "aria-label", "Search games");
		__builder.AddAttribute(365, "value", BindConverter.FormatValue(search));
		__builder.AddAttribute(366, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
		{
			search = __value;
		}, search));
		__builder.SetUpdatesAttributeName("value");
		__builder.CloseElement();
		__builder.CloseElement();
		if (!string.IsNullOrEmpty(listError))
		{
			__builder.OpenElement(367, "p");
			__builder.AddAttribute(368, "class", "t-small t-danger");
			__builder.AddContent(369, listError);
			__builder.CloseElement();
		}
		if (loading && games.Count == 0)
		{
			__builder.AddMarkupContent(370, "<p class=\"t-prose t-ink-3\">Loading…</p>");
		}
		else if (FilteredGames.Count == 0)
		{
			__builder.AddMarkupContent(371, "<p class=\"t-prose t-ink-3\">No active games right now.</p>");
		}
		else
		{
			__builder.OpenElement(372, "div");
			__builder.AddAttribute(373, "class", "adm__list");
			foreach (ActiveGameSummaryDto filteredGame in FilteredGames)
			{
				__builder.OpenElement(374, "div");
				__builder.AddAttribute(375, "class", "admgames__game " + (filteredGame.GameOver ? "is-finished" : "") + " " + (IsIdle(filteredGame) ? "is-idle" : ""));
				__builder.OpenElement(376, "div");
				__builder.AddAttribute(377, "class", "admgames__cell admgames__matchup");
				__builder.OpenElement(378, "div");
				__builder.AddAttribute(379, "class", "admgames__title");
				__builder.OpenElement(380, "span");
				__builder.AddAttribute(381, "class", "t-ink-1");
				__builder.AddContent(382, filteredGame.HeroName);
				__builder.CloseElement();
				__builder.AddMarkupContent(383, "\n                  ");
				__builder.AddMarkupContent(384, "<span class=\"t-small t-ink-3\">vs</span>\n                  ");
				__builder.OpenElement(385, "span");
				__builder.AddAttribute(386, "class", "admgames__villain");
				__builder.AddContent(387, filteredGame.VillainName);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(388, "\n                ");
				__builder.OpenElement(389, "div");
				__builder.AddAttribute(390, "class", "admgames__tags");
				__builder.OpenElement(391, "span");
				__builder.AddAttribute(392, "class", "adm__tag");
				__builder.AddContent(393, filteredGame.Difficulty);
				__builder.CloseElement();
				__builder.AddMarkupContent(394, "\n                  ");
				__builder.OpenElement(395, "span");
				__builder.AddAttribute(396, "class", "adm__tag admgames__mode is-" + ModeClass(filteredGame.Mode));
				__builder.AddContent(397, filteredGame.Mode);
				__builder.CloseElement();
				if (filteredGame.GameType != "Normal")
				{
					__builder.OpenElement(398, "span");
					__builder.AddAttribute(399, "class", "adm__tag");
					__builder.AddContent(400, filteredGame.GameType);
					__builder.CloseElement();
				}
				if (!string.IsNullOrEmpty(filteredGame.Source))
				{
					__builder.OpenElement(401, "span");
					__builder.AddAttribute(402, "class", "adm__tag");
					__builder.AddContent(403, filteredGame.Source);
					__builder.CloseElement();
				}
				if (filteredGame.IsCustom)
				{
					__builder.OpenElement(404, "span");
					__builder.AddAttribute(405, "class", "adm__tag adm__tag--accent");
					__builder.AddAttribute(406, "title", filteredGame.CustomWhy);
					__builder.AddContent(407, "Custom");
					__builder.CloseElement();
				}
				if (filteredGame.PlayerCount > 1)
				{
					__builder.OpenElement(408, "span");
					__builder.AddAttribute(409, "class", "adm__tag");
					__builder.AddContent(410, filteredGame.PlayerCount);
					__builder.AddContent(411, " seats");
					__builder.CloseElement();
				}
				__builder.OpenElement(412, "span");
				__builder.AddAttribute(413, "class", "t-mono t-tiny t-ink-3");
				__builder.AddAttribute(414, "title", filteredGame.GameId);
				__builder.AddContent(415, ShortId(filteredGame.GameId));
				__builder.CloseElement();
				__builder.CloseElement();
				if (filteredGame.Modules.Count > 0)
				{
					__builder.OpenElement(416, "span");
					__builder.AddAttribute(417, "class", "t-tiny t-ink-3");
					__builder.AddContent(418, string.Join(" · ", filteredGame.Modules));
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(419, "\n\n              ");
				__builder.OpenElement(420, "div");
				__builder.AddAttribute(421, "class", "admgames__cell admgames__progress");
				__builder.OpenElement(422, "div");
				__builder.AddAttribute(423, "class", "admgames__tags");
				__builder.OpenElement(424, "span");
				__builder.AddAttribute(425, "class", "adm__tag admgames__status is-" + StatusClass(filteredGame));
				__builder.AddContent(426, filteredGame.Status);
				__builder.CloseElement();
				int? excitement = filteredGame.Excitement;
				if (excitement.HasValue)
				{
					int valueOrDefault2 = excitement.GetValueOrDefault();
					__builder.OpenElement(427, "span");
					__builder.AddAttribute(428, "class", "adm__tag admgames__excite is-" + ExcitementClass(valueOrDefault2));
					__builder.AddAttribute(429, "title", filteredGame.ExcitementWhy);
					__builder.AddContent(430, ExcitementLabel(valueOrDefault2));
					__builder.AddMarkupContent(431, " · ");
					__builder.AddContent(432, valueOrDefault2);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(433, "\n                ");
				__builder.OpenElement(434, "span");
				__builder.AddAttribute(435, "class", "t-small t-ink-3");
				__builder.AddContent(436, "Turn ");
				__builder.AddContent(437, filteredGame.Turn);
				__builder.AddContent(438, string.IsNullOrEmpty(filteredGame.Phase) ? "" : (" · " + filteredGame.Phase));
				__builder.CloseElement();
				if (!string.IsNullOrEmpty(filteredGame.ExcitementWhy))
				{
					__builder.OpenElement(439, "span");
					__builder.AddAttribute(440, "class", "t-tiny t-ink-3 admgames__why");
					__builder.AddContent(441, filteredGame.ExcitementWhy);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(442, "\n\n              ");
				__builder.OpenElement(443, "div");
				__builder.AddAttribute(444, "class", "admgames__cell admgames__who");
				__builder.OpenElement(445, "span");
				__builder.AddAttribute(446, "class", "t-small t-ink-1 admgames__user");
				__builder.AddAttribute(447, "title", filteredGame.UserId ?? filteredGame.PlayerId);
				__builder.AddContent(448, UserLabel(filteredGame));
				__builder.CloseElement();
				__builder.AddMarkupContent(449, "\n                ");
				__builder.OpenElement(450, "span");
				__builder.AddAttribute(451, "class", "t-tiny t-ink-3");
				__builder.AddMarkupContent(452, "\n                  active ");
				__builder.AddContent(453, Relative(filteredGame.LastActivityAt));
				__builder.AddMarkupContent(454, " · started ");
				__builder.AddContent(455, Relative(filteredGame.CreatedAt));
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(456, "\n\n              ");
				__builder.OpenElement(457, "div");
				__builder.AddAttribute(458, "class", "admgames__cell admgames__acts");
				__builder.OpenElement(459, "a");
				__builder.AddAttribute(460, "class", "btn btn--primary btn--sm");
				__builder.AddAttribute(461, "href", "/game/" + filteredGame.GameId + "?spectate=true");
				__builder.AddAttribute(462, "target", "_blank");
				__builder.AddMarkupContent(463, "\n                  Spectate\n                ");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		if (lastUpdated.HasValue)
		{
			__builder.OpenElement(464, "p");
			__builder.AddAttribute(465, "class", "t-small t-ink-3");
			__builder.AddContent(466, "Updated ");
			__builder.AddContent(467, Relative(lastUpdated.Value));
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private void ToggleRelease(string key, bool on)
	{
		if (on)
		{
			broadcastReleases.Add(key);
		}
		else
		{
			broadcastReleases.Remove(key);
		}
	}

	private static string ExcitementLabel(int score)
	{
		if (score >= 55)
		{
			if (score >= 75)
			{
				return "Nail-biter";
			}
			return "Tense";
		}
		if (score >= 30)
		{
			return "Heating up";
		}
		return "Calm";
	}

	private static string ExcitementClass(int score)
	{
		if (score >= 55)
		{
			if (score >= 75)
			{
				return "max";
			}
			return "hot";
		}
		if (score >= 30)
		{
			return "warm";
		}
		return "calm";
	}

	private bool Matches(ActiveGameSummaryDto g)
	{
		string q = search.Trim();
		if (q.Length == 0)
		{
			return true;
		}
		return new string[5] { g.HeroName, g.VillainName, g.Username, g.UserId, g.GameId }.Concat(g.Heroes).Concat(g.Modules).Any((string t) => t?.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false);
	}

	private void SetDifficulty(string? value)
	{
		difficultyFilter = value;
	}

	private void SetMode(string? value)
	{
		modeFilter = value;
	}

	private static string ModeClass(string? mode)
	{
		return mode switch
		{
			"Solo" => "solo",
			"Multi-hand solo" => "local",
			"Online multiplayer" => "online",
			_ => "solo",
		};
	}

	protected override async Task OnInitializedAsync()
	{
		await LoadGames();
		await LoadAnnouncement();
		refreshTimer = new Timer(async (object? _) =>
		{
			if (autoRefresh)
			{
				await InvokeAsync(async () =>
				{
					await LoadGames();
					StateHasChanged();
				});
			}
		}, null, TimeSpan.FromSeconds(10L), TimeSpan.FromSeconds(10L));
	}

	private async Task LoadGames()
	{
		loading = true;
		listError = null;
		try
		{
			games = (await Http.GetFromJsonAsync<List<ActiveGameSummaryDto>>("api/admin/games")) ?? new List<ActiveGameSummaryDto>();
			lastUpdated = DateTime.UtcNow;
		}
		catch (Exception ex)
		{
			listError = "Error loading games: " + ex.Message;
		}
		finally
		{
			loading = false;
		}
	}

	private static bool IsIdle(ActiveGameSummaryDto g)
	{
		if (!g.GameOver)
		{
			return DateTime.UtcNow - g.LastActivityAt > TimeSpan.FromMinutes(10L);
		}
		return false;
	}

	private async Task LoadAnnouncement()
	{
		try
		{
			currentAnnouncements = (await Http.GetFromJsonAsync<List<AnnouncementDto>>("api/announcement")) ?? new List<AnnouncementDto>();
		}
		catch
		{
		}
	}

	private async Task OnBroadcastKeyDown(KeyboardEventArgs e)
	{
		if (e.Key == "Enter" && !string.IsNullOrWhiteSpace(broadcastMessage))
		{
			await PostAnnouncement();
		}
	}

	private static string PlacementName(string placement)
	{
		if (!(placement == "card"))
		{
			if (placement == "modal")
			{
				return "Release modal";
			}
			return "Top bar";
		}
		return "Play page card";
	}

	private async Task PostAnnouncement()
	{
		bool flag = broadcastPlacement == "modal";
		List<string> pickedReleases = PickedReleases;
		string text = (flag ? string.Join(", ", pickedReleases.Select((string k) => ReleaseSpotlights.Find(k)?.Name ?? k)) : broadcastMessage);
		if (string.IsNullOrWhiteSpace(text))
		{
			return;
		}
		broadcastBusy = true;
		broadcastError = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/announcement", new PostAnnouncementRequest
			{
				Message = text,
				Level = broadcastLevel,
				Placement = broadcastPlacement,
				Audience = broadcastAudience,
				Feature = (flag ? pickedReleases.FirstOrDefault() : null),
				AlsoFeatures = (flag ? pickedReleases.Skip(1).ToList() : null),
				LinkUrl = ((flag || string.IsNullOrWhiteSpace(broadcastLinkUrl)) ? null : broadcastLinkUrl),
				LinkText = ((flag || string.IsNullOrWhiteSpace(broadcastLinkText)) ? null : broadcastLinkText),
				Days = ((broadcastDuration >= 1440) ? new int?(broadcastDuration / 1440) : ((int?)null)),
				Minutes = ((broadcastDuration > 0 && broadcastDuration < 1440) ? new int?(broadcastDuration) : ((int?)null))
			});
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				broadcastError = "Failed to send: " + await httpResponseMessage.Content.ReadAsStringAsync();
				return;
			}
			broadcastMessage = "";
			broadcastLinkUrl = "";
			broadcastLinkText = "";
			await LoadAnnouncement();
		}
		catch (Exception ex)
		{
			broadcastError = "Failed to send: " + ex.Message;
		}
		finally
		{
			broadcastBusy = false;
		}
	}

	private async Task ClearAnnouncement(string placement)
	{
		broadcastBusy = true;
		broadcastError = null;
		try
		{
			if ((await Http.DeleteAsync("api/announcement?placement=" + placement)).IsSuccessStatusCode)
			{
				currentAnnouncements.RemoveAll((AnnouncementDto a) => a.Placement == placement);
			}
			else
			{
				broadcastError = "Failed to clear the notice.";
			}
		}
		catch (Exception ex)
		{
			broadcastError = "Failed to clear: " + ex.Message;
		}
		finally
		{
			broadcastBusy = false;
		}
	}

	private static string Until(DateTime utc)
	{
		TimeSpan timeSpan = utc - DateTime.UtcNow;
		if (timeSpan <= TimeSpan.Zero)
		{
			return "moments";
		}
		if (timeSpan.TotalMinutes < 1.0)
		{
			return "under a minute";
		}
		if (!(timeSpan.TotalMinutes < 60.0))
		{
			return $"{(int)timeSpan.TotalHours}h {timeSpan.Minutes}m";
		}
		return $"{(int)Math.Ceiling(timeSpan.TotalMinutes)} min";
	}

	private static string StatusClass(ActiveGameSummaryDto g)
	{
		if (g.GameOver)
		{
			return "over";
		}
		bool flag;
		switch (g.Status)
		{
		case "Defender selection":
		case "Interrupt window":
		case "Card choice":
		case "Acknowledgment":
		case "Mulligan":
		case "Villain phase step":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (!flag)
		{
			return "playing";
		}
		return "waiting";
	}

	private static string UserLabel(ActiveGameSummaryDto g)
	{
		if (string.IsNullOrEmpty(g.Username))
		{
			if (string.IsNullOrEmpty(g.UserId))
			{
				if (string.IsNullOrEmpty(g.PlayerId))
				{
					return "anonymous";
				}
				return "anon (" + g.PlayerId + ")";
			}
			return g.UserId;
		}
		return g.Username;
	}

	private static string ShortId(string id)
	{
		if (id.Length > 12)
		{
			return id.Substring(0, 12) + "…";
		}
		return id;
	}

	private static string Relative(DateTime utc)
	{
		TimeSpan timeSpan = DateTime.UtcNow - utc;
		if (timeSpan.TotalSeconds < 0.0)
		{
			timeSpan = TimeSpan.Zero;
		}
		if (!(timeSpan.TotalSeconds < 60.0))
		{
			if (!(timeSpan.TotalMinutes < 60.0))
			{
				if (!(timeSpan.TotalHours < 24.0))
				{
					return $"{(int)timeSpan.TotalDays}d ago";
				}
				return $"{(int)timeSpan.TotalHours}h {timeSpan.Minutes}m ago";
			}
			return $"{(int)timeSpan.TotalMinutes}m ago";
		}
		return $"{(int)timeSpan.TotalSeconds}s ago";
	}

	public void Dispose()
	{
		refreshTimer?.Dispose();
	}
}
