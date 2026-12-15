using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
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
[Route("/admin/leagues")]
public class AdminLeagues : ComponentBase
{
	private class DigestPostResult
	{
		public bool Ok { get; set; }

		public string Message { get; set; } = "";

		public string Preview { get; set; } = "";
	}

	private class SeasonDraft
	{
		public Guid? Id { get; set; }

		public string Name { get; set; } = "";

		public string Description { get; set; } = "";

		public DateTime StartDate { get; set; }

		public DateTime EndDate { get; set; }

		public bool IsActive { get; set; }

		public string DeckPoolRule { get; set; } = "any";
	}

	private class RoundDraft
	{
		public Guid? Id { get; set; }

		public Guid SeasonId { get; set; }

		public int Number { get; set; }

		public string Title { get; set; } = "";

		public DateTime StartDate { get; set; }

		public DateTime EndDate { get; set; }

		public string VillainId { get; set; } = "";

		public string Difficulty { get; set; } = "Standard";

		public List<RoundModifierDto> Modifiers { get; set; } = new List<RoundModifierDto>();
	}

	private bool loadingSeasons = true;

	private List<LeagueSeasonDto> seasons = new List<LeagueSeasonDto>();

	private LeagueSeasonDto? selectedSeason;

	private SeasonDraft? editingSeason;

	private RoundDraft? editingRound;

	private string modulesCsv = "";

	private string heroesCsv = "";

	private string aspectsCsv = "";

	private string countsCsv = "";

	private List<ModifierKindDescriptorDto>? modifierKinds;

	private bool digestBusy;

	private string digestPreview = "";

	private bool announcementBusy;

	private string announcementContent = "\ud83d\udee1\ufe0f **Founders' Season — first invite-only league round opens [date]**\n\nThe Marvel Champions Companion now has competitive seasons. The first one is small on purpose — I want to validate the format with a tight group before opening it up.\n\n**What it is.** 5 monthly rounds. Each round picks a villain, modules, and difficulty (sometimes with a hero or aspect restriction). You play up to 3 games against that matchup with whatever deck you want. Best of your 3 counts toward the leaderboard. Auto-scored across 6 components — wins, villain progress, scheme containment, turn count, hero HP, and difficulty XP. Total breakdown is visible on every run, no black box.\n\n**What it isn't.** No streak penalties. No \"you missed a round, lose progress.\" Closed rounds stay playable forever — even after the leaderboard freezes you can chase a personal best on any of them. No paid tier, no premium, no ads, ever.\n\n**How to join.**\n1. Sign in at [your-app-url]/login (Discord login is fine)\n2. Hit /leagues\n3. First round: [Round 1 villain + theme]\n\nPing me here with feedback, bugs, or \"this scoring component feels wrong.\" That's the entire point of the founders' cohort.\n\n— @forsooth";

	private const string DefaultAnnouncementTemplate = "\ud83d\udee1\ufe0f **Founders' Season — first invite-only league round opens [date]**\n\nThe Marvel Champions Companion now has competitive seasons. The first one is small on purpose — I want to validate the format with a tight group before opening it up.\n\n**What it is.** 5 monthly rounds. Each round picks a villain, modules, and difficulty (sometimes with a hero or aspect restriction). You play up to 3 games against that matchup with whatever deck you want. Best of your 3 counts toward the leaderboard. Auto-scored across 6 components — wins, villain progress, scheme containment, turn count, hero HP, and difficulty XP. Total breakdown is visible on every run, no black box.\n\n**What it isn't.** No streak penalties. No \"you missed a round, lose progress.\" Closed rounds stay playable forever — even after the leaderboard freezes you can chase a personal best on any of them. No paid tier, no premium, no ads, ever.\n\n**How to join.**\n1. Sign in at [your-app-url]/login (Discord login is fine)\n2. Hit /leagues\n3. First round: [Round 1 villain + theme]\n\nPing me here with feedback, bugs, or \"this scoring component feels wrong.\" That's the entire point of the founders' cohort.\n\n— @forsooth";

	[Inject]
	private IToastService ToastService { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(2, "Admin · Leagues");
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
		__builder.AddContent(15, " Back");
		__builder.CloseElement();
		__builder.AddMarkupContent(16, "\n\n    ");
		__builder.AddMarkupContent(17, "<header class=\"cyc__head\"><div><div class=\"page__eyebrow\">Admin</div>\n        <h1 class=\"page__title\">League Admin</h1>\n        <p class=\"page__sub\">Create seasons, define rounds, attach modifiers.</p></div></header>\n\n    ");
		__builder.OpenElement(18, "section");
		__builder.AddAttribute(19, "class", "adm__section");
		__builder.OpenElement(20, "div");
		__builder.AddAttribute(21, "class", "row row--3 adm__sechead");
		__builder.AddMarkupContent(22, "<h2 class=\"t-label t-label--lg\">Seasons</h2>\n        <span class=\"row__spacer\"></span>\n        ");
		__builder.OpenElement(23, "button");
		__builder.AddAttribute(24, "class", "btn btn--primary btn--sm");
		__builder.AddAttribute(25, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)NewSeason));
		__builder.AddContent(26, "+ New Season");
		__builder.CloseElement();
		__builder.CloseElement();
		if (loadingSeasons)
		{
			__builder.AddMarkupContent(27, "<p class=\"t-prose t-ink-3\">Loading…</p>");
		}
		else if (seasons.Count == 0)
		{
			__builder.AddMarkupContent(28, "<p class=\"t-prose t-ink-3\">No seasons yet.</p>");
		}
		else
		{
			__builder.OpenElement(29, "div");
			__builder.AddAttribute(30, "class", "adm__tiles");
			foreach (LeagueSeasonDto s in seasons)
			{
				__builder.OpenElement(31, "div");
				__builder.AddAttribute(32, "class", "adm__tile " + (s.IsActive ? "is-on" : ""));
				__builder.AddAttribute(33, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					SelectSeason(s);
				}));
				__builder.OpenElement(34, "div");
				__builder.AddAttribute(35, "class", "row row--2 t-body t-ink-1 adm__itemname");
				__builder.AddContent(36, s.Name);
				if (s.IsActive)
				{
					__builder.AddMarkupContent(37, "<span class=\"adm__tag adm__tag--on\">ACTIVE</span>");
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(38, "\n              ");
				__builder.OpenElement(39, "div");
				__builder.AddAttribute(40, "class", "t-small t-ink-3");
				__builder.AddContent(41, s.StartDate.ToShortDateString());
				__builder.AddMarkupContent(42, " — ");
				__builder.AddContent(43, s.EndDate.ToShortDateString());
				__builder.CloseElement();
				__builder.AddMarkupContent(44, "\n              ");
				__builder.OpenElement(45, "div");
				__builder.AddAttribute(46, "class", "t-small t-ink-3");
				__builder.AddContent(47, s.Rounds.Count);
				__builder.AddContent(48, " round");
				__builder.AddContent(49, (s.Rounds.Count == 1) ? "" : "s");
				__builder.AddMarkupContent(50, " · pool: ");
				__builder.AddContent(51, s.DeckPoolRule);
				__builder.CloseElement();
				__builder.AddMarkupContent(52, "\n              ");
				__builder.OpenElement(53, "button");
				__builder.AddAttribute(54, "class", "btn btn--sm adm__tilebtn");
				__builder.AddAttribute(55, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					EditSeason(s);
				}));
				__builder.AddEventStopPropagationAttribute(56, "onclick", value: true);
				__builder.AddContent(57, "Edit");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		if (editingSeason != null)
		{
			__builder.OpenElement(58, "section");
			__builder.AddAttribute(59, "class", "adm__panel");
			__builder.OpenElement(60, "h2");
			__builder.AddAttribute(61, "class", "t-h3");
			__builder.AddContent(62, editingSeason.Id.HasValue ? "Edit Season" : "New Season");
			__builder.CloseElement();
			__builder.AddMarkupContent(63, "\n        ");
			__builder.OpenElement(64, "div");
			__builder.AddAttribute(65, "class", "adm__form");
			__builder.OpenElement(66, "label");
			__builder.AddAttribute(67, "class", "field");
			__builder.AddMarkupContent(68, "<span class=\"t-label\">Name</span>");
			__builder.OpenElement(69, "input");
			__builder.AddAttribute(70, "class", "field__input");
			__builder.AddAttribute(71, "value", BindConverter.FormatValue(editingSeason.Name));
			__builder.AddAttribute(72, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				editingSeason.Name = __value;
			}, editingSeason.Name));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(73, "\n          ");
			__builder.OpenElement(74, "label");
			__builder.AddAttribute(75, "class", "field");
			__builder.AddMarkupContent(76, "<span class=\"t-label\">Description</span>");
			__builder.OpenElement(77, "input");
			__builder.AddAttribute(78, "class", "field__input");
			__builder.AddAttribute(79, "value", BindConverter.FormatValue(editingSeason.Description));
			__builder.AddAttribute(80, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				editingSeason.Description = __value;
			}, editingSeason.Description));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(81, "\n          ");
			__builder.OpenElement(82, "label");
			__builder.AddAttribute(83, "class", "field");
			__builder.AddMarkupContent(84, "<span class=\"t-label\">Start</span>");
			__builder.OpenElement(85, "input");
			__builder.AddAttribute(86, "class", "field__input");
			__builder.AddAttribute(87, "type", "date");
			__builder.AddAttribute(88, "value", BindConverter.FormatValue(editingSeason.StartDate, "yyyy-MM-dd", CultureInfo.InvariantCulture));
			__builder.AddAttribute(89, "onchange", EventCallback.Factory.CreateBinder(this, (DateTime __value) =>
			{
				editingSeason.StartDate = __value;
			}, editingSeason.StartDate, "yyyy-MM-dd", CultureInfo.InvariantCulture));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(90, "\n          ");
			__builder.OpenElement(91, "label");
			__builder.AddAttribute(92, "class", "field");
			__builder.AddMarkupContent(93, "<span class=\"t-label\">End</span>");
			__builder.OpenElement(94, "input");
			__builder.AddAttribute(95, "class", "field__input");
			__builder.AddAttribute(96, "type", "date");
			__builder.AddAttribute(97, "value", BindConverter.FormatValue(editingSeason.EndDate, "yyyy-MM-dd", CultureInfo.InvariantCulture));
			__builder.AddAttribute(98, "onchange", EventCallback.Factory.CreateBinder(this, (DateTime __value) =>
			{
				editingSeason.EndDate = __value;
			}, editingSeason.EndDate, "yyyy-MM-dd", CultureInfo.InvariantCulture));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(99, "\n          ");
			__builder.OpenElement(100, "label");
			__builder.AddAttribute(101, "class", "field");
			__builder.AddMarkupContent(102, "<span class=\"t-label\">Deck pool rule</span>");
			__builder.OpenElement(103, "input");
			__builder.AddAttribute(104, "class", "field__input");
			__builder.AddAttribute(105, "placeholder", "any");
			__builder.AddAttribute(106, "value", BindConverter.FormatValue(editingSeason.DeckPoolRule));
			__builder.AddAttribute(107, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				editingSeason.DeckPoolRule = __value;
			}, editingSeason.DeckPoolRule));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(108, "\n          ");
			__builder.OpenElement(109, "label");
			__builder.AddAttribute(110, "class", "row row--2 t-small adm__check");
			__builder.OpenElement(111, "input");
			__builder.AddAttribute(112, "type", "checkbox");
			__builder.AddAttribute(113, "checked", BindConverter.FormatValue(editingSeason.IsActive));
			__builder.AddAttribute(114, "onchange", EventCallback.Factory.CreateBinder(this, (bool __value) =>
			{
				editingSeason.IsActive = __value;
			}, editingSeason.IsActive));
			__builder.SetUpdatesAttributeName("checked");
			__builder.CloseElement();
			__builder.AddContent(115, " Active");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(116, "\n        ");
			__builder.OpenElement(117, "div");
			__builder.AddAttribute(118, "class", "row row--2 adm__panelacts");
			__builder.OpenElement(119, "button");
			__builder.AddAttribute(120, "class", "btn");
			__builder.AddAttribute(121, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CancelSeasonEdit));
			__builder.AddContent(122, "Cancel");
			__builder.CloseElement();
			if (editingSeason.Id.HasValue)
			{
				__builder.OpenElement(123, "button");
				__builder.AddAttribute(124, "class", "btn btn--danger");
				__builder.AddAttribute(125, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)DeleteSelectedSeason));
				__builder.AddContent(126, "Delete Season");
				__builder.CloseElement();
			}
			__builder.OpenElement(127, "button");
			__builder.AddAttribute(128, "class", "btn btn--primary");
			__builder.AddAttribute(129, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)SaveSeason));
			__builder.AddContent(130, "Save");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		if (selectedSeason != null)
		{
			__builder.OpenElement(131, "section");
			__builder.AddAttribute(132, "class", "adm__section");
			__builder.OpenElement(133, "div");
			__builder.AddAttribute(134, "class", "row row--3 adm__sechead");
			__builder.OpenElement(135, "h2");
			__builder.AddAttribute(136, "class", "t-label t-label--lg");
			__builder.AddContent(137, "Rounds for \"");
			__builder.AddContent(138, selectedSeason.Name);
			__builder.AddContent(139, "\"");
			__builder.CloseElement();
			__builder.AddMarkupContent(140, "\n          <span class=\"row__spacer\"></span>\n          ");
			__builder.OpenElement(141, "button");
			__builder.AddAttribute(142, "class", "btn btn--primary btn--sm");
			__builder.AddAttribute(143, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)NewRound));
			__builder.AddContent(144, "+ New Round");
			__builder.CloseElement();
			__builder.CloseElement();
			if (selectedSeason.Rounds.Count == 0)
			{
				__builder.AddMarkupContent(145, "<p class=\"t-prose t-ink-3\">No rounds yet.</p>");
			}
			else
			{
				__builder.OpenElement(146, "div");
				__builder.AddAttribute(147, "class", "adm__tiles");
				foreach (LeagueRoundDto r in selectedSeason.Rounds.OrderBy((LeagueRoundDto leagueRoundDto) => leagueRoundDto.Number))
				{
					__builder.OpenElement(148, "div");
					__builder.AddAttribute(149, "class", "adm__tile");
					__builder.AddAttribute(150, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						EditRound(r);
					}));
					__builder.OpenElement(151, "div");
					__builder.AddAttribute(152, "class", "t-label");
					__builder.AddContent(153, "Round ");
					__builder.AddContent(154, r.Number);
					__builder.CloseElement();
					__builder.AddMarkupContent(155, "\n                ");
					__builder.OpenElement(156, "div");
					__builder.AddAttribute(157, "class", "t-body t-ink-1 adm__itemname");
					__builder.AddContent(158, r.VillainId);
					__builder.AddMarkupContent(159, " · ");
					__builder.AddContent(160, r.Difficulty);
					__builder.CloseElement();
					__builder.AddMarkupContent(161, "\n                ");
					__builder.OpenElement(162, "div");
					__builder.AddAttribute(163, "class", "t-small t-ink-3");
					__builder.AddContent(164, r.StartDate.ToShortDateString());
					__builder.AddMarkupContent(165, " – ");
					__builder.AddContent(166, r.EndDate.ToShortDateString());
					__builder.CloseElement();
					if (!string.IsNullOrEmpty(r.ModifierDisplay))
					{
						__builder.OpenElement(167, "div");
						__builder.AddAttribute(168, "class", "t-small t-accent");
						__builder.AddContent(169, r.ModifierDisplay);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		if (editingRound != null)
		{
			__builder.OpenElement(170, "section");
			__builder.AddAttribute(171, "class", "adm__panel");
			__builder.OpenElement(172, "h2");
			__builder.AddAttribute(173, "class", "t-h3");
			__builder.AddContent(174, editingRound.Id.HasValue ? $"Edit Round {editingRound.Number}" : "New Round");
			__builder.CloseElement();
			__builder.AddMarkupContent(175, "\n        ");
			__builder.OpenElement(176, "div");
			__builder.AddAttribute(177, "class", "adm__form");
			__builder.OpenElement(178, "label");
			__builder.AddAttribute(179, "class", "field");
			__builder.AddMarkupContent(180, "<span class=\"t-label\">Number</span>");
			__builder.OpenElement(181, "input");
			__builder.AddAttribute(182, "class", "field__input");
			__builder.AddAttribute(183, "type", "number");
			__builder.AddAttribute(184, "value", BindConverter.FormatValue(editingRound.Number, CultureInfo.InvariantCulture));
			__builder.AddAttribute(185, "onchange", EventCallback.Factory.CreateBinder(this, (int __value) =>
			{
				editingRound.Number = __value;
			}, editingRound.Number, CultureInfo.InvariantCulture));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(186, "\n          ");
			__builder.OpenElement(187, "label");
			__builder.AddAttribute(188, "class", "field");
			__builder.AddMarkupContent(189, "<span class=\"t-label\">Villain ID</span>");
			__builder.OpenElement(190, "input");
			__builder.AddAttribute(191, "class", "field__input");
			__builder.AddAttribute(192, "placeholder", "e.g. ultron");
			__builder.AddAttribute(193, "value", BindConverter.FormatValue(editingRound.VillainId));
			__builder.AddAttribute(194, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				editingRound.VillainId = __value;
			}, editingRound.VillainId));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(195, "\n          ");
			__builder.OpenElement(196, "label");
			__builder.AddAttribute(197, "class", "field adm__full");
			__builder.AddMarkupContent(198, "<span class=\"t-label\">Title (optional, shown to players when round is \"Up next\" — e.g. \"The Reckoning\")</span>");
			__builder.OpenElement(199, "input");
			__builder.AddAttribute(200, "class", "field__input");
			__builder.AddAttribute(201, "placeholder", "leave blank to show 'Round N'");
			__builder.AddAttribute(202, "value", BindConverter.FormatValue(editingRound.Title));
			__builder.AddAttribute(203, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				editingRound.Title = __value;
			}, editingRound.Title));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(204, "\n          ");
			__builder.OpenElement(205, "label");
			__builder.AddAttribute(206, "class", "field");
			__builder.AddMarkupContent(207, "<span class=\"t-label\">Difficulty</span>");
			__builder.OpenElement(208, "select");
			__builder.AddAttribute(209, "class", "field__input");
			__builder.AddAttribute(210, "value", BindConverter.FormatValue(editingRound.Difficulty));
			__builder.AddAttribute(211, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				editingRound.Difficulty = __value;
			}, editingRound.Difficulty));
			__builder.SetUpdatesAttributeName("value");
			__builder.OpenElement(212, "option");
			__builder.AddAttribute(213, "value", "Standard");
			__builder.AddContent(214, "Standard");
			__builder.CloseElement();
			__builder.OpenElement(215, "option");
			__builder.AddAttribute(216, "value", "Expert");
			__builder.AddContent(217, "Expert");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(218, "\n          ");
			__builder.OpenElement(219, "label");
			__builder.AddAttribute(220, "class", "field");
			__builder.AddMarkupContent(221, "<span class=\"t-label\">Start</span>");
			__builder.OpenElement(222, "input");
			__builder.AddAttribute(223, "class", "field__input");
			__builder.AddAttribute(224, "type", "date");
			__builder.AddAttribute(225, "value", BindConverter.FormatValue(editingRound.StartDate, "yyyy-MM-dd", CultureInfo.InvariantCulture));
			__builder.AddAttribute(226, "onchange", EventCallback.Factory.CreateBinder(this, (DateTime __value) =>
			{
				editingRound.StartDate = __value;
			}, editingRound.StartDate, "yyyy-MM-dd", CultureInfo.InvariantCulture));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(227, "\n          ");
			__builder.OpenElement(228, "label");
			__builder.AddAttribute(229, "class", "field");
			__builder.AddMarkupContent(230, "<span class=\"t-label\">End</span>");
			__builder.OpenElement(231, "input");
			__builder.AddAttribute(232, "class", "field__input");
			__builder.AddAttribute(233, "type", "date");
			__builder.AddAttribute(234, "value", BindConverter.FormatValue(editingRound.EndDate, "yyyy-MM-dd", CultureInfo.InvariantCulture));
			__builder.AddAttribute(235, "onchange", EventCallback.Factory.CreateBinder(this, (DateTime __value) =>
			{
				editingRound.EndDate = __value;
			}, editingRound.EndDate, "yyyy-MM-dd", CultureInfo.InvariantCulture));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(236, "\n          ");
			__builder.OpenElement(237, "label");
			__builder.AddAttribute(238, "class", "field adm__full");
			__builder.AddMarkupContent(239, "<span class=\"t-label\">Module IDs (comma-separated)</span>");
			__builder.OpenElement(240, "input");
			__builder.AddAttribute(241, "class", "field__input");
			__builder.AddAttribute(242, "placeholder", "e.g. sentinels, zero-tolerance");
			__builder.AddAttribute(243, "value", BindConverter.FormatValue(modulesCsv));
			__builder.AddAttribute(244, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				modulesCsv = __value;
			}, modulesCsv));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(245, "\n          ");
			__builder.OpenElement(246, "label");
			__builder.AddAttribute(247, "class", "field adm__full");
			__builder.AddMarkupContent(248, "<span class=\"t-label\">Eligible hero IDs (comma-separated; blank = any)</span>");
			__builder.OpenElement(249, "input");
			__builder.AddAttribute(250, "class", "field__input");
			__builder.AddAttribute(251, "placeholder", "e.g. ant-man, captain-marvel, hulk");
			__builder.AddAttribute(252, "value", BindConverter.FormatValue(heroesCsv));
			__builder.AddAttribute(253, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				heroesCsv = __value;
			}, heroesCsv));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(254, "\n          ");
			__builder.OpenElement(255, "label");
			__builder.AddAttribute(256, "class", "field adm__full");
			__builder.AddMarkupContent(257, "<span class=\"t-label\">Eligible aspects (comma-separated; blank = any)</span>");
			__builder.OpenElement(258, "input");
			__builder.AddAttribute(259, "class", "field__input");
			__builder.AddAttribute(260, "placeholder", "e.g. leadership, justice");
			__builder.AddAttribute(261, "value", BindConverter.FormatValue(aspectsCsv));
			__builder.AddAttribute(262, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				aspectsCsv = __value;
			}, aspectsCsv));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(263, "\n          ");
			__builder.OpenElement(264, "label");
			__builder.AddAttribute(265, "class", "field adm__full");
			__builder.AddMarkupContent(266, "<span class=\"t-label\">Heroes at the table allowed (comma-separated; blank = solo only; each size has its own board)</span>");
			__builder.OpenElement(267, "input");
			__builder.AddAttribute(268, "class", "field__input");
			__builder.AddAttribute(269, "placeholder", "e.g. 1, 2");
			__builder.AddAttribute(270, "value", BindConverter.FormatValue(countsCsv));
			__builder.AddAttribute(271, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				countsCsv = __value;
			}, countsCsv));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(272, "\n\n        ");
			__builder.OpenElement(273, "div");
			__builder.AddAttribute(274, "class", "adm__section");
			__builder.OpenElement(275, "div");
			__builder.AddAttribute(276, "class", "row row--3 adm__sechead");
			__builder.AddMarkupContent(277, "<h3 class=\"t-label t-label--lg\">Modifiers</h3>\n            <span class=\"row__spacer\"></span>\n            ");
			__builder.OpenElement(278, "button");
			__builder.AddAttribute(279, "class", "btn btn--primary btn--sm");
			__builder.AddAttribute(280, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)AddModifier));
			__builder.AddContent(281, "+ Add Modifier");
			__builder.CloseElement();
			__builder.CloseElement();
			if (editingRound.Modifiers.Count == 0)
			{
				__builder.AddMarkupContent(282, "<p class=\"t-small t-ink-3\">None.</p>");
			}
			for (int num = 0; num < editingRound.Modifiers.Count; num++)
			{
				int idx = num;
				RoundModifierDto m = editingRound.Modifiers[idx];
				ModifierKindDescriptorDto modifierKindDescriptorDto = modifierKinds?.FirstOrDefault((ModifierKindDescriptorDto k) => k.Kind == m.Kind);
				__builder.OpenElement(283, "div");
				__builder.AddAttribute(284, "class", "admlg__mod");
				__builder.OpenElement(285, "div");
				__builder.AddAttribute(286, "class", "admlg__modrow");
				__builder.OpenElement(287, "select");
				__builder.AddAttribute(288, "class", "field__input");
				__builder.AddAttribute(289, "value", BindConverter.FormatValue(m.Kind));
				__builder.AddAttribute(290, "onchange", EventCallback.Factory.CreateBinder(this, RuntimeHelpers.CreateInferredBindSetter((string __value) =>
				{
					m.Kind = __value;
					return RuntimeHelpers.InvokeAsynchronousDelegate(() =>
					{
						OnKindChanged(m);
					});
				}, m.Kind), m.Kind));
				__builder.SetUpdatesAttributeName("value");
				__builder.OpenElement(291, "option");
				__builder.AddAttribute(292, "value");
				__builder.AddMarkupContent(293, "— pick a kind —");
				__builder.CloseElement();
				if (modifierKinds != null)
				{
					foreach (ModifierKindDescriptorDto modifierKind in modifierKinds)
					{
						__builder.OpenElement(294, "option");
						__builder.AddAttribute(295, "value", modifierKind.Kind);
						__builder.AddContent(296, modifierKind.DisplayName);
						__builder.AddContent(297, " (");
						__builder.AddContent(298, modifierKind.Kind);
						__builder.AddContent(299, ")");
						__builder.CloseElement();
					}
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(300, "\n                ");
				__builder.OpenElement(301, "button");
				__builder.AddAttribute(302, "class", "btn btn--danger btn--sm");
				__builder.AddAttribute(303, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					editingRound.Modifiers.RemoveAt(idx);
				}));
				__builder.AddMarkupContent(304, "×");
				__builder.CloseElement();
				__builder.CloseElement();
				if (modifierKindDescriptorDto != null && modifierKindDescriptorDto.Params.Count > 0)
				{
					__builder.OpenElement(305, "div");
					__builder.AddAttribute(306, "class", "admlg__params");
					foreach (ModifierParamDescriptorDto p in modifierKindDescriptorDto.Params)
					{
						__builder.OpenElement(307, "label");
						__builder.AddAttribute(308, "class", "field");
						__builder.OpenElement(309, "span");
						__builder.AddAttribute(310, "class", "t-label t-label--accent");
						__builder.AddContent(311, p.Label);
						__builder.AddContent(312, p.Required ? "*" : "");
						__builder.CloseElement();
						if (p.Type == "enum" && p.EnumValues.Count > 0)
						{
							__builder.OpenElement(313, "select");
							__builder.AddAttribute(314, "class", "field__input");
							__builder.AddAttribute(315, "value", GetParam(m, p.Key, p.Default));
							__builder.AddAttribute(316, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
							{
								SetParam(m, p.Key, e.Value?.ToString() ?? "");
							}));
							foreach (string enumValue in p.EnumValues)
							{
								__builder.OpenElement(317, "option");
								__builder.AddAttribute(318, "value", enumValue);
								__builder.AddContent(319, enumValue);
								__builder.CloseElement();
							}
							__builder.CloseElement();
						}
						else
						{
							__builder.OpenElement(320, "input");
							__builder.AddAttribute(321, "class", "field__input");
							__builder.AddAttribute(322, "type", (p.Type == "int") ? "number" : "text");
							__builder.AddAttribute(323, "value", GetParam(m, p.Key, p.Default));
							__builder.AddAttribute(324, "placeholder", p.Default);
							__builder.AddAttribute(325, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
							{
								SetParam(m, p.Key, e.Value?.ToString() ?? "");
							}));
							__builder.CloseElement();
						}
						if (!string.IsNullOrEmpty(p.Help))
						{
							__builder.OpenElement(326, "span");
							__builder.AddAttribute(327, "class", "field__hint");
							__builder.AddContent(328, p.Help);
							__builder.CloseElement();
						}
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(329, "\n\n        ");
			__builder.OpenElement(330, "div");
			__builder.AddAttribute(331, "class", "row row--2 adm__panelacts");
			__builder.OpenElement(332, "button");
			__builder.AddAttribute(333, "class", "btn");
			__builder.AddAttribute(334, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CancelRoundEdit));
			__builder.AddContent(335, "Cancel");
			__builder.CloseElement();
			if (editingRound.Id.HasValue)
			{
				__builder.OpenElement(336, "button");
				__builder.AddAttribute(337, "class", "btn btn--danger");
				__builder.AddAttribute(338, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)DeleteSelectedRound));
				__builder.AddContent(339, "Delete Round");
				__builder.CloseElement();
			}
			__builder.OpenElement(340, "button");
			__builder.AddAttribute(341, "class", "btn btn--primary");
			__builder.AddAttribute(342, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)SaveRound));
			__builder.AddContent(343, "Save");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.OpenElement(344, "section");
		__builder.AddAttribute(345, "class", "adm__section adm__section--ruled");
		__builder.OpenElement(346, "div");
		__builder.AddAttribute(347, "class", "row row--2 row--wrap adm__sechead");
		__builder.AddMarkupContent(348, "<h2 class=\"t-label t-label--lg\">Discord Digest</h2>\n        <span class=\"row__spacer\"></span>\n        ");
		__builder.OpenElement(349, "button");
		__builder.AddAttribute(350, "class", "btn btn--sm");
		__builder.AddAttribute(351, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)PreviewDigest));
		__builder.AddAttribute(352, "disabled", digestBusy);
		__builder.AddContent(353, "Preview");
		__builder.CloseElement();
		__builder.AddMarkupContent(354, "\n        ");
		__builder.OpenElement(355, "button");
		__builder.AddAttribute(356, "class", "btn btn--primary btn--sm");
		__builder.AddAttribute(357, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)PostDigest));
		__builder.AddAttribute(358, "disabled", digestBusy);
		__builder.AddContent(359, digestBusy ? "Posting…" : "Post to Discord");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(360, "\n      ");
		__builder.AddMarkupContent(361, "<p class=\"t-small t-ink-3\">\n        Composes a top-5 leaderboard summary of the active round and posts it to the\n        Discord channel configured at <code class=\"t-mono\">Discord:LeagueDigestWebhookUrl</code>.\n        Without that webhook set, the post is logged instead of sent — safe to preview\n        anytime. Private players are ranked but not named.\n      </p>");
		if (!string.IsNullOrEmpty(digestPreview))
		{
			__builder.OpenElement(362, "pre");
			__builder.AddAttribute(363, "class", "adm__pre");
			__builder.AddContent(364, digestPreview);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(365, "\n\n    ");
		__builder.OpenElement(366, "section");
		__builder.AddAttribute(367, "class", "adm__section adm__section--ruled");
		__builder.OpenElement(368, "div");
		__builder.AddAttribute(369, "class", "row row--2 row--wrap adm__sechead");
		__builder.AddMarkupContent(370, "<h2 class=\"t-label t-label--lg\">Discord Announcement</h2>\n        <span class=\"row__spacer\"></span>\n        ");
		__builder.OpenElement(371, "button");
		__builder.AddAttribute(372, "class", "btn btn--sm");
		__builder.AddAttribute(373, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ResetAnnouncement));
		__builder.AddAttribute(374, "disabled", announcementBusy);
		__builder.AddContent(375, "Reset to template");
		__builder.CloseElement();
		__builder.AddMarkupContent(376, "\n        ");
		__builder.OpenElement(377, "button");
		__builder.AddAttribute(378, "class", "btn btn--primary btn--sm");
		__builder.AddAttribute(379, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)PostAnnouncement));
		__builder.AddAttribute(380, "disabled", announcementBusy || string.IsNullOrWhiteSpace(announcementContent));
		__builder.AddContent(381, announcementBusy ? "Posting…" : "Post to Discord");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(382, "\n      ");
		__builder.AddMarkupContent(383, "<p class=\"t-small t-ink-3\">\n        Free-form text. Edit before posting. Goes to the same webhook as the digest.\n        Discord caps a single message at 2000 chars; longer text is truncated.\n      </p>\n      ");
		__builder.OpenElement(384, "textarea");
		__builder.AddAttribute(385, "class", "field__input adm__textarea");
		__builder.AddAttribute(386, "aria-label", "Announcement text");
		__builder.AddAttribute(387, "placeholder", "Write your announcement here…");
		__builder.AddAttribute(388, "value", BindConverter.FormatValue(announcementContent));
		__builder.AddAttribute(389, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
		{
			announcementContent = __value;
		}, announcementContent));
		__builder.SetUpdatesAttributeName("value");
		__builder.CloseElement();
		__builder.AddMarkupContent(390, "\n      ");
		__builder.OpenElement(391, "div");
		__builder.AddAttribute(392, "class", "t-tiny admlg__count " + ((announcementContent.Length > 1900) ? "is-near" : ""));
		__builder.AddContent(393, announcementContent.Length);
		__builder.AddMarkupContent(394, " / 2000\n      ");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private void ResetAnnouncement()
	{
		announcementContent = "\ud83d\udee1\ufe0f **Founders' Season — first invite-only league round opens [date]**\n\nThe Marvel Champions Companion now has competitive seasons. The first one is small on purpose — I want to validate the format with a tight group before opening it up.\n\n**What it is.** 5 monthly rounds. Each round picks a villain, modules, and difficulty (sometimes with a hero or aspect restriction). You play up to 3 games against that matchup with whatever deck you want. Best of your 3 counts toward the leaderboard. Auto-scored across 6 components — wins, villain progress, scheme containment, turn count, hero HP, and difficulty XP. Total breakdown is visible on every run, no black box.\n\n**What it isn't.** No streak penalties. No \"you missed a round, lose progress.\" Closed rounds stay playable forever — even after the leaderboard freezes you can chase a personal best on any of them. No paid tier, no premium, no ads, ever.\n\n**How to join.**\n1. Sign in at [your-app-url]/login (Discord login is fine)\n2. Hit /leagues\n3. First round: [Round 1 villain + theme]\n\nPing me here with feedback, bugs, or \"this scoring component feels wrong.\" That's the entire point of the founders' cohort.\n\n— @forsooth";
	}

	private async Task PostAnnouncement()
	{
		if (string.IsNullOrWhiteSpace(announcementContent))
		{
			return;
		}
		announcementBusy = true;
		try
		{
			DigestPostResult digestPostResult = await (await Http.PostAsJsonAsync("api/league/admin/announcement/post", new
			{
				content = announcementContent
			})).Content.ReadFromJsonAsync<DigestPostResult>();
			if (digestPostResult == null)
			{
				ToastService.ShowError("Empty response.");
			}
			else if (digestPostResult.Ok)
			{
				ToastService.ShowSuccess(digestPostResult.Message);
			}
			else
			{
				ToastService.ShowError(digestPostResult.Message);
			}
		}
		catch (Exception ex)
		{
			ToastService.ShowError("Post failed: " + ex.Message);
		}
		finally
		{
			announcementBusy = false;
		}
	}

	private async Task PreviewDigest()
	{
		digestBusy = true;
		try
		{
			digestPreview = await Http.GetStringAsync("api/league/admin/digest/preview");
		}
		catch (Exception ex)
		{
			ToastService.ShowError("Preview failed: " + ex.Message);
		}
		finally
		{
			digestBusy = false;
		}
	}

	private async Task PostDigest()
	{
		digestBusy = true;
		try
		{
			DigestPostResult digestPostResult = await (await Http.PostAsync("api/league/admin/digest/post", null)).Content.ReadFromJsonAsync<DigestPostResult>();
			if (digestPostResult == null)
			{
				ToastService.ShowError("Empty response.");
				return;
			}
			digestPreview = digestPostResult.Preview;
			if (digestPostResult.Ok)
			{
				ToastService.ShowSuccess(digestPostResult.Message);
			}
			else
			{
				ToastService.ShowError(digestPostResult.Message);
			}
		}
		catch (Exception ex)
		{
			ToastService.ShowError("Post failed: " + ex.Message);
		}
		finally
		{
			digestBusy = false;
		}
	}

	protected override async Task OnInitializedAsync()
	{
		await Reload();
		try
		{
			modifierKinds = await Http.GetFromJsonAsync<List<ModifierKindDescriptorDto>>("api/league/modifier-kinds");
		}
		catch
		{
		}
	}

	private async Task Reload()
	{
		loadingSeasons = true;
		try
		{
			seasons = (await Http.GetFromJsonAsync<List<LeagueSeasonDto>>("api/league/seasons")) ?? new List<LeagueSeasonDto>();
			if (selectedSeason != null)
			{
				selectedSeason = seasons.FirstOrDefault((LeagueSeasonDto s) => s.Id == selectedSeason.Id);
			}
		}
		catch (Exception ex)
		{
			ToastService.ShowError("Load failed: " + ex.Message);
		}
		finally
		{
			loadingSeasons = false;
		}
	}

	private void SelectSeason(LeagueSeasonDto s)
	{
		selectedSeason = s;
		editingSeason = null;
		editingRound = null;
	}

	private void NewSeason()
	{
		editingSeason = new SeasonDraft
		{
			Name = "",
			Description = "",
			StartDate = DateTime.UtcNow.Date,
			EndDate = DateTime.UtcNow.Date.AddMonths(5),
			DeckPoolRule = "any",
			IsActive = false
		};
	}

	private void EditSeason(LeagueSeasonDto s)
	{
		selectedSeason = s;
		editingRound = null;
		editingSeason = new SeasonDraft
		{
			Id = s.Id,
			Name = s.Name,
			Description = s.Description,
			StartDate = s.StartDate,
			EndDate = s.EndDate,
			IsActive = s.IsActive,
			DeckPoolRule = s.DeckPoolRule
		};
	}

	private void CancelSeasonEdit()
	{
		editingSeason = null;
	}

	private async Task SaveSeason()
	{
		if (editingSeason == null)
		{
			return;
		}
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/league/admin/seasons", new UpsertSeasonRequest
			{
				Id = editingSeason.Id,
				Name = editingSeason.Name,
				Description = editingSeason.Description,
				StartDate = editingSeason.StartDate,
				EndDate = editingSeason.EndDate,
				IsActive = editingSeason.IsActive,
				DeckPoolRule = editingSeason.DeckPoolRule
			});
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				editingSeason = null;
				await Reload();
				ToastService.ShowSuccess("Season saved");
			}
			else
			{
				IToastService toastService = ToastService;
				toastService.ShowError("Save failed: " + await httpResponseMessage.Content.ReadAsStringAsync());
			}
		}
		catch (Exception ex)
		{
			ToastService.ShowError(ex.Message);
		}
	}

	private async Task DeleteSelectedSeason()
	{
		SeasonDraft? seasonDraft = editingSeason;
		if (seasonDraft != null && seasonDraft.Id.HasValue && (await Http.DeleteAsync($"api/league/admin/seasons/{editingSeason.Id}")).IsSuccessStatusCode)
		{
			editingSeason = null;
			selectedSeason = null;
			await Reload();
			ToastService.ShowSuccess("Season deleted");
		}
	}

	private void NewRound()
	{
		if (selectedSeason != null)
		{
			editingRound = new RoundDraft
			{
				SeasonId = selectedSeason.Id,
				Number = ((IEnumerable<LeagueRoundDto>)selectedSeason.Rounds).Max((Func<LeagueRoundDto, int?>)((LeagueRoundDto r) => r.Number)).GetValueOrDefault() + 1,
				StartDate = DateTime.UtcNow.Date,
				EndDate = DateTime.UtcNow.Date.AddMonths(1),
				Difficulty = "Standard",
				Modifiers = new List<RoundModifierDto>()
			};
			modulesCsv = "";
			heroesCsv = "";
			aspectsCsv = "";
		}
	}

	private void EditRound(LeagueRoundDto r)
	{
		editingRound = new RoundDraft
		{
			Id = r.Id,
			SeasonId = r.SeasonId,
			Number = r.Number,
			Title = r.Title,
			StartDate = r.StartDate,
			EndDate = r.EndDate,
			VillainId = r.VillainId,
			Difficulty = r.Difficulty,
			Modifiers = r.Modifiers.Select((RoundModifierDto m) => new RoundModifierDto
			{
				Kind = m.Kind,
				Params = new Dictionary<string, string>(m.Params)
			}).ToList()
		};
		modulesCsv = string.Join(", ", r.ModuleIds);
		heroesCsv = string.Join(", ", r.EligibleHeroIds);
		aspectsCsv = string.Join(", ", r.EligibleAspects);
		countsCsv = string.Join(", ", r.AllowedPlayerCounts);
	}

	private void CancelRoundEdit()
	{
		editingRound = null;
	}

	private async Task SaveRound()
	{
		if (editingRound == null)
		{
			return;
		}
		try
		{
			UpsertRoundRequest value = new UpsertRoundRequest
			{
				Id = editingRound.Id,
				SeasonId = editingRound.SeasonId,
				Number = editingRound.Number,
				Title = editingRound.Title,
				StartDate = editingRound.StartDate,
				EndDate = editingRound.EndDate,
				VillainId = editingRound.VillainId,
				Difficulty = editingRound.Difficulty,
				ModuleIds = SplitCsv(modulesCsv),
				EligibleHeroIds = SplitCsv(heroesCsv),
				EligibleAspects = SplitCsv(aspectsCsv),
				AllowedPlayerCounts = (from s in SplitCsv(countsCsv)
					select int.TryParse(s, out var result) ? result : 0 into n
					where n >= 1 && n <= 4
					select n).DefaultIfEmpty(1).ToList(),
				Modifiers = editingRound.Modifiers.Where((RoundModifierDto m) => !string.IsNullOrEmpty(m.Kind)).ToList()
			};
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/league/admin/rounds", value);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				editingRound = null;
				await Reload();
				ToastService.ShowSuccess("Round saved");
			}
			else
			{
				IToastService toastService = ToastService;
				toastService.ShowError("Save failed: " + await httpResponseMessage.Content.ReadAsStringAsync());
			}
		}
		catch (Exception ex)
		{
			ToastService.ShowError(ex.Message);
		}
	}

	private async Task DeleteSelectedRound()
	{
		RoundDraft? roundDraft = editingRound;
		if (roundDraft != null && roundDraft.Id.HasValue && (await Http.DeleteAsync($"api/league/admin/rounds/{editingRound.Id}")).IsSuccessStatusCode)
		{
			editingRound = null;
			await Reload();
			ToastService.ShowSuccess("Round deleted");
		}
	}

	private void AddModifier()
	{
		editingRound?.Modifiers.Add(new RoundModifierDto
		{
			Kind = "",
			Params = new Dictionary<string, string>()
		});
	}

	private static string GetParam(RoundModifierDto m, string key, string defaultValue)
	{
		if (!m.Params.TryGetValue(key, out string value) || string.IsNullOrEmpty(value))
		{
			return defaultValue;
		}
		return value;
	}

	private void SetParam(RoundModifierDto m, string key, string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			m.Params.Remove(key);
		}
		else
		{
			m.Params[key] = value;
		}
	}

	private void OnKindChanged(RoundModifierDto m)
	{
		ModifierKindDescriptorDto modifierKindDescriptorDto = modifierKinds?.FirstOrDefault((ModifierKindDescriptorDto k) => k.Kind == m.Kind);
		if (modifierKindDescriptorDto == null)
		{
			m.Params = new Dictionary<string, string>();
			return;
		}
		HashSet<string> allowed = new HashSet<string>(modifierKindDescriptorDto.Params.Select((ModifierParamDescriptorDto p) => p.Key));
		m.Params = m.Params.Where((KeyValuePair<string, string> kv) => allowed.Contains(kv.Key)).ToDictionary((KeyValuePair<string, string> kv) => kv.Key, (KeyValuePair<string, string> kv) => kv.Value);
		foreach (ModifierParamDescriptorDto item in modifierKindDescriptorDto.Params)
		{
			if (!m.Params.ContainsKey(item.Key) && !string.IsNullOrEmpty(item.Default))
			{
				m.Params[item.Key] = item.Default;
			}
		}
	}

	private static List<string> SplitCsv(string csv)
	{
		return csv.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
	}
}
