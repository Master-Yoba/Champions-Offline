using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Pages;

[Route("/campaigns/run/{RunId:int}")]
public class CampaignRun : ComponentBase, IDisposable
{
	private sealed class LaunchSeat
	{
		public string Input { get; set; } = "";

		public long? DeckId { get; set; }

		public string? HeroName { get; set; }

		public string? Aspect { get; set; }

		public string? DeckName { get; set; }

		public string? Error { get; set; }

		public bool IsValidating { get; set; }

		public string? LockedHero { get; set; }

		public bool IsReady
		{
			get
			{
				if (DeckId.HasValue)
				{
					return !string.IsNullOrEmpty(HeroName);
				}
				return false;
			}
		}
	}

	private sealed class TrackView
	{
		public int Marked { get; set; }

		public int Nodes { get; set; }

		public int Overflow { get; set; }

		public List<TrackBox> Boxes { get; set; } = new List<TrackBox>();
	}

	private sealed class TrackBox
	{
		public int Node { get; set; }

		public string Side { get; set; } = "";

		public bool Setup { get; set; }

		public string Text { get; set; } = "";
	}

	private sealed class MapView
	{
		public List<MapScenario> Scenarios { get; set; } = new List<MapScenario>();

		public List<string> Removed { get; set; } = new List<string>();

		public bool TrustEstablished { get; set; }

		public bool MaryDefeated { get; set; }

		public string LastSetup { get; set; } = "";

		public string Kingpin { get; set; } = "";

		public string EnvironmentNote { get; set; } = "";
	}

	private sealed class MapScenario
	{
		public string Name { get; set; } = "";

		public int Marks { get; set; }

		public bool Completed { get; set; }

		public bool Failed { get; set; }

		public bool FlippedByKingpin { get; set; }

		public string Villain { get; set; } = "";

		public string Environment { get; set; } = "";
	}

	private sealed class MissionsView
	{
		public List<MissionRow> Missions { get; set; } = new List<MissionRow>();

		public List<OverseerRow> Overseers { get; set; } = new List<OverseerRow>();
	}

	private sealed class MissionRow
	{
		public string Name { get; set; } = "";

		public string Status { get; set; } = "";

		public string Setup { get; set; } = "";

		public string Defeated { get; set; } = "";

		public string NotDefeated { get; set; } = "";
	}

	private sealed class OverseerRow
	{
		public string Name { get; set; } = "";

		public bool Struck { get; set; }
	}

	private sealed class DossierView
	{
		public List<DossierMember> Members { get; set; } = new List<DossierMember>();

		public List<DossierCard> Gained { get; set; } = new List<DossierCard>();

		public int ShieldRemaining { get; set; }

		public List<DossierScenario> History { get; set; } = new List<DossierScenario>();

		public bool Revealed { get; set; }

		public string? Mole { get; set; }

		public List<string>? Solution { get; set; }

		public string? Accused { get; set; }

		public List<string>? Guess { get; set; }
	}

	private sealed class DossierMember
	{
		public string Name { get; set; } = "";

		public int Secrets { get; set; }

		public bool JoinedVillain { get; set; }

		public List<DossierCombo> Combos { get; set; } = new List<DossierCombo>();
	}

	private sealed class DossierCombo
	{
		public string Means { get; set; } = "";

		public string Motive { get; set; } = "";

		public string Opportunity { get; set; } = "";

		public bool CrossedOut { get; set; }

		public bool Solution { get; set; }
	}

	private sealed class DossierCard
	{
		public string Name { get; set; } = "";

		public string Category { get; set; } = "";

		public string CardId { get; set; } = "";
	}

	private sealed class DossierScenario
	{
		public int Scenario { get; set; }

		public List<int> Secrets { get; set; } = new List<int>();

		public bool EvidenceGained { get; set; }
	}

	private sealed class ValidateResponse
	{
		public bool IsValid { get; set; }

		public string? HeroName { get; set; }

		public string? Aspect { get; set; }

		public string? Aspect2 { get; set; }

		public string? DeckName { get; set; }

		public string? Error { get; set; }

		public List<string>? Errors { get; set; }
	}

	private const string SupportSurface = "campaign-complete";

	private bool loaded;

	private bool isAuthenticated;

	private bool busy;

	private bool confirmAbandon;

	private bool confirmDelete;

	private bool confirmLeave;

	private bool tableMode;

	private bool copied;

	private bool showSupport;

	private bool watching;

	private string? error;

	private string? actionError;

	private string? launchError;

	private string renameText = "";

	private CampaignInterludeDto? interlude;

	private CampaignDetailDto? detail;

	private readonly List<LaunchSeat> launchSeats = new List<LaunchSeat>();

	private const int FilterThreshold = 12;

	private readonly CardPeek _peek = new CardPeek();

	private readonly Dictionary<string, string> _search = new Dictionary<string, string>();

	private readonly Dictionary<string, string> _aspect = new Dictionary<string, string>();

	private readonly Dictionary<string, string> _type = new Dictionary<string, string>();

	private readonly Dictionary<int, string> marketPicks = new Dictionary<int, string>();

	private int? coopPick;

	[Parameter]
	public int RunId { get; set; }

	[SupplyParameterFromQuery(Name = "seat")]
	public int? SeatQuery { get; set; }

	[SupplyParameterFromQuery(Name = "deck")]
	public string? DeckQuery { get; set; }

	[SupplyParameterFromQuery(Name = "style")]
	public string? StyleQuery { get; set; }

	private CampaignRunDto? run => interlude?.Run;

	private string? MyHero => SeatViews.FirstOrDefault((CampaignSeatDto s) => s.IsYou)?.HeroName;

	private string LoginHref => "/login?returnUrl=" + Uri.EscapeDataString($"/campaigns/run/{RunId}");

	private string? RunTitle
	{
		get
		{
			object obj;
			if (run != null)
			{
				if (!string.IsNullOrWhiteSpace(run.Name))
				{
					return run.Name;
				}
				obj = detail?.Title;
				if (obj == null)
				{
					return run.CampaignTitle;
				}
			}
			else
			{
				obj = null;
			}
			return (string?)obj;
		}
	}

	private IReadOnlyList<string> Locked
	{
		get
		{
			IReadOnlyList<string> readOnlyList = run?.Identities;
			return readOnlyList ?? Array.Empty<string>();
		}
	}

	private List<CampaignSeatDto> SeatViews
	{
		get
		{
			if (run == null)
			{
				return new List<CampaignSeatDto>();
			}
			int count = Math.Max(1, Math.Max(Locked.Count, run.Seats.Select((CampaignSeatDto s) => s.SeatNumber).DefaultIfEmpty(1).Max()));
			return (from n in Enumerable.Range(1, count)
				select run.Seats.FirstOrDefault((CampaignSeatDto s) => s.SeatNumber == n) ?? new CampaignSeatDto
				{
					SeatNumber = n,
					HeroName = ((n <= Locked.Count) ? Locked[n - 1] : null),
					IsHost = (n == 1),
					IsYou = (n == 1 && run.IsHost),
					MemberName = run.HostName
				}).ToList();
		}
	}

	private bool FixedSeats
	{
		get
		{
			CampaignRunDto campaignRunDto = run;
			if (campaignRunDto != null && campaignRunDto.IsPractice)
			{
				return campaignRunDto.ChapterIndex > 0;
			}
			return false;
		}
	}

	private int MinHands
	{
		get
		{
			if (Locked.Count <= 0)
			{
				if (!FixedSeats)
				{
					return Math.Max(1, (from s in SeatViews
						where s.HasMember
						select s.SeatNumber).DefaultIfEmpty(1).Max());
				}
				return SeatViews.Count;
			}
			return Locked.Count;
		}
	}

	private string? TableBlocker
	{
		get
		{
			List<CampaignSeatDto> seatViews = SeatViews;
			if (seatViews.Count < 2)
			{
				return "Nobody else holds a seat yet. Invite friends below, or play solo or multi-handed on this screen.";
			}
			List<int> list = (from s in seatViews
				where s.SeatNumber > 1 && !s.HasMember
				select s.SeatNumber).ToList();
			if (list.Count != 0)
			{
				return string.Join(", ", list.Select((int n) => SeatName(n))) + " " + ((list.Count == 1) ? "has" : "have") + " nobody to play at a table. Invite someone to take it, or play here.";
			}
			return null;
		}
	}

	private List<CampaignLogEntryDto> VisibleLog => run?.Log.Where((CampaignLogEntryDto e) => !e.Key.EndsWith("Offer") && !e.Key.EndsWith("Track") && !e.Key.EndsWith("Dossier") && !e.Key.EndsWith("Map") && !e.Key.EndsWith("Missions")).ToList() ?? new List<CampaignLogEntryDto>();

	private List<(string Label, TrackView View)> Tracks
	{
		get
		{
			List<(string, TrackView)> list = new List<(string, TrackView)>();
			foreach (CampaignLogEntryDto item in run?.Log.Where((CampaignLogEntryDto e) => e.Key.EndsWith("Track") && e.Seat.GetValueOrDefault() == 0) ?? Enumerable.Empty<CampaignLogEntryDto>())
			{
				try
				{
					TrackView trackView = JsonSerializer.Deserialize<TrackView>(item.Value);
					if (trackView != null)
					{
						list.Add((item.Label ?? Humanize(item.Key), trackView));
					}
				}
				catch
				{
				}
			}
			return list;
		}
	}

	private List<(string Label, MapView View)> Maps
	{
		get
		{
			List<(string, MapView)> list = new List<(string, MapView)>();
			foreach (CampaignLogEntryDto item in run?.Log.Where((CampaignLogEntryDto e) => e.Key.EndsWith("Map") && e.Seat.GetValueOrDefault() == 0) ?? Enumerable.Empty<CampaignLogEntryDto>())
			{
				try
				{
					MapView mapView = JsonSerializer.Deserialize<MapView>(item.Value);
					if (mapView != null)
					{
						list.Add((item.Label ?? Humanize(item.Key), mapView));
					}
				}
				catch
				{
				}
			}
			return list;
		}
	}

	private List<(string Label, MissionsView View)> MissionPanels
	{
		get
		{
			List<(string, MissionsView)> list = new List<(string, MissionsView)>();
			foreach (CampaignLogEntryDto item in run?.Log.Where((CampaignLogEntryDto e) => e.Key.EndsWith("Missions") && e.Seat.GetValueOrDefault() == 0) ?? Enumerable.Empty<CampaignLogEntryDto>())
			{
				try
				{
					MissionsView missionsView = JsonSerializer.Deserialize<MissionsView>(item.Value);
					if (missionsView != null)
					{
						list.Add((item.Label ?? Humanize(item.Key), missionsView));
					}
				}
				catch
				{
				}
			}
			return list;
		}
	}

	private List<(string Label, DossierView View)> Dossiers
	{
		get
		{
			List<(string, DossierView)> list = new List<(string, DossierView)>();
			foreach (CampaignLogEntryDto item in run?.Log.Where((CampaignLogEntryDto e) => e.Key.EndsWith("Dossier") && e.Seat.GetValueOrDefault() == 0) ?? Enumerable.Empty<CampaignLogEntryDto>())
			{
				try
				{
					DossierView dossierView = JsonSerializer.Deserialize<DossierView>(item.Value);
					if (dossierView != null)
					{
						list.Add((item.Label ?? Humanize(item.Key), dossierView));
					}
				}
				catch
				{
				}
			}
			return list;
		}
	}

	private string HandsQuery
	{
		get
		{
			if (Locked.Count != 0 || tableMode || launchSeats.Count <= 1)
			{
				return "";
			}
			return $"?hands={launchSeats.Count}";
		}
	}

	private string InviteLink => Navigation.BaseUri + "campaigns/join/" + run?.InviteCode;

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private SupportTracker Support { get; set; }

	[Inject]
	private IGameApiService GameApi { get; set; }

	[Inject]
	private GameHubService Hub { get; set; }

	[Inject]
	private RecentDecksService Recents { get; set; }

	[Inject]
	private AuthenticationStateProvider AuthState { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(2, RunTitle ?? "Campaign");
			renderTreeBuilder.AddContent(3, " - Marvel Champions");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(4, "\n\n\n");
		__builder.OpenElement(5, "div");
		__builder.AddAttribute(6, "class", "page");
		__builder.OpenElement(7, "div");
		__builder.AddAttribute(8, "class", "page__inner cmp crun");
		__builder.OpenElement(9, "a");
		__builder.AddAttribute(10, "class", "cmp__back t-label");
		__builder.AddAttribute(11, "href", "/campaigns");
		__builder.OpenComponent<Glyph>(12);
		__builder.AddComponentParameter(13, "Name", "chevron-right");
		__builder.AddComponentParameter(14, "Size", RuntimeHelpers.TypeCheck(14));
		__builder.AddComponentParameter(15, "Class", "cmp__backicon");
		__builder.CloseComponent();
		__builder.AddContent(16, " Campaigns");
		__builder.CloseElement();
		if (!loaded)
		{
			__builder.AddMarkupContent(17, "<p class=\"t-prose t-ink-3\">Loading…</p>");
		}
		else if (!isAuthenticated)
		{
			__builder.AddMarkupContent(18, "<p class=\"t-prose\">Campaigns save your progress, so you need an account to play one.</p>\n      ");
			__builder.OpenElement(19, "div");
			__builder.AddAttribute(20, "style", "margin-top:var(--s-4)");
			__builder.OpenComponent<Button>(21);
			__builder.AddComponentParameter(22, "Href", RuntimeHelpers.TypeCheck(LoginHref));
			__builder.AddComponentParameter(23, "Weight", "primary");
			__builder.AddAttribute(24, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(25, "Sign in");
			}));
			__builder.CloseComponent();
			__builder.CloseElement();
		}
		else if (interlude == null || run == null)
		{
			__builder.OpenElement(26, "p");
			__builder.AddAttribute(27, "class", "t-prose t-ink-3");
			__builder.AddContent(28, error ?? "That campaign run could not be found.");
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(29, "header");
			__builder.AddAttribute(30, "class", "cmp__head");
			__builder.OpenElement(31, "div");
			__builder.AddAttribute(32, "class", "page__eyebrow");
			__builder.AddContent(33, detail?.Title ?? run.CampaignTitle);
			__builder.CloseElement();
			__builder.AddMarkupContent(34, "\n        ");
			__builder.OpenElement(35, "h1");
			__builder.AddAttribute(36, "class", "page__title");
			__builder.AddContent(37, RunTitle);
			__builder.CloseElement();
			__builder.AddMarkupContent(38, "\n        ");
			__builder.OpenElement(39, "div");
			__builder.AddAttribute(40, "class", "crun__meta t-small t-ink-3");
			__builder.OpenElement(41, "span");
			__builder.AddAttribute(42, "class", "crun__status crun__status--" + run.Status.ToLowerInvariant());
			__builder.AddContent(43, StatusLabel(run.Status));
			__builder.CloseElement();
			if (run.IsPractice)
			{
				__builder.AddMarkupContent(44, "<span title=\"Nothing played in this run counts for XP, records, the art wall or nameplates.\">Practice</span>");
			}
			if (run.IsExpert)
			{
				__builder.AddMarkupContent(45, "<span>Expert campaign</span>");
			}
			__builder.OpenElement(46, "span");
			__builder.AddContent(47, DifficultyLabel(run.StandardTier, run.ExpertTier));
			__builder.CloseElement();
			__builder.AddMarkupContent(48, "\n          ");
			__builder.OpenElement(49, "span");
			__builder.AddContent(50, "Hosted by ");
			__builder.AddContent(51, run.IsHost ? "you" : run.HostName);
			__builder.CloseElement();
			__builder.CloseElement();
			if (detail != null)
			{
				__builder.OpenElement(52, "p");
				__builder.AddAttribute(53, "class", "cmp__credit t-small t-ink-3");
				if (detail.IsOfficial)
				{
					__builder.OpenElement(54, "span");
					__builder.AddMarkupContent(55, "Official campaign · ");
					__builder.AddContent(56, detail.BoxName);
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(57, "span");
					__builder.AddContent(58, "By ");
					__builder.OpenElement(59, "b");
					__builder.AddContent(60, detail.Creator);
					__builder.CloseElement();
					__builder.AddMarkupContent(61, " — ");
					__builder.OpenElement(62, "a");
					__builder.AddAttribute(63, "href", detail.OriginUrl);
					__builder.AddAttribute(64, "target", "_blank");
					__builder.AddAttribute(65, "rel", "noopener noreferrer");
					__builder.AddContent(66, detail.Origin);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(actionError))
			{
				__builder.OpenElement(67, "p");
				__builder.AddAttribute(68, "class", "crun__err t-small");
				__builder.AddAttribute(69, "role", "alert");
				__builder.AddContent(70, actionError);
				__builder.CloseElement();
			}
			if (detail != null && detail.Chapters.Count > 0)
			{
				__builder.OpenElement(71, "ol");
				__builder.AddAttribute(72, "class", "crun__map");
				__builder.AddAttribute(73, "aria-label", "Chapters");
				foreach (CampaignChapterDto chapter in detail.Chapters)
				{
					__builder.OpenElement(74, "li");
					__builder.AddAttribute(75, "class", "crun__mapstep " + MapClass(chapter));
					__builder.OpenElement(76, "span");
					__builder.AddAttribute(77, "class", "crun__pip");
					__builder.AddAttribute(78, "aria-hidden", "true");
					__builder.AddContent(79, chapter.IsComplete ? "✓" : chapter.Number.ToString());
					__builder.CloseElement();
					__builder.AddMarkupContent(80, "\n              ");
					__builder.OpenElement(81, "span");
					__builder.AddAttribute(82, "class", "crun__mapname t-small");
					__builder.AddContent(83, chapter.Title);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			if (run.Status == "Won")
			{
				__builder.OpenComponent<Panel>(84);
				__builder.AddComponentParameter(85, "Title", "Campaign won");
				__builder.AddComponentParameter(86, "Class", "crun__done");
				__builder.AddAttribute(87, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.OpenElement(88, "p");
					renderTreeBuilder.AddAttribute(89, "class", "t-prose");
					renderTreeBuilder.AddContent(90, run.IsExpert ? "You finished the campaign on its expert rules." : "You finished the campaign.");
					renderTreeBuilder.AddMarkupContent(91, "\n            The log below is the record of how it went.\n          ");
					renderTreeBuilder.CloseElement();
					if (interlude.Rewards.Count > 0)
					{
						renderTreeBuilder.OpenElement(92, "ul");
						renderTreeBuilder.AddAttribute(93, "class", "crun__rewards t-small");
						foreach (CampaignRewardDto reward in interlude.Rewards)
						{
							renderTreeBuilder.OpenElement(94, "li");
							renderTreeBuilder.OpenElement(95, "b");
							renderTreeBuilder.AddContent(96, (reward.Tier == "mythic") ? "Mythic:" : "Heroic:");
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.AddContent(97, " ");
							renderTreeBuilder.AddContent(98, reward.Condition);
							renderTreeBuilder.AddMarkupContent(99, "\n                  ");
							renderTreeBuilder.OpenElement(100, "span");
							renderTreeBuilder.AddAttribute(101, "class", reward.Earned ? "crun__earned" : "t-ink-3");
							renderTreeBuilder.AddContent(102, reward.Earned ? "On your wall" : "Not earned");
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.CloseElement();
						}
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.AddMarkupContent(103, "\n            ");
						renderTreeBuilder.AddMarkupContent(104, "<p class=\"t-small\"><a href=\"/wall\">See the wall</a></p>");
					}
					if (showSupport)
					{
						renderTreeBuilder.OpenElement(105, "p");
						renderTreeBuilder.AddAttribute(106, "class", "crun__support t-small t-ink-3");
						renderTreeBuilder.AddMarkupContent(107, "\n              Enjoying the app? ");
						renderTreeBuilder.OpenElement(108, "a");
						renderTreeBuilder.AddAttribute(109, "href", "#");
						renderTreeBuilder.AddAttribute(110, "target", "_blank");
						renderTreeBuilder.AddAttribute(111, "rel", "noopener");
						renderTreeBuilder.AddAttribute(112, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)SupportClicked));
						renderTreeBuilder.AddContent(113, "Support continued development.");
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.CloseElement();
					}
				}));
				__builder.CloseComponent();
			}
			else if (run.Status == "Lost")
			{
				__builder.OpenComponent<Panel>(114);
				__builder.AddComponentParameter(115, "Title", "Campaign over");
				__builder.AddComponentParameter(116, "Class", "crun__done");
				__builder.AddAttribute(117, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddMarkupContent(118, "<p class=\"t-prose\">The campaign ended in defeat. The log below is kept.</p>");
				}));
				__builder.CloseComponent();
			}
			else if (run.Status == "Abandoned")
			{
				__builder.OpenComponent<Panel>(119);
				__builder.AddComponentParameter(120, "Title", "Abandoned");
				__builder.AddComponentParameter(121, "Class", "crun__done");
				__builder.AddAttribute(122, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddMarkupContent(123, "<p class=\"t-prose\">This run was abandoned and can't be played any further. Its log is kept below.</p>");
					if (run.IsHost)
					{
						if (!confirmDelete)
						{
							renderTreeBuilder.OpenElement(124, "button");
							renderTreeBuilder.AddAttribute(125, "type", "button");
							renderTreeBuilder.AddAttribute(126, "class", "t-small t-ink-3");
							renderTreeBuilder.AddAttribute(127, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
							{
								confirmDelete = true;
							}));
							renderTreeBuilder.AddContent(128, "Delete this run");
							renderTreeBuilder.CloseElement();
						}
						else
						{
							renderTreeBuilder.AddMarkupContent(129, "<p class=\"t-small\">\n                Deleting removes this run and its campaign log for good. Games you played in it stay\n                in your game history.\n              </p>\n              ");
							renderTreeBuilder.OpenComponent<Button>(130);
							renderTreeBuilder.AddComponentParameter(131, "Weight", "danger");
							renderTreeBuilder.AddComponentParameter(132, "Size", "sm");
							renderTreeBuilder.AddComponentParameter(133, "Disabled", RuntimeHelpers.TypeCheck(busy));
							renderTreeBuilder.AddComponentParameter(134, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)DeleteRun)));
							renderTreeBuilder.AddAttribute(135, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
							{
								renderTreeBuilder2.AddContent(136, "Delete it");
							}));
							renderTreeBuilder.CloseComponent();
							renderTreeBuilder.AddMarkupContent(137, "\n              ");
							renderTreeBuilder.OpenComponent<Button>(138);
							renderTreeBuilder.AddComponentParameter(139, "Weight", "quiet");
							renderTreeBuilder.AddComponentParameter(140, "Size", "sm");
							renderTreeBuilder.AddComponentParameter(141, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
							{
								confirmDelete = false;
							})));
							renderTreeBuilder.AddAttribute(142, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
							{
								renderTreeBuilder2.AddContent(143, "Keep it");
							}));
							renderTreeBuilder.CloseComponent();
						}
					}
				}));
				__builder.CloseComponent();
			}
			CampaignChapterResultDto last = run.LastResult;
			if (last != null)
			{
				__builder.OpenComponent<Panel>(144);
				__builder.AddComponentParameter(145, "Title", RuntimeHelpers.TypeCheck("Last chapter: " + last.ChapterTitle));
				__builder.AddComponentParameter(146, "Class", "crun__last");
				__builder.AddAttribute(147, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.OpenElement(148, "p");
					renderTreeBuilder.AddAttribute(149, "class", "t-prose");
					renderTreeBuilder.OpenElement(150, "b");
					renderTreeBuilder.AddAttribute(151, "class", last.Won ? "crun__won" : "crun__lost");
					renderTreeBuilder.AddContent(152, last.Won ? "Victory" : "Defeat");
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.AddMarkupContent(153, "\n            ");
					renderTreeBuilder.OpenElement(154, "span");
					renderTreeBuilder.AddAttribute(155, "class", "t-ink-2");
					renderTreeBuilder.AddMarkupContent(156, " · ");
					renderTreeBuilder.AddContent(157, OutcomeLabel(last.Outcome));
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.CloseElement();
					if (ShownChanges(last).Count > 0)
					{
						renderTreeBuilder.OpenElement(158, "ul");
						renderTreeBuilder.AddAttribute(159, "class", "crun__changes t-small");
						foreach (CampaignLogChangeDto item in ShownChanges(last))
						{
							renderTreeBuilder.OpenElement(160, "li");
							renderTreeBuilder.OpenElement(161, "span");
							renderTreeBuilder.AddAttribute(162, "class", "t-ink-3");
							renderTreeBuilder.AddContent(163, item.Label ?? Humanize(item.Key));
							renderTreeBuilder.AddContent(164, SeatSuffix(item.Seat));
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.AddMarkupContent(165, "\n                  ");
							renderTreeBuilder.OpenElement(166, "span");
							if (!string.IsNullOrEmpty(item.Before))
							{
								renderTreeBuilder.OpenElement(167, "s");
								renderTreeBuilder.AddAttribute(168, "class", "t-ink-3");
								renderTreeBuilder.AddContent(169, ValueText(item.Before));
								renderTreeBuilder.CloseElement();
								renderTreeBuilder.AddMarkupContent(170, "<span class=\"t-ink-3\"> → </span>");
							}
							renderTreeBuilder.OpenElement(171, "b");
							renderTreeBuilder.AddContent(172, string.IsNullOrEmpty(item.After) ? "cleared" : ValueText(item.After));
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.CloseElement();
						}
						renderTreeBuilder.CloseElement();
					}
					if (last.DeckChanges.Count > 0)
					{
						renderTreeBuilder.OpenElement(173, "ul");
						renderTreeBuilder.AddAttribute(174, "class", "crun__changes t-small");
						foreach (CampaignDeckChangeDto deckChange in last.DeckChanges)
						{
							renderTreeBuilder.OpenElement(175, "li");
							renderTreeBuilder.OpenElement(176, "span");
							renderTreeBuilder.AddAttribute(177, "class", "t-ink-3");
							renderTreeBuilder.AddContent(178, SeatName(deckChange.Seat));
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.AddMarkupContent(179, "\n                  ");
							renderTreeBuilder.OpenElement(180, "span");
							renderTreeBuilder.OpenElement(181, "b");
							renderTreeBuilder.AddContent(182, deckChange.Card);
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.AddContent(183, " ");
							renderTreeBuilder.AddContent(184, (deckChange.Kind == "banned") ? "banned for the rest of the campaign" : "added to the deck");
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.CloseElement();
						}
						renderTreeBuilder.CloseElement();
					}
					if (ShownChanges(last).Count == 0 && last.DeckChanges.Count == 0)
					{
						renderTreeBuilder.AddMarkupContent(185, "<p class=\"t-small t-ink-3\">Nothing new was written to the campaign log.</p>");
					}
				}));
				__builder.CloseComponent();
			}
			CampaignChapterDto next = interlude.NextChapter;
			if (next != null && run.Status == "Active")
			{
				__builder.OpenComponent<Panel>(186);
				__builder.AddComponentParameter(187, "Title", RuntimeHelpers.TypeCheck($"Next: chapter {next.Number}, {next.Title}"));
				__builder.AddComponentParameter(188, "Class", "crun__next");
				__builder.AddAttribute(189, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					if (!string.IsNullOrWhiteSpace(next.Prologue))
					{
						renderTreeBuilder.OpenElement(190, "details");
						renderTreeBuilder.AddAttribute(191, "class", "chap__setup");
						renderTreeBuilder.AddMarkupContent(192, "<summary class=\"t-small\">Read the chapter's introduction</summary>\n              ");
						renderTreeBuilder.OpenElement(193, "div");
						renderTreeBuilder.AddAttribute(194, "class", "chap__prose t-ink-2");
						renderTreeBuilder.AddContent(195, Paragraphs(next.Prologue));
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.CloseElement();
					}
					renderTreeBuilder.OpenElement(196, "p");
					renderTreeBuilder.AddAttribute(197, "class", "chap__sets t-small t-ink-3");
					renderTreeBuilder.AddContent(198, Title(next.VillainName));
					renderTreeBuilder.AddContent(199, (next.ModuleNames.Count > 0) ? (" · " + string.Join(", ", next.ModuleNames.Select(Title))) : "");
					renderTreeBuilder.CloseElement();
					if (next.SetupInstructions.Count > 0)
					{
						renderTreeBuilder.AddMarkupContent(200, "<div class=\"t-label crun__sub\">Changes to the standard setup</div>\n            ");
						renderTreeBuilder.OpenElement(201, "ul");
						renderTreeBuilder.AddAttribute(202, "class", "crun__setup t-small t-ink-2");
						foreach (string setupInstruction in next.SetupInstructions)
						{
							renderTreeBuilder.OpenElement(203, "li");
							renderTreeBuilder.AddContent(204, setupInstruction);
							renderTreeBuilder.CloseElement();
						}
						renderTreeBuilder.CloseElement();
					}
				}));
				__builder.CloseComponent();
			}
			if (interlude.Choices.Count > 0 && run.Status == "Active")
			{
				__builder.OpenComponent<Panel>(205);
				__builder.AddComponentParameter(206, "Title", "Choices for the next chapter");
				__builder.AddComponentParameter(207, "Class", "crun__choices");
				__builder.AddAttribute(208, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddMarkupContent(209, "<p class=\"t-small t-ink-3\">\n            Anyone in the run can vote. The player named decides; the first player decides for the whole table.\n            Anything left undecided at launch is taken as \"nothing\".\n          </p>");
					if (interlude.ChapterInProgress)
					{
						renderTreeBuilder.AddMarkupContent(210, "<p class=\"t-small t-ink-3\">Closed while the chapter is being played.</p>");
					}
					foreach (CampaignInterludeChoiceDto choice in interlude.Choices)
					{
						CampaignInterludeChoiceDto c = choice;
						renderTreeBuilder.OpenElement(211, "div");
						renderTreeBuilder.AddAttribute(212, "class", "crun__choice");
						renderTreeBuilder.OpenElement(213, "div");
						renderTreeBuilder.AddAttribute(214, "class", "crun__choicehead");
						renderTreeBuilder.OpenElement(215, "b");
						renderTreeBuilder.AddContent(216, c.Label);
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.AddMarkupContent(217, "\n                ");
						renderTreeBuilder.OpenElement(218, "span");
						renderTreeBuilder.AddAttribute(219, "class", "t-small t-ink-3");
						renderTreeBuilder.AddContent(220, c.IsTableWide ? "Whole table" : SeatName(c.Seat));
						renderTreeBuilder.AddMarkupContent(221, " · decided by ");
						renderTreeBuilder.AddContent(222, c.YouDecide ? "you" : c.DeciderName);
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.CloseElement();
						CampaignOptionCardDto subject = c.SubjectCard;
						if (subject != null)
						{
							renderTreeBuilder.OpenElement(223, "div");
							renderTreeBuilder.AddAttribute(224, "class", "ccard__subject");
							renderTreeBuilder.OpenElement(225, "img");
							renderTreeBuilder.AddAttribute(226, "class", "ccard__thumb " + (subject.Wide ? "ccard__thumb--wide" : ""));
							renderTreeBuilder.AddAttribute(227, "src", subject.ImageUrl);
							renderTreeBuilder.AddAttribute(228, "alt", subject.Name);
							renderTreeBuilder.AddAttribute(229, "loading", "lazy");
							renderTreeBuilder.AddAttribute(230, "data-peek");
							renderTreeBuilder.AddAttribute(231, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => _peek.HoverAt(JS, e.ClientX, e.ClientY, subject.ImageUrl, subject.Name, subject.Wide)));
							renderTreeBuilder.AddAttribute(232, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
							{
								_peek.Clear();
							}));
							renderTreeBuilder.AddAttribute(233, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => _peek.BeginPress(subject.ImageUrl, subject.Name, subject.Wide, e.PointerType)));
							renderTreeBuilder.AddAttribute(234, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
							{
								_peek.EndPress();
							}));
							renderTreeBuilder.AddAttribute(235, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
							{
								_peek.EndPress();
							}));
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.AddMarkupContent(236, "\n                  ");
							renderTreeBuilder.OpenElement(237, "span");
							renderTreeBuilder.AddAttribute(238, "class", "t-small t-ink-2");
							renderTreeBuilder.AddContent(239, subject.Name);
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.CloseElement();
						}
						if (HasCards(c))
						{
							bool flag = !busy && !interlude.ChapterInProgress;
							string a = (c.YouDecide ? (c.Decision ?? "") : MyVote(c));
							List<CampaignChoiceOptionDto> list = FilteredOptions(c);
							renderTreeBuilder.OpenElement(240, "p");
							renderTreeBuilder.AddAttribute(241, "class", "t-small t-ink-3 ccard__how");
							renderTreeBuilder.AddContent(242, c.YouDecide ? "Choose a card to decide; choose it again to undo." : "Choose a card to vote for it; choose it again to take the vote back.");
							renderTreeBuilder.AddMarkupContent(243, "\n                  Hover or press and hold a card to read it.\n                ");
							renderTreeBuilder.CloseElement();
							if (c.Options.Count > 12)
							{
								List<string> list2 = FacetsOf(c, (CampaignOptionCardDto f) => f.Aspect);
								List<string> list3 = FacetsOf(c, (CampaignOptionCardDto f) => f.Type);
								renderTreeBuilder.OpenElement(244, "div");
								renderTreeBuilder.AddAttribute(245, "class", "ccard__filters");
								renderTreeBuilder.OpenElement(246, "input");
								renderTreeBuilder.AddAttribute(247, "type", "search");
								renderTreeBuilder.AddAttribute(248, "class", "field__input ccard__search");
								renderTreeBuilder.AddAttribute(249, "placeholder", "Search " + c.Options.Count + " cards by name");
								renderTreeBuilder.AddAttribute(250, "aria-label", "Search the cards");
								renderTreeBuilder.AddAttribute(251, "value", _search.GetValueOrDefault(c.Id));
								renderTreeBuilder.AddAttribute(252, "oninput", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
								{
									_search[c.Id] = e.Value?.ToString() ?? string.Empty;
								}));
								renderTreeBuilder.CloseElement();
								if (list2.Count > 1)
								{
									renderTreeBuilder.OpenElement(253, "div");
									renderTreeBuilder.AddAttribute(254, "class", "ccard__chips");
									renderTreeBuilder.AddAttribute(255, "role", "group");
									renderTreeBuilder.AddAttribute(256, "aria-label", "Aspect");
									foreach (string item2 in list2)
									{
										string aspect = item2;
										bool flag2 = _aspect.GetValueOrDefault(c.Id) == aspect;
										renderTreeBuilder.OpenElement(257, "button");
										renderTreeBuilder.AddAttribute(258, "type", "button");
										renderTreeBuilder.AddAttribute(259, "class", "ccard__chip ccard__chip--" + AspectSlug(aspect) + " " + (flag2 ? "is-on" : ""));
										renderTreeBuilder.AddAttribute(260, "aria-pressed", flag2 ? "true" : "false");
										renderTreeBuilder.AddAttribute(261, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
										{
											ToggleFacet(_aspect, c.Id, aspect);
										}));
										renderTreeBuilder.AddContent(262, aspect);
										renderTreeBuilder.CloseElement();
									}
									renderTreeBuilder.CloseElement();
								}
								if (list3.Count > 1)
								{
									renderTreeBuilder.OpenElement(263, "div");
									renderTreeBuilder.AddAttribute(264, "class", "ccard__chips");
									renderTreeBuilder.AddAttribute(265, "role", "group");
									renderTreeBuilder.AddAttribute(266, "aria-label", "Card type");
									foreach (string item3 in list3)
									{
										string type = item3;
										bool flag3 = _type.GetValueOrDefault(c.Id) == type;
										renderTreeBuilder.OpenElement(267, "button");
										renderTreeBuilder.AddAttribute(268, "type", "button");
										renderTreeBuilder.AddAttribute(269, "class", "ccard__chip " + (flag3 ? "is-on" : ""));
										renderTreeBuilder.AddAttribute(270, "aria-pressed", flag3 ? "true" : "false");
										renderTreeBuilder.AddAttribute(271, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
										{
											ToggleFacet(_type, c.Id, type);
										}));
										renderTreeBuilder.AddContent(272, type);
										renderTreeBuilder.CloseElement();
									}
									renderTreeBuilder.CloseElement();
								}
								renderTreeBuilder.OpenElement(273, "span");
								renderTreeBuilder.AddAttribute(274, "class", "t-small t-ink-3");
								renderTreeBuilder.AddContent(275, (list.Count == c.Options.Count) ? $"{c.Options.Count} cards" : $"{list.Count} of {c.Options.Count} cards");
								renderTreeBuilder.CloseElement();
								renderTreeBuilder.CloseElement();
							}
							renderTreeBuilder.OpenElement(276, "div");
							renderTreeBuilder.AddAttribute(277, "class", "ccard__grid " + ((c.Options.Count > 12) ? "ccard__grid--scroll" : ""));
							foreach (CampaignChoiceOptionDto item4 in list)
							{
								CampaignChoiceOptionDto o = item4;
								CampaignOptionCardDto face = o.Cards.FirstOrDefault();
								bool picked = SameValue(a, o.Value);
								bool flag4 = c.Decision != null && SameValue(c.Decision, o.Value);
								List<CampaignVoteDto> list4 = c.Votes.Where((CampaignVoteDto v) => SameValue(v.Value, o.Value)).ToList();
								renderTreeBuilder.OpenElement(278, "div");
								string[] array = new string[6]
								{
									"ccard ",
									flag4 ? "is-decided" : "",
									" ",
									picked ? "is-mine" : "",
									" ",
									null
								};
								CampaignOptionCardDto campaignOptionCardDto = face;
								array[5] = ((campaignOptionCardDto != null && campaignOptionCardDto.Wide) ? "ccard--wide" : "");
								renderTreeBuilder.AddAttribute(279, "class", string.Concat(array));
								renderTreeBuilder.SetKey(o.Value);
								renderTreeBuilder.OpenElement(280, "button");
								renderTreeBuilder.AddAttribute(281, "type", "button");
								renderTreeBuilder.AddAttribute(282, "class", "ccard__pick");
								renderTreeBuilder.AddAttribute(283, "disabled", !flag);
								renderTreeBuilder.AddAttribute(284, "aria-pressed", picked ? "true" : "false");
								renderTreeBuilder.AddAttribute(285, "title", o.Label);
								renderTreeBuilder.AddAttribute(286, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => TapOption(c, o, picked)));
								if (face != null)
								{
									renderTreeBuilder.OpenElement(287, "img");
									renderTreeBuilder.AddAttribute(288, "class", "ccard__art");
									renderTreeBuilder.AddAttribute(289, "src", face.ImageUrl);
									renderTreeBuilder.AddAttribute(290, "alt", face.Name);
									renderTreeBuilder.AddAttribute(291, "loading", "lazy");
									renderTreeBuilder.AddAttribute(292, "data-peek");
									renderTreeBuilder.AddAttribute(293, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => _peek.HoverAt(JS, e.ClientX, e.ClientY, face.ImageUrl, face.Name, face.Wide)));
									renderTreeBuilder.AddAttribute(294, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
									{
										_peek.Clear();
									}));
									renderTreeBuilder.AddAttribute(295, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => _peek.BeginPress(face.ImageUrl, face.Name, face.Wide, e.PointerType)));
									renderTreeBuilder.AddAttribute(296, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
									{
										_peek.EndPress();
									}));
									renderTreeBuilder.AddAttribute(297, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
									{
										_peek.EndPress();
									}));
									renderTreeBuilder.CloseElement();
									renderTreeBuilder.AddMarkupContent(298, "\n                          ");
									renderTreeBuilder.OpenElement(299, "span");
									renderTreeBuilder.AddAttribute(300, "class", "ccard__name");
									renderTreeBuilder.AddContent(301, TileName(o, face));
									renderTreeBuilder.CloseElement();
								}
								else
								{
									renderTreeBuilder.OpenElement(302, "span");
									renderTreeBuilder.AddAttribute(303, "class", "ccard__text");
									renderTreeBuilder.AddContent(304, o.Label);
									renderTreeBuilder.CloseElement();
								}
								renderTreeBuilder.CloseElement();
								if (o.Cards.Count > 1)
								{
									renderTreeBuilder.OpenElement(305, "div");
									renderTreeBuilder.AddAttribute(306, "class", "ccard__more");
									foreach (CampaignOptionCardDto item5 in o.Cards.Skip(1))
									{
										CampaignOptionCardDto x = item5;
										renderTreeBuilder.OpenElement(307, "img");
										renderTreeBuilder.AddAttribute(308, "class", "ccard__thumb " + (x.Wide ? "ccard__thumb--wide" : ""));
										renderTreeBuilder.AddAttribute(309, "src", x.ImageUrl);
										renderTreeBuilder.AddAttribute(310, "alt", x.Caption ?? x.Name);
										renderTreeBuilder.AddAttribute(311, "title", (x.Caption == null) ? x.Name : (x.Caption + ": " + x.Name));
										renderTreeBuilder.AddAttribute(312, "loading", "lazy");
										renderTreeBuilder.AddAttribute(313, "data-peek");
										renderTreeBuilder.AddAttribute(314, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => _peek.HoverAt(JS, e.ClientX, e.ClientY, x.ImageUrl, x.Name, x.Wide)));
										renderTreeBuilder.AddAttribute(315, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
										{
											_peek.Clear();
										}));
										renderTreeBuilder.AddAttribute(316, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => _peek.BeginPress(x.ImageUrl, x.Name, x.Wide, e.PointerType)));
										renderTreeBuilder.AddAttribute(317, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
										{
											_peek.EndPress();
										}));
										renderTreeBuilder.AddAttribute(318, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
										{
											_peek.EndPress();
										}));
										renderTreeBuilder.CloseElement();
									}
									renderTreeBuilder.CloseElement();
								}
								if (flag4 || list4.Count > 0)
								{
									renderTreeBuilder.OpenElement(319, "div");
									renderTreeBuilder.AddAttribute(320, "class", "ccard__tags");
									if (flag4)
									{
										renderTreeBuilder.AddMarkupContent(321, "<span class=\"ccard__tag ccard__tag--decided\">Decided</span>");
									}
									if (list4.Count > 0)
									{
										renderTreeBuilder.OpenElement(322, "span");
										renderTreeBuilder.AddAttribute(323, "class", "ccard__tag");
										renderTreeBuilder.AddAttribute(324, "title", string.Join(", ", list4.Select((CampaignVoteDto v) => (!v.IsYou) ? v.Name : "you")));
										renderTreeBuilder.AddContent(325, list4.Count);
										renderTreeBuilder.AddContent(326, " vote");
										renderTreeBuilder.AddContent(327, (list4.Count == 1) ? "" : "s");
										renderTreeBuilder.AddContent(328, list4.Any((CampaignVoteDto v) => v.IsYou) ? " (yours)" : "");
										renderTreeBuilder.CloseElement();
									}
									renderTreeBuilder.CloseElement();
								}
								renderTreeBuilder.CloseElement();
							}
							if (list.Count == 0)
							{
								renderTreeBuilder.AddMarkupContent(329, "<p class=\"t-small t-ink-3\">No card matches.</p>");
							}
							renderTreeBuilder.CloseElement();
						}
						else
						{
							renderTreeBuilder.OpenElement(330, "div");
							renderTreeBuilder.AddAttribute(331, "class", "crun__choicerow");
							if (c.YouDecide)
							{
								renderTreeBuilder.OpenElement(332, "label");
								renderTreeBuilder.AddAttribute(333, "class", "field crun__pick");
								renderTreeBuilder.AddMarkupContent(334, "<span class=\"t-label\">Your decision</span>\n                    ");
								renderTreeBuilder.OpenElement(335, "select");
								renderTreeBuilder.AddAttribute(336, "class", "field__input");
								renderTreeBuilder.AddAttribute(337, "value", c.Decision ?? "");
								renderTreeBuilder.AddAttribute(338, "disabled", busy || interlude.ChapterInProgress);
								renderTreeBuilder.AddAttribute(339, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) => Decide(c, e.Value?.ToString())));
								renderTreeBuilder.OpenElement(340, "option");
								renderTreeBuilder.AddAttribute(341, "value");
								renderTreeBuilder.AddContent(342, "Not decided");
								renderTreeBuilder.CloseElement();
								foreach (CampaignChoiceOptionDto option in c.Options)
								{
									renderTreeBuilder.OpenElement(343, "option");
									renderTreeBuilder.AddAttribute(344, "value", option.Value);
									renderTreeBuilder.AddContent(345, option.Label);
									renderTreeBuilder.CloseElement();
								}
								renderTreeBuilder.CloseElement();
								renderTreeBuilder.CloseElement();
							}
							else
							{
								renderTreeBuilder.OpenElement(346, "label");
								renderTreeBuilder.AddAttribute(347, "class", "field crun__pick");
								renderTreeBuilder.AddMarkupContent(348, "<span class=\"t-label\">Your vote</span>\n                    ");
								renderTreeBuilder.OpenElement(349, "select");
								renderTreeBuilder.AddAttribute(350, "class", "field__input");
								renderTreeBuilder.AddAttribute(351, "value", MyVote(c));
								renderTreeBuilder.AddAttribute(352, "disabled", busy || interlude.ChapterInProgress);
								renderTreeBuilder.AddAttribute(353, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) => Vote(c, e.Value?.ToString())));
								renderTreeBuilder.OpenElement(354, "option");
								renderTreeBuilder.AddAttribute(355, "value");
								renderTreeBuilder.AddContent(356, "No vote");
								renderTreeBuilder.CloseElement();
								foreach (CampaignChoiceOptionDto option2 in c.Options)
								{
									renderTreeBuilder.OpenElement(357, "option");
									renderTreeBuilder.AddAttribute(358, "value", option2.Value);
									renderTreeBuilder.AddContent(359, option2.Label);
									renderTreeBuilder.CloseElement();
								}
								renderTreeBuilder.CloseElement();
								renderTreeBuilder.CloseElement();
							}
							renderTreeBuilder.CloseElement();
						}
						renderTreeBuilder.OpenElement(360, "p");
						renderTreeBuilder.AddAttribute(361, "class", "t-small crun__decided");
						if (c.Decision != null)
						{
							renderTreeBuilder.OpenElement(362, "span");
							renderTreeBuilder.AddContent(363, "Decided: ");
							renderTreeBuilder.OpenElement(364, "b");
							renderTreeBuilder.AddContent(365, OptionLabel(c, c.Decision));
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.CloseElement();
						}
						else
						{
							renderTreeBuilder.AddMarkupContent(366, "<span class=\"t-ink-3\">Not decided yet.</span>");
						}
						renderTreeBuilder.CloseElement();
						if (c.Votes.Count > 0)
						{
							renderTreeBuilder.OpenElement(367, "p");
							renderTreeBuilder.AddAttribute(368, "class", "t-small t-ink-3");
							renderTreeBuilder.AddMarkupContent(369, "\n                  Votes: ");
							renderTreeBuilder.AddContent(370, string.Join(" · ", c.Votes.Select((CampaignVoteDto v) => (v.IsYou ? "you" : v.Name) + ": " + OptionLabel(c, v.Value))));
							renderTreeBuilder.CloseElement();
						}
						renderTreeBuilder.CloseElement();
					}
				}));
				__builder.CloseComponent();
			}
			CampaignMarketDto market = interlude.Market;
			if (market != null && run.Status == "Active")
			{
				__builder.OpenComponent<Panel>(371);
				__builder.AddComponentParameter(372, "Title", "The Market");
				__builder.AddComponentParameter(373, "Class", "crun__choices");
				__builder.AddAttribute(374, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddMarkupContent(375, "<p class=\"t-small t-ink-3\">\n            Spend units on Market cards between scenarios. A card joins that player's deck for the rest of the campaign and does\n            not count toward deck size. The group can own only one copy of each card. A card bought since the last scenario can\n            be returned until the next scenario is won.\n          </p>");
					if (!market.Open)
					{
						renderTreeBuilder.OpenElement(376, "p");
						renderTreeBuilder.AddAttribute(377, "class", "t-small t-ink-3");
						renderTreeBuilder.AddContent(378, market.ClosedReason);
						renderTreeBuilder.CloseElement();
					}
					foreach (CampaignMarketSeatDto seat2 in market.Seats)
					{
						CampaignMarketSeatDto ms = seat2;
						List<CampaignMarketCardDto> list = (from c in market.Cards
							where !c.OwnedBySeat.HasValue && c.UnitCost <= ms.Units
							orderby c.UnitCost, c.Name
							select c).ToList();
						renderTreeBuilder.OpenElement(379, "div");
						renderTreeBuilder.AddAttribute(380, "class", "crun__choice");
						renderTreeBuilder.OpenElement(381, "div");
						renderTreeBuilder.AddAttribute(382, "class", "crun__choicehead");
						renderTreeBuilder.OpenElement(383, "b");
						renderTreeBuilder.AddContent(384, SeatName(ms.Seat));
						renderTreeBuilder.AddMarkupContent(385, " · ");
						renderTreeBuilder.AddContent(386, ms.Units);
						renderTreeBuilder.AddContent(387, " unit");
						renderTreeBuilder.AddContent(388, (ms.Units == 1) ? "" : "s");
						renderTreeBuilder.CloseElement();
						if (ms.Owned.Count > 0)
						{
							renderTreeBuilder.OpenElement(389, "span");
							renderTreeBuilder.AddAttribute(390, "class", "t-small t-ink-2");
							renderTreeBuilder.AddMarkupContent(391, "\n                    Market cards:\n");
							foreach (string item6 in ms.Owned)
							{
								string owned = item6;
								renderTreeBuilder.OpenElement(392, "span");
								renderTreeBuilder.AddContent(393, MarketCardName(market, owned));
								if (ms.CanAct && market.Open && ms.Returnable.Contains(owned))
								{
									renderTreeBuilder.OpenElement(394, "button");
									renderTreeBuilder.AddAttribute(395, "type", "button");
									renderTreeBuilder.AddAttribute(396, "class", "chap__seatdrop t-small");
									renderTreeBuilder.AddAttribute(397, "disabled", busy);
									renderTreeBuilder.AddAttribute(398, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SendMarket(ms.Seat, "return", owned)));
									renderTreeBuilder.AddContent(399, "Return");
									renderTreeBuilder.CloseElement();
								}
								renderTreeBuilder.CloseElement();
							}
							renderTreeBuilder.CloseElement();
						}
						renderTreeBuilder.CloseElement();
						if (market.HealOffered && (ms.RemainingHitPoints.HasValue || ms.HealPaid))
						{
							renderTreeBuilder.OpenElement(400, "p");
							renderTreeBuilder.AddAttribute(401, "class", "t-small");
							renderTreeBuilder.OpenElement(402, "span");
							renderTreeBuilder.AddAttribute(403, "class", "t-ink-3");
							renderTreeBuilder.AddContent(404, "Hit points: ");
							renderTreeBuilder.AddContent(405, ms.RemainingHitPoints?.ToString() ?? "?");
							renderTreeBuilder.AddContent(406, " of ");
							renderTreeBuilder.AddContent(407, ms.PrintedHitPoints?.ToString() ?? "?");
							renderTreeBuilder.AddContent(408, ".");
							renderTreeBuilder.CloseElement();
							if (ms.HealPaid)
							{
								renderTreeBuilder.AddMarkupContent(409, "<span> Heals to printed hit points before the next scenario (1 unit paid).</span>");
								if (ms.CanAct && market.Open)
								{
									renderTreeBuilder.OpenElement(410, "button");
									renderTreeBuilder.AddAttribute(411, "type", "button");
									renderTreeBuilder.AddAttribute(412, "class", "chap__seatdrop t-small");
									renderTreeBuilder.AddAttribute(413, "disabled", busy);
									renderTreeBuilder.AddAttribute(414, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SendMarket(ms.Seat, "unheal", null)));
									renderTreeBuilder.AddContent(415, "Undo");
									renderTreeBuilder.CloseElement();
								}
							}
							else if (ms.CanHeal && ms.CanAct && market.Open && ms.Units >= 1)
							{
								renderTreeBuilder.OpenElement(416, "button");
								renderTreeBuilder.AddAttribute(417, "type", "button");
								renderTreeBuilder.AddAttribute(418, "class", "chap__seatdrop t-small");
								renderTreeBuilder.AddAttribute(419, "disabled", busy);
								renderTreeBuilder.AddAttribute(420, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SendMarket(ms.Seat, "heal", null)));
								renderTreeBuilder.AddContent(421, "Pay 1 unit to heal to printed hit points");
								renderTreeBuilder.CloseElement();
							}
							renderTreeBuilder.CloseElement();
						}
						if (ms.CanAct && market.Open)
						{
							if (list.Count == 0)
							{
								renderTreeBuilder.OpenElement(422, "p");
								renderTreeBuilder.AddAttribute(423, "class", "t-small t-ink-3");
								renderTreeBuilder.AddContent(424, "Nothing in The Market is affordable for ");
								renderTreeBuilder.AddContent(425, SeatName(ms.Seat));
								renderTreeBuilder.AddContent(426, " right now.");
								renderTreeBuilder.CloseElement();
							}
							else
							{
								string pickedCode = marketPicks.GetValueOrDefault(ms.Seat);
								CampaignMarketCardDto pickedCard = list.FirstOrDefault((CampaignMarketCardDto x) => x.Code == pickedCode);
								renderTreeBuilder.OpenElement(427, "p");
								renderTreeBuilder.AddAttribute(428, "class", "t-small t-ink-3 ccard__how");
								renderTreeBuilder.AddContent(429, "Choose a card ");
								renderTreeBuilder.AddContent(430, SeatName(ms.Seat));
								renderTreeBuilder.AddContent(431, " can afford, then buy it. Hover or press and hold a card to read it.");
								renderTreeBuilder.CloseElement();
								renderTreeBuilder.AddMarkupContent(432, "\n                  ");
								renderTreeBuilder.OpenElement(433, "div");
								renderTreeBuilder.AddAttribute(434, "class", "ccard__grid " + ((list.Count > 12) ? "ccard__grid--scroll" : ""));
								foreach (CampaignMarketCardDto item7 in list)
								{
									CampaignMarketCardDto mc = item7;
									bool flag = mc.Code == pickedCode;
									renderTreeBuilder.OpenElement(435, "div");
									renderTreeBuilder.AddAttribute(436, "class", "ccard " + (flag ? "is-decided" : ""));
									renderTreeBuilder.SetKey(mc.Code);
									renderTreeBuilder.OpenElement(437, "button");
									renderTreeBuilder.AddAttribute(438, "type", "button");
									renderTreeBuilder.AddAttribute(439, "class", "ccard__pick");
									renderTreeBuilder.AddAttribute(440, "disabled", busy);
									renderTreeBuilder.AddAttribute(441, "aria-pressed", flag ? "true" : "false");
									renderTreeBuilder.AddAttribute(442, "title", mc.Name);
									renderTreeBuilder.AddAttribute(443, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
									{
										PickMarketCard(ms.Seat, mc.Code);
									}));
									if (!string.IsNullOrEmpty(mc.ImageUrl))
									{
										renderTreeBuilder.OpenElement(444, "img");
										renderTreeBuilder.AddAttribute(445, "class", "ccard__art");
										renderTreeBuilder.AddAttribute(446, "src", mc.ImageUrl);
										renderTreeBuilder.AddAttribute(447, "alt", mc.Name);
										renderTreeBuilder.AddAttribute(448, "loading", "lazy");
										renderTreeBuilder.AddAttribute(449, "data-peek");
										renderTreeBuilder.AddAttribute(450, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => _peek.HoverAt(JS, e.ClientX, e.ClientY, mc.ImageUrl, mc.Name, wide: false)));
										renderTreeBuilder.AddAttribute(451, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
										{
											_peek.Clear();
										}));
										renderTreeBuilder.AddAttribute(452, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => _peek.BeginPress(mc.ImageUrl, mc.Name, wide: false, e.PointerType)));
										renderTreeBuilder.AddAttribute(453, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
										{
											_peek.EndPress();
										}));
										renderTreeBuilder.AddAttribute(454, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
										{
											_peek.EndPress();
										}));
										renderTreeBuilder.CloseElement();
									}
									else
									{
										renderTreeBuilder.OpenElement(455, "span");
										renderTreeBuilder.AddAttribute(456, "class", "ccard__text");
										renderTreeBuilder.AddContent(457, mc.Name);
										renderTreeBuilder.CloseElement();
									}
									renderTreeBuilder.OpenElement(458, "span");
									renderTreeBuilder.AddAttribute(459, "class", "ccard__name");
									renderTreeBuilder.AddContent(460, mc.Name);
									renderTreeBuilder.CloseElement();
									renderTreeBuilder.CloseElement();
									renderTreeBuilder.AddMarkupContent(461, "\n                        ");
									renderTreeBuilder.OpenElement(462, "div");
									renderTreeBuilder.AddAttribute(463, "class", "ccard__tags");
									renderTreeBuilder.OpenElement(464, "span");
									renderTreeBuilder.AddAttribute(465, "class", "ccard__tag");
									renderTreeBuilder.AddContent(466, mc.UnitCost);
									renderTreeBuilder.AddContent(467, " unit");
									renderTreeBuilder.AddContent(468, (mc.UnitCost == 1) ? "" : "s");
									renderTreeBuilder.CloseElement();
									renderTreeBuilder.AddMarkupContent(469, "\n                          ");
									renderTreeBuilder.OpenElement(470, "span");
									renderTreeBuilder.AddAttribute(471, "class", "ccard__tag");
									renderTreeBuilder.AddContent(472, mc.Type);
									renderTreeBuilder.CloseElement();
									renderTreeBuilder.CloseElement();
									renderTreeBuilder.CloseElement();
								}
								renderTreeBuilder.CloseElement();
								renderTreeBuilder.AddMarkupContent(473, "\n                  ");
								renderTreeBuilder.OpenElement(474, "div");
								renderTreeBuilder.AddAttribute(475, "class", "crun__choicerow");
								renderTreeBuilder.OpenComponent<Button>(476);
								renderTreeBuilder.AddComponentParameter(477, "Size", "sm");
								renderTreeBuilder.AddComponentParameter(478, "Disabled", RuntimeHelpers.TypeCheck(busy || pickedCard == null));
								renderTreeBuilder.AddComponentParameter(479, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => BuyPicked(ms.Seat))));
								renderTreeBuilder.AddAttribute(480, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
								{
									renderTreeBuilder2.AddContent(481, (pickedCard == null) ? "Buy" : $"Buy {pickedCard.Name} for {pickedCard.UnitCost} unit{((pickedCard.UnitCost == 1) ? "" : "s")}");
								}));
								renderTreeBuilder.CloseComponent();
								renderTreeBuilder.CloseElement();
							}
						}
						renderTreeBuilder.CloseElement();
					}
					renderTreeBuilder.OpenElement(482, "details");
					renderTreeBuilder.AddAttribute(483, "class", "chap__setup");
					renderTreeBuilder.AddMarkupContent(484, "<summary class=\"t-small\">Every card in The Market</summary>\n            ");
					renderTreeBuilder.OpenElement(485, "div");
					renderTreeBuilder.AddAttribute(486, "class", "ccard__grid ccard__grid--scroll");
					foreach (CampaignMarketCardDto item8 in from c in market.Cards
						orderby c.UnitCost, c.Name
						select c)
					{
						CampaignMarketCardDto mc2 = item8;
						renderTreeBuilder.OpenElement(487, "div");
						renderTreeBuilder.AddAttribute(488, "class", "ccard");
						renderTreeBuilder.SetKey(mc2.Code);
						if (!string.IsNullOrEmpty(mc2.ImageUrl))
						{
							renderTreeBuilder.OpenElement(489, "img");
							renderTreeBuilder.AddAttribute(490, "class", "ccard__art");
							renderTreeBuilder.AddAttribute(491, "src", mc2.ImageUrl);
							renderTreeBuilder.AddAttribute(492, "alt", mc2.Name);
							renderTreeBuilder.AddAttribute(493, "loading", "lazy");
							renderTreeBuilder.AddAttribute(494, "data-peek");
							renderTreeBuilder.AddAttribute(495, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => _peek.HoverAt(JS, e.ClientX, e.ClientY, mc2.ImageUrl, mc2.Name, wide: false)));
							renderTreeBuilder.AddAttribute(496, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
							{
								_peek.Clear();
							}));
							renderTreeBuilder.AddAttribute(497, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => _peek.BeginPress(mc2.ImageUrl, mc2.Name, wide: false, e.PointerType)));
							renderTreeBuilder.AddAttribute(498, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
							{
								_peek.EndPress();
							}));
							renderTreeBuilder.AddAttribute(499, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
							{
								_peek.EndPress();
							}));
							renderTreeBuilder.CloseElement();
						}
						renderTreeBuilder.OpenElement(500, "span");
						renderTreeBuilder.AddAttribute(501, "class", "ccard__name");
						renderTreeBuilder.AddContent(502, mc2.Name);
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.AddMarkupContent(503, "\n                  ");
						renderTreeBuilder.OpenElement(504, "span");
						renderTreeBuilder.AddAttribute(505, "class", "t-small t-ink-3");
						renderTreeBuilder.AddContent(506, mc2.UnitCost);
						renderTreeBuilder.AddContent(507, " unit");
						renderTreeBuilder.AddContent(508, (mc2.UnitCost == 1) ? "" : "s");
						renderTreeBuilder.AddMarkupContent(509, " · ");
						renderTreeBuilder.AddContent(510, mc2.Type);
						renderTreeBuilder.AddContent(511, string.IsNullOrEmpty(mc2.Traits) ? "" : (" · " + mc2.Traits));
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.AddMarkupContent(512, "\n                  ");
						renderTreeBuilder.OpenElement(513, "span");
						renderTreeBuilder.AddAttribute(514, "class", "t-small " + ((!mc2.OwnedBySeat.HasValue) ? "t-ink-3" : ""));
						int? ownedBySeat = mc2.OwnedBySeat;
						string textContent;
						if (ownedBySeat.HasValue)
						{
							int valueOrDefault = ownedBySeat.GetValueOrDefault();
							textContent = SeatName(valueOrDefault);
						}
						else
						{
							textContent = "For sale";
						}
						renderTreeBuilder.AddContent(515, textContent);
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.CloseElement();
					}
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.CloseElement();
				}));
				__builder.CloseComponent();
			}
			CampaignCooperationDto coop = interlude.Cooperation;
			if (coop != null && run.Status == "Active")
			{
				__builder.OpenComponent<Panel>(516);
				__builder.AddComponentParameter(517, "Title", "Cooperation Area");
				__builder.AddComponentParameter(518, "Class", "crun__choices");
				__builder.AddAttribute(519, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddMarkupContent(520, "<p class=\"t-small t-ink-3\">\n            Before each scenario, each player may shuffle one card of each card type from the Cooperation Area into their deck.\n            Campaign cards go in any deck, don't count toward deck size, and can be swapped between games.\n          </p>");
					if (!coop.Open)
					{
						renderTreeBuilder.OpenElement(521, "p");
						renderTreeBuilder.AddAttribute(522, "class", "t-small t-ink-3");
						renderTreeBuilder.AddContent(523, coop.ClosedReason);
						renderTreeBuilder.CloseElement();
					}
					if (coop.Area.Count == 0)
					{
						renderTreeBuilder.AddMarkupContent(524, "<p class=\"t-small t-ink-3\">The Cooperation Area is empty. Keep minions and side schemes in the victory display and win to earn cards.</p>");
					}
					else
					{
						foreach (CampaignCooperationSeatDto seat3 in coop.Seats)
						{
							CampaignCooperationSeatDto cs = seat3;
							renderTreeBuilder.OpenElement(525, "div");
							renderTreeBuilder.AddAttribute(526, "class", "crun__choice");
							renderTreeBuilder.OpenElement(527, "div");
							renderTreeBuilder.AddAttribute(528, "class", "crun__choicehead");
							renderTreeBuilder.OpenElement(529, "b");
							renderTreeBuilder.AddContent(530, SeatName(cs.Seat));
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.AddMarkupContent(531, "\n                  ");
							renderTreeBuilder.OpenElement(532, "span");
							renderTreeBuilder.AddAttribute(533, "class", "t-small t-ink-2");
							renderTreeBuilder.AddContent(534, (cs.Taken.Count == 0) ? "No campaign cards" : string.Join(", ", cs.Taken.Select((string code) => coop.Area.FirstOrDefault((CampaignCooperationCardDto a) => a.Code == code)?.Name ?? code)));
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.CloseElement();
							if (cs.CanAct && coop.Open)
							{
								renderTreeBuilder.OpenElement(535, "p");
								renderTreeBuilder.AddAttribute(536, "class", "t-small t-ink-3 ccard__how");
								renderTreeBuilder.AddContent(537, "Press a card to add it to ");
								renderTreeBuilder.AddContent(538, SeatName(cs.Seat));
								renderTreeBuilder.AddContent(539, "'s deck, press it again to take it out. A second card of the same type swaps with the first.");
								renderTreeBuilder.CloseElement();
								renderTreeBuilder.AddMarkupContent(540, "\n                  ");
								renderTreeBuilder.OpenElement(541, "div");
								renderTreeBuilder.AddAttribute(542, "class", "ccard__grid");
								foreach (CampaignCooperationCardDto item9 in coop.Area)
								{
									CampaignCooperationCardDto ac = item9;
									bool mine = cs.Taken.Contains(ac.Code);
									int? num = ((ac.Type == "Resource") ? ((int?)null) : ac.TakenBySeats.Where((int s) => s != cs.Seat).Select((Func<int, int?>)((int s) => s)).FirstOrDefault());
									renderTreeBuilder.OpenElement(543, "div");
									renderTreeBuilder.AddAttribute(544, "class", "ccard " + (mine ? "is-decided" : ""));
									renderTreeBuilder.SetKey(ac.Code);
									renderTreeBuilder.OpenElement(545, "button");
									renderTreeBuilder.AddAttribute(546, "type", "button");
									renderTreeBuilder.AddAttribute(547, "class", "ccard__pick");
									renderTreeBuilder.AddAttribute(548, "disabled", busy || num.HasValue);
									renderTreeBuilder.AddAttribute(549, "aria-pressed", mine ? "true" : "false");
									renderTreeBuilder.AddAttribute(550, "title", ac.Name);
									renderTreeBuilder.AddAttribute(551, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SendCooperation(cs.Seat, mine ? "return" : "take", ac.Code, 0, null)));
									if (!string.IsNullOrEmpty(ac.ImageUrl))
									{
										renderTreeBuilder.OpenElement(552, "img");
										renderTreeBuilder.AddAttribute(553, "class", "ccard__art");
										renderTreeBuilder.AddAttribute(554, "src", ac.ImageUrl);
										renderTreeBuilder.AddAttribute(555, "alt", ac.Name);
										renderTreeBuilder.AddAttribute(556, "loading", "lazy");
										renderTreeBuilder.AddAttribute(557, "data-peek");
										renderTreeBuilder.AddAttribute(558, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => _peek.HoverAt(JS, e.ClientX, e.ClientY, ac.ImageUrl, ac.Name, wide: false)));
										renderTreeBuilder.AddAttribute(559, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
										{
											_peek.Clear();
										}));
										renderTreeBuilder.AddAttribute(560, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => _peek.BeginPress(ac.ImageUrl, ac.Name, wide: false, e.PointerType)));
										renderTreeBuilder.AddAttribute(561, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
										{
											_peek.EndPress();
										}));
										renderTreeBuilder.AddAttribute(562, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
										{
											_peek.EndPress();
										}));
										renderTreeBuilder.CloseElement();
									}
									else
									{
										renderTreeBuilder.OpenElement(563, "span");
										renderTreeBuilder.AddAttribute(564, "class", "ccard__text");
										renderTreeBuilder.AddContent(565, ac.Name);
										renderTreeBuilder.CloseElement();
									}
									renderTreeBuilder.OpenElement(566, "span");
									renderTreeBuilder.AddAttribute(567, "class", "ccard__name");
									renderTreeBuilder.AddContent(568, ac.Name);
									renderTreeBuilder.CloseElement();
									renderTreeBuilder.CloseElement();
									renderTreeBuilder.AddMarkupContent(569, "\n                        ");
									renderTreeBuilder.OpenElement(570, "div");
									renderTreeBuilder.AddAttribute(571, "class", "ccard__tags");
									renderTreeBuilder.OpenElement(572, "span");
									renderTreeBuilder.AddAttribute(573, "class", "ccard__tag");
									renderTreeBuilder.AddContent(574, ac.Type);
									renderTreeBuilder.CloseElement();
									if (num.HasValue)
									{
										int valueOrDefault = num.GetValueOrDefault();
										renderTreeBuilder.OpenElement(575, "span");
										renderTreeBuilder.AddAttribute(576, "class", "ccard__tag");
										renderTreeBuilder.AddContent(577, SeatName(valueOrDefault));
										renderTreeBuilder.AddContent(578, " has it");
										renderTreeBuilder.CloseElement();
									}
									renderTreeBuilder.CloseElement();
									renderTreeBuilder.CloseElement();
								}
								renderTreeBuilder.CloseElement();
							}
							renderTreeBuilder.CloseElement();
						}
					}
					renderTreeBuilder.OpenElement(579, "div");
					renderTreeBuilder.AddAttribute(580, "class", "crun__choice");
					renderTreeBuilder.AddMarkupContent(581, "<div class=\"crun__choicehead\"><b>Cooperation Progress</b></div>");
					CampaignCooperationVictoryDto lastVictory = coop.LastVictory;
					bool flag = lastVictory != null && lastVictory.CanEdit && lastVictory.Cards.Any((CampaignCooperationVictoryCardDto c) => c.Options.Count > 0);
					CampaignCooperationVictoryCardDto picked = (flag ? (lastVictory.Cards.FirstOrDefault((CampaignCooperationVictoryCardDto c) => c.Index == coopPick && c.Options.Count > 0) ?? lastVictory.Cards.First((CampaignCooperationVictoryCardDto c) => c.Options.Count > 0)) : null);
					if (lastVictory != null)
					{
						if (lastVictory.Cards.Count == 0)
						{
							renderTreeBuilder.OpenElement(582, "p");
							renderTreeBuilder.AddAttribute(583, "class", "t-small t-ink-3");
							renderTreeBuilder.AddContent(584, "No minion or side scheme was in the victory display after ");
							renderTreeBuilder.AddContent(585, lastVictory.ChapterTitle);
							renderTreeBuilder.AddContent(586, ".");
							renderTreeBuilder.CloseElement();
						}
						else
						{
							renderTreeBuilder.OpenElement(587, "p");
							renderTreeBuilder.AddAttribute(588, "class", "t-small t-ink-3");
							renderTreeBuilder.AddMarkupContent(589, "\n                  Each minion and side scheme in the victory display after ");
							renderTreeBuilder.AddContent(590, lastVictory.ChapterTitle);
							renderTreeBuilder.AddMarkupContent(591, " checks off 1 box.\n");
							if (flag)
							{
								renderTreeBuilder.AddContent(592, "Pick a card, then press a box it can check off. Press its box again to clear it. You can change these until the next scenario is won. A row with every box checked puts its card in the Cooperation Area.");
							}
							else
							{
								renderTreeBuilder.AddContent(593, "The first player picks the boxes.");
							}
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.AddMarkupContent(594, "\n                ");
							renderTreeBuilder.OpenElement(595, "div");
							renderTreeBuilder.AddAttribute(596, "class", "coop__cards");
							renderTreeBuilder.AddAttribute(597, "role", "group");
							renderTreeBuilder.AddAttribute(598, "aria-label", "Victory display");
							foreach (CampaignCooperationVictoryCardDto card in lastVictory.Cards)
							{
								CampaignCooperationVictoryCardDto vc = card;
								bool flag2 = picked?.Index == vc.Index;
								string text = vc.Options.FirstOrDefault((CampaignCooperationOptionDto o) => o.Id == vc.Assigned)?.Text;
								renderTreeBuilder.OpenElement(599, "button");
								renderTreeBuilder.AddAttribute(600, "type", "button");
								renderTreeBuilder.AddAttribute(601, "class", "coop__card " + (flag2 ? "is-picked" : ""));
								renderTreeBuilder.AddAttribute(602, "aria-pressed", flag2 ? "true" : "false");
								renderTreeBuilder.AddAttribute(603, "disabled", !flag || busy || vc.Options.Count == 0);
								renderTreeBuilder.AddAttribute(604, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
								{
									coopPick = vc.Index;
								}));
								renderTreeBuilder.OpenElement(605, "span");
								renderTreeBuilder.AddAttribute(606, "class", "coop__cardname");
								renderTreeBuilder.AddContent(607, vc.Description);
								renderTreeBuilder.CloseElement();
								renderTreeBuilder.AddMarkupContent(608, "\n                      ");
								renderTreeBuilder.OpenElement(609, "span");
								renderTreeBuilder.AddAttribute(610, "class", "t-small " + ((text == null) ? "t-ink-3" : "t-ink-2"));
								renderTreeBuilder.AddContent(611, text ?? ((vc.Options.Count == 0) ? "Meets no open box" : "Checks off nothing yet"));
								renderTreeBuilder.CloseElement();
								renderTreeBuilder.CloseElement();
							}
							renderTreeBuilder.CloseElement();
						}
					}
					renderTreeBuilder.OpenElement(612, "div");
					renderTreeBuilder.AddAttribute(613, "class", "coop__table");
					foreach (CampaignCooperationRowDto row in coop.Rows)
					{
						renderTreeBuilder.OpenElement(614, "div");
						renderTreeBuilder.AddAttribute(615, "class", "coop__row " + (row.InArea ? "is-done" : ""));
						renderTreeBuilder.OpenElement(616, "div");
						renderTreeBuilder.AddAttribute(617, "class", "coop__rowname");
						renderTreeBuilder.OpenElement(618, "b");
						renderTreeBuilder.AddContent(619, row.Name);
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.AddMarkupContent(620, "\n                    ");
						renderTreeBuilder.OpenElement(621, "span");
						renderTreeBuilder.AddAttribute(622, "class", "t-small t-ink-3");
						renderTreeBuilder.AddContent(623, row.Type);
						renderTreeBuilder.AddContent(624, row.InArea ? " · in the Cooperation Area" : "");
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.AddMarkupContent(625, "\n                  ");
						renderTreeBuilder.OpenElement(626, "div");
						renderTreeBuilder.AddAttribute(627, "class", "coop__boxes");
						foreach (CampaignCooperationRequirementDto requirement in row.Requirements)
						{
							CampaignCooperationRequirementDto req = requirement;
							CampaignCooperationVictoryCardDto holder = lastVictory?.Cards.FirstOrDefault((CampaignCooperationVictoryCardDto c) => c.Assigned == req.Id);
							bool flag3 = req.CheckedBy != null;
							bool flag4 = picked != null && picked.Options.Any((CampaignCooperationOptionDto o) => o.Id == req.Id);
							bool flag5 = flag && !busy && ((picked != null && holder == picked) | flag4);
							bool flag6 = flag5 && holder != picked;
							renderTreeBuilder.OpenElement(628, "button");
							renderTreeBuilder.AddAttribute(629, "type", "button");
							renderTreeBuilder.AddAttribute(630, "class", "coop__box " + (flag3 ? "is-checked" : "") + " " + (flag6 ? "is-target" : ""));
							renderTreeBuilder.AddAttribute(631, "aria-pressed", flag3 ? "true" : "false");
							renderTreeBuilder.AddAttribute(632, "disabled", !flag5);
							renderTreeBuilder.AddAttribute(633, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => PressCooperationBox(req.Id, holder, picked)));
							renderTreeBuilder.OpenElement(634, "span");
							renderTreeBuilder.AddAttribute(635, "class", "coop__tick");
							renderTreeBuilder.AddAttribute(636, "aria-hidden", "true");
							renderTreeBuilder.AddContent(637, flag3 ? "✓" : "");
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.AddMarkupContent(638, "\n                        ");
							renderTreeBuilder.OpenElement(639, "span");
							renderTreeBuilder.AddAttribute(640, "class", "coop__req");
							renderTreeBuilder.AddContent(641, req.Text);
							if (flag3)
							{
								renderTreeBuilder.OpenElement(642, "span");
								renderTreeBuilder.AddAttribute(643, "class", "coop__by t-small t-ink-3");
								renderTreeBuilder.AddContent(644, req.CheckedBy);
								renderTreeBuilder.CloseElement();
							}
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.CloseElement();
						}
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.CloseElement();
					}
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.CloseElement();
				}));
				__builder.CloseComponent();
			}
			if (run.Status == "Active")
			{
				__builder.OpenComponent<Panel>(645);
				__builder.AddComponentParameter(646, "Title", "Play");
				__builder.AddComponentParameter(647, "Class", "crun__play");
				__builder.AddAttribute(648, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					if (!string.IsNullOrEmpty(run.CurrentGameId))
					{
						renderTreeBuilder.AddMarkupContent(649, "<p class=\"t-prose t-ink-2\">A game is being played for this chapter.</p>\n            ");
						renderTreeBuilder.OpenElement(650, "div");
						renderTreeBuilder.AddAttribute(651, "class", "cmp__beginact");
						renderTreeBuilder.OpenComponent<Button>(652);
						renderTreeBuilder.AddComponentParameter(653, "Weight", "primary");
						renderTreeBuilder.AddComponentParameter(654, "Href", RuntimeHelpers.TypeCheck("/game/" + run.CurrentGameId));
						renderTreeBuilder.AddAttribute(655, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
						{
							renderTreeBuilder2.AddContent(656, run.IsHost ? "Resume it" : "Go to the game");
						}));
						renderTreeBuilder.CloseComponent();
						if (run.IsHost)
						{
							renderTreeBuilder.OpenComponent<Button>(657);
							renderTreeBuilder.AddComponentParameter(658, "Weight", "quiet");
							renderTreeBuilder.AddComponentParameter(659, "Disabled", RuntimeHelpers.TypeCheck(busy));
							renderTreeBuilder.AddComponentParameter(660, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)ReleaseChapter)));
							renderTreeBuilder.AddAttribute(661, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
							{
								renderTreeBuilder2.AddContent(662, "Start it over");
							}));
							renderTreeBuilder.CloseComponent();
						}
						renderTreeBuilder.CloseElement();
					}
					else if (!string.IsNullOrEmpty(interlude.OpenTableId))
					{
						renderTreeBuilder.AddMarkupContent(663, "<p class=\"t-prose t-ink-2\">A table is open for this chapter.</p>\n            ");
						renderTreeBuilder.OpenElement(664, "div");
						renderTreeBuilder.AddAttribute(665, "class", "cmp__beginact");
						renderTreeBuilder.OpenComponent<Button>(666);
						renderTreeBuilder.AddComponentParameter(667, "Weight", "primary");
						renderTreeBuilder.AddComponentParameter(668, "Href", RuntimeHelpers.TypeCheck("/game/" + interlude.OpenTableId));
						renderTreeBuilder.AddAttribute(669, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
						{
							renderTreeBuilder2.AddContent(670, run.IsHost ? "Go to the table" : "Join the table");
						}));
						renderTreeBuilder.CloseComponent();
						renderTreeBuilder.CloseElement();
					}
					else if (!run.IsHost)
					{
						renderTreeBuilder.OpenElement(671, "p");
						renderTreeBuilder.AddAttribute(672, "class", "t-prose t-ink-2");
						renderTreeBuilder.AddContent(673, run.HostName);
						renderTreeBuilder.AddContent(674, " starts each chapter. When they open a table, it appears here, and you choose your deck when you join it.");
						renderTreeBuilder.CloseElement();
						string myHero = MyHero;
						if (myHero != null)
						{
							renderTreeBuilder.OpenElement(675, "p");
							renderTreeBuilder.AddAttribute(676, "class", "t-small t-ink-3");
							renderTreeBuilder.AddContent(677, "Your hero for this run is ");
							renderTreeBuilder.OpenElement(678, "b");
							renderTreeBuilder.AddContent(679, myHero);
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.AddContent(680, ", so bring a deck for them.");
							renderTreeBuilder.CloseElement();
						}
					}
					else
					{
						renderTreeBuilder.OpenElement(681, "div");
						renderTreeBuilder.AddAttribute(682, "class", "crun__modes");
						renderTreeBuilder.AddAttribute(683, "role", "radiogroup");
						renderTreeBuilder.AddAttribute(684, "aria-label", "How to play");
						renderTreeBuilder.OpenElement(685, "label");
						renderTreeBuilder.AddAttribute(686, "class", "crun__mode");
						renderTreeBuilder.OpenElement(687, "input");
						renderTreeBuilder.AddAttribute(688, "type", "radio");
						renderTreeBuilder.AddAttribute(689, "name", "mode");
						renderTreeBuilder.AddAttribute(690, "checked", !tableMode);
						renderTreeBuilder.AddAttribute(691, "onchange", EventCallback.Factory.Create<ChangeEventArgs>(this, () => SetTableMode(on: false)));
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.AddMarkupContent(692, "\n                ");
						renderTreeBuilder.AddMarkupContent(693, "<span><b>Solo or multi-handed</b> <span class=\"t-small t-ink-3\">You play every hero on this screen.</span></span>");
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.AddMarkupContent(694, "\n              ");
						renderTreeBuilder.OpenElement(695, "label");
						renderTreeBuilder.AddAttribute(696, "class", "crun__mode");
						renderTreeBuilder.OpenElement(697, "input");
						renderTreeBuilder.AddAttribute(698, "type", "radio");
						renderTreeBuilder.AddAttribute(699, "name", "mode");
						renderTreeBuilder.AddAttribute(700, "checked", tableMode);
						renderTreeBuilder.AddAttribute(701, "onchange", EventCallback.Factory.Create<ChangeEventArgs>(this, () => SetTableMode(on: true)));
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.AddMarkupContent(702, "\n                ");
						renderTreeBuilder.AddMarkupContent(703, "<span><b>Online</b> <span class=\"t-small t-ink-3\">Each member joins the table and plays their own hero.</span></span>");
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.CloseElement();
						if (tableMode)
						{
							string tableBlocker = TableBlocker;
							if (tableBlocker != null)
							{
								renderTreeBuilder.OpenElement(704, "p");
								renderTreeBuilder.AddAttribute(705, "class", "t-small t-ink-3");
								renderTreeBuilder.AddContent(706, tableBlocker);
								renderTreeBuilder.CloseElement();
							}
						}
						for (int num = 0; num < (tableMode ? Math.Min(1, launchSeats.Count) : launchSeats.Count); num++)
						{
							int index = num;
							LaunchSeat seat = launchSeats[index];
							renderTreeBuilder.OpenElement(707, "div");
							renderTreeBuilder.AddAttribute(708, "class", "chap__seat");
							renderTreeBuilder.OpenElement(709, "div");
							renderTreeBuilder.AddAttribute(710, "class", "chap__seathead");
							renderTreeBuilder.OpenElement(711, "span");
							renderTreeBuilder.AddAttribute(712, "class", "t-label");
							renderTreeBuilder.AddContent(713, tableMode ? "Your deck" : SeatName(index + 1));
							renderTreeBuilder.CloseElement();
							if (!tableMode && index > 0 && index >= MinHands)
							{
								renderTreeBuilder.OpenElement(714, "button");
								renderTreeBuilder.AddAttribute(715, "type", "button");
								renderTreeBuilder.AddAttribute(716, "class", "chap__seatdrop t-small");
								renderTreeBuilder.AddAttribute(717, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => RemoveHand(index)));
								renderTreeBuilder.AddContent(718, "Remove");
								renderTreeBuilder.CloseElement();
							}
							renderTreeBuilder.CloseElement();
							if (seat.IsReady)
							{
								renderTreeBuilder.OpenElement(719, "div");
								renderTreeBuilder.AddAttribute(720, "class", "chap__seatdeck");
								renderTreeBuilder.OpenElement(721, "b");
								renderTreeBuilder.AddContent(722, seat.HeroName);
								renderTreeBuilder.CloseElement();
								renderTreeBuilder.AddMarkupContent(723, "\n                    ");
								renderTreeBuilder.OpenElement(724, "span");
								renderTreeBuilder.AddAttribute(725, "class", "t-small t-ink-3");
								renderTreeBuilder.AddContent(726, seat.DeckName);
								renderTreeBuilder.CloseElement();
								renderTreeBuilder.AddMarkupContent(727, "\n                    ");
								renderTreeBuilder.OpenElement(728, "button");
								renderTreeBuilder.AddAttribute(729, "type", "button");
								renderTreeBuilder.AddAttribute(730, "class", "chap__seatdrop t-small");
								renderTreeBuilder.AddAttribute(731, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
								{
									ClearSeat(seat);
								}));
								renderTreeBuilder.AddContent(732, "Change");
								renderTreeBuilder.CloseElement();
								renderTreeBuilder.CloseElement();
							}
							else
							{
								if (!string.IsNullOrEmpty(seat.HeroName))
								{
									renderTreeBuilder.OpenElement(733, "p");
									renderTreeBuilder.AddAttribute(734, "class", "t-small t-ink-3");
									renderTreeBuilder.AddContent(735, "Locked to ");
									renderTreeBuilder.OpenElement(736, "b");
									renderTreeBuilder.AddContent(737, seat.HeroName);
									renderTreeBuilder.CloseElement();
									renderTreeBuilder.AddContent(738, ": bring a deck for that hero.");
									renderTreeBuilder.CloseElement();
								}
								renderTreeBuilder.OpenElement(739, "div");
								renderTreeBuilder.AddAttribute(740, "class", "chap__seatpick");
								renderTreeBuilder.OpenElement(741, "input");
								renderTreeBuilder.AddAttribute(742, "type", "text");
								renderTreeBuilder.AddAttribute(743, "class", "chap__seatinput field__input");
								renderTreeBuilder.AddAttribute(744, "placeholder", "MarvelCDB deck ID or URL");
								renderTreeBuilder.AddAttribute(745, "onkeyup", EventCallback.Factory.Create(this, (KeyboardEventArgs e) => SeatKeyUp(e, seat)));
								renderTreeBuilder.AddAttribute(746, "value", BindConverter.FormatValue(seat.Input));
								renderTreeBuilder.AddAttribute(747, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
								{
									seat.Input = __value;
								}, seat.Input));
								renderTreeBuilder.SetUpdatesAttributeName("value");
								renderTreeBuilder.CloseElement();
								renderTreeBuilder.AddMarkupContent(748, "\n                    ");
								renderTreeBuilder.OpenComponent<Button>(749);
								renderTreeBuilder.AddComponentParameter(750, "Size", "sm");
								renderTreeBuilder.AddComponentParameter(751, "Disabled", RuntimeHelpers.TypeCheck(seat.IsValidating));
								renderTreeBuilder.AddComponentParameter(752, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => ValidateSeat(seat))));
								renderTreeBuilder.AddAttribute(753, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
								{
									renderTreeBuilder2.AddContent(754, seat.IsValidating ? "…" : "Use");
								}));
								renderTreeBuilder.CloseComponent();
								renderTreeBuilder.AddMarkupContent(755, "\n                    ");
								renderTreeBuilder.OpenComponent<BuiltDeckPicker>(756);
								renderTreeBuilder.AddComponentParameter(757, "Size", "sm");
								renderTreeBuilder.AddComponentParameter(758, "Disabled", RuntimeHelpers.TypeCheck(seat.IsValidating));
								renderTreeBuilder.AddComponentParameter(759, "OnPicked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string id) => UseDeck(seat, id))));
								renderTreeBuilder.CloseComponent();
								renderTreeBuilder.AddMarkupContent(760, "\n                    ");
								renderTreeBuilder.OpenComponent<PreconPicker>(761);
								renderTreeBuilder.AddComponentParameter(762, "Size", "sm");
								renderTreeBuilder.AddComponentParameter(763, "Disabled", RuntimeHelpers.TypeCheck(seat.IsValidating));
								renderTreeBuilder.AddComponentParameter(764, "OnPicked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string id) => UseDeck(seat, id))));
								renderTreeBuilder.CloseComponent();
								renderTreeBuilder.CloseElement();
								renderTreeBuilder.AddMarkupContent(765, "\n                  ");
								renderTreeBuilder.OpenComponent<RecentDeckRow>(766);
								renderTreeBuilder.AddComponentParameter(767, "Disabled", RuntimeHelpers.TypeCheck(seat.IsValidating));
								renderTreeBuilder.AddComponentParameter(768, "OnPicked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (string id) => UseDeck(seat, id))));
								renderTreeBuilder.CloseComponent();
								if (!string.IsNullOrEmpty(seat.Error))
								{
									renderTreeBuilder.OpenElement(769, "p");
									renderTreeBuilder.AddAttribute(770, "class", "chap__seaterr t-small");
									renderTreeBuilder.AddContent(771, seat.Error);
									renderTreeBuilder.CloseElement();
								}
							}
							renderTreeBuilder.CloseElement();
						}
						if (!tableMode && Locked.Count == 0 && !FixedSeats && launchSeats.Count < 4)
						{
							renderTreeBuilder.OpenElement(772, "button");
							renderTreeBuilder.AddAttribute(773, "type", "button");
							renderTreeBuilder.AddAttribute(774, "class", "chap__addseat t-small");
							renderTreeBuilder.AddAttribute(775, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)AddHand));
							renderTreeBuilder.AddContent(776, "+ Add a hero");
							renderTreeBuilder.CloseElement();
						}
						renderTreeBuilder.OpenElement(777, "div");
						renderTreeBuilder.AddAttribute(778, "class", "rnd__diff");
						renderTreeBuilder.AddMarkupContent(779, "<span class=\"t-label\">This chapter's difficulty</span>\n              ");
						renderTreeBuilder.OpenElement(780, "label");
						renderTreeBuilder.AddMarkupContent(781, "\n                Standard set\n                ");
						renderTreeBuilder.OpenElement(782, "select");
						renderTreeBuilder.AddAttribute(783, "value", run.StandardTier);
						renderTreeBuilder.AddAttribute(784, "disabled", busy);
						renderTreeBuilder.AddAttribute(785, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) => ChangeDifficulty(e, standard: true)));
						renderTreeBuilder.OpenElement(786, "option");
						renderTreeBuilder.AddAttribute(787, "value", "1");
						renderTreeBuilder.AddContent(788, "I");
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.AddMarkupContent(789, "\n                  ");
						renderTreeBuilder.OpenElement(790, "option");
						renderTreeBuilder.AddAttribute(791, "value", "2");
						renderTreeBuilder.AddContent(792, "II");
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.AddMarkupContent(793, "\n                  ");
						renderTreeBuilder.OpenElement(794, "option");
						renderTreeBuilder.AddAttribute(795, "value", "3");
						renderTreeBuilder.AddContent(796, "III");
						renderTreeBuilder.CloseElement();
						CampaignDetailDto? campaignDetailDto = detail;
						if (campaignDetailDto != null && campaignDetailDto.SkrullDifficultySets)
						{
							renderTreeBuilder.OpenElement(797, "option");
							renderTreeBuilder.AddAttribute(798, "value", "4");
							renderTreeBuilder.AddContent(799, "Standard Skrull");
							renderTreeBuilder.CloseElement();
						}
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.AddMarkupContent(800, "\n              ");
						renderTreeBuilder.OpenElement(801, "label");
						renderTreeBuilder.AddMarkupContent(802, "\n                Expert set\n                ");
						renderTreeBuilder.OpenElement(803, "select");
						renderTreeBuilder.AddAttribute(804, "value", run.ExpertTier);
						renderTreeBuilder.AddAttribute(805, "disabled", busy);
						renderTreeBuilder.AddAttribute(806, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) => ChangeDifficulty(e, standard: false)));
						renderTreeBuilder.OpenElement(807, "option");
						renderTreeBuilder.AddAttribute(808, "value", "0");
						renderTreeBuilder.AddContent(809, "None");
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.AddMarkupContent(810, "\n                  ");
						renderTreeBuilder.OpenElement(811, "option");
						renderTreeBuilder.AddAttribute(812, "value", "1");
						renderTreeBuilder.AddContent(813, "Expert I");
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.AddMarkupContent(814, "\n                  ");
						renderTreeBuilder.OpenElement(815, "option");
						renderTreeBuilder.AddAttribute(816, "value", "2");
						renderTreeBuilder.AddContent(817, "Expert II");
						renderTreeBuilder.CloseElement();
						CampaignDetailDto? campaignDetailDto2 = detail;
						if (campaignDetailDto2 != null && campaignDetailDto2.SkrullDifficultySets)
						{
							renderTreeBuilder.OpenElement(818, "option");
							renderTreeBuilder.AddAttribute(819, "value", "3");
							renderTreeBuilder.AddContent(820, "Expert Skrull");
							renderTreeBuilder.CloseElement();
						}
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.CloseElement();
						if (!string.IsNullOrEmpty(launchError))
						{
							renderTreeBuilder.OpenElement(821, "p");
							renderTreeBuilder.AddAttribute(822, "class", "chap__seaterr t-small");
							renderTreeBuilder.AddContent(823, launchError);
							renderTreeBuilder.CloseElement();
						}
						renderTreeBuilder.OpenElement(824, "div");
						renderTreeBuilder.AddAttribute(825, "class", "chap__launchact");
						if (tableMode)
						{
							renderTreeBuilder.OpenComponent<Button>(826);
							renderTreeBuilder.AddComponentParameter(827, "Weight", "primary");
							renderTreeBuilder.AddComponentParameter(828, "Disabled", RuntimeHelpers.TypeCheck(busy || TableBlocker != null || launchSeats.Count == 0 || !launchSeats[0].IsReady));
							renderTreeBuilder.AddComponentParameter(829, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)OpenTable)));
							renderTreeBuilder.AddAttribute(830, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
							{
								renderTreeBuilder2.AddContent(831, busy ? "Opening…" : "Open the table");
							}));
							renderTreeBuilder.CloseComponent();
						}
						else
						{
							renderTreeBuilder.OpenComponent<Button>(832);
							renderTreeBuilder.AddComponentParameter(833, "Weight", "primary");
							renderTreeBuilder.AddComponentParameter(834, "Disabled", RuntimeHelpers.TypeCheck(busy || launchSeats.Count == 0 || !launchSeats.All((LaunchSeat s) => s.IsReady)));
							renderTreeBuilder.AddComponentParameter(835, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Launch)));
							renderTreeBuilder.AddAttribute(836, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
							{
								renderTreeBuilder2.AddContent(837, busy ? "Starting…" : $"Play chapter {run.ChapterIndex + 1}");
							}));
							renderTreeBuilder.CloseComponent();
						}
						renderTreeBuilder.CloseElement();
					}
				}));
				__builder.CloseComponent();
			}
			__builder.OpenComponent<Panel>(838);
			__builder.AddComponentParameter(839, "Title", "Players");
			__builder.AddComponentParameter(840, "Class", "crun__seats");
			__builder.AddAttribute(841, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				foreach (CampaignSeatDto seatView in SeatViews)
				{
					CampaignSeatDto seat = seatView;
					renderTreeBuilder.OpenElement(842, "div");
					renderTreeBuilder.AddAttribute(843, "class", "crun__seat");
					renderTreeBuilder.OpenElement(844, "div");
					renderTreeBuilder.AddAttribute(845, "class", "crun__seathead");
					renderTreeBuilder.OpenElement(846, "span");
					renderTreeBuilder.AddAttribute(847, "class", "t-label");
					renderTreeBuilder.AddContent(848, "Player ");
					renderTreeBuilder.AddContent(849, seat.SeatNumber);
					renderTreeBuilder.CloseElement();
					if (seat.HeroName == null)
					{
						string text = PendingHero(seat.SeatNumber);
						if (text != null)
						{
							renderTreeBuilder.OpenElement(850, "b");
							renderTreeBuilder.AddContent(851, text);
							renderTreeBuilder.AddContent(852, " ");
							renderTreeBuilder.OpenElement(853, "span");
							renderTreeBuilder.AddAttribute(854, "class", "t-small t-ink-3");
							renderTreeBuilder.AddContent(855, "(chosen for chapter ");
							renderTreeBuilder.AddContent(856, run.ChapterIndex + 1);
							renderTreeBuilder.AddContent(857, ")");
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.CloseElement();
							goto IL_01e7;
						}
					}
					renderTreeBuilder.OpenElement(858, "b");
					renderTreeBuilder.AddContent(859, seat.HeroName ?? ((seat.IsYou && !run.IsHost) ? "Chosen when you join the table" : "Hero not chosen yet"));
					renderTreeBuilder.CloseElement();
					goto IL_01e7;
					IL_01e7:
					renderTreeBuilder.OpenElement(860, "span");
					renderTreeBuilder.AddAttribute(861, "class", "t-small t-ink-3");
					renderTreeBuilder.AddContent(862, SeatHolder(seat));
					renderTreeBuilder.CloseElement();
					if (run.IsHost && seat.HasMember && run.Status == "Active" && string.IsNullOrEmpty(run.CurrentGameId))
					{
						renderTreeBuilder.OpenElement(863, "button");
						renderTreeBuilder.AddAttribute(864, "type", "button");
						renderTreeBuilder.AddAttribute(865, "class", "chap__seatdrop t-small");
						renderTreeBuilder.AddAttribute(866, "disabled", busy);
						renderTreeBuilder.AddAttribute(867, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => RemoveMember(seat.SeatNumber)));
						renderTreeBuilder.AddContent(868, "Remove from the run");
						renderTreeBuilder.CloseElement();
					}
					renderTreeBuilder.CloseElement();
					if (seat.Overlay.Added.Count > 0)
					{
						renderTreeBuilder.AddMarkupContent(869, "<p class=\"t-small\"><span class=\"t-ink-3\">Campaign cards (outside deck size):</span></p>\n              ");
						renderTreeBuilder.OpenElement(870, "ul");
						renderTreeBuilder.AddAttribute(871, "class", "ccard__owned");
						foreach (IGrouping<string, CampaignCardRefDto> item10 in from a in seat.Overlay.Added
							group a by (!string.IsNullOrEmpty(a.Code)) ? a.Code : a.Name)
						{
							CampaignCardRefDto added = item10.First();
							string name = (string.IsNullOrEmpty(added.Name) ? added.Code : added.Name);
							renderTreeBuilder.OpenElement(872, "li");
							renderTreeBuilder.AddAttribute(873, "class", "ccard__ownedcard");
							if (!string.IsNullOrEmpty(added.ImageUrl))
							{
								renderTreeBuilder.OpenElement(874, "img");
								renderTreeBuilder.AddAttribute(875, "class", "ccard__mini");
								renderTreeBuilder.AddAttribute(876, "src", added.ImageUrl);
								renderTreeBuilder.AddAttribute(877, "alt", "");
								renderTreeBuilder.AddAttribute(878, "loading", "lazy");
								renderTreeBuilder.AddAttribute(879, "data-peek");
								renderTreeBuilder.AddAttribute(880, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => _peek.HoverAt(JS, e.ClientX, e.ClientY, added.ImageUrl, name, wide: false)));
								renderTreeBuilder.AddAttribute(881, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
								{
									_peek.Clear();
								}));
								renderTreeBuilder.AddAttribute(882, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => _peek.BeginPress(added.ImageUrl, name, wide: false, e.PointerType)));
								renderTreeBuilder.AddAttribute(883, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
								{
									_peek.EndPress();
								}));
								renderTreeBuilder.AddAttribute(884, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
								{
									_peek.EndPress();
								}));
								renderTreeBuilder.CloseElement();
							}
							renderTreeBuilder.OpenElement(885, "span");
							renderTreeBuilder.AddAttribute(886, "class", "t-small");
							renderTreeBuilder.AddContent(887, name);
							renderTreeBuilder.AddContent(888, (item10.Count() > 1) ? $" ×{item10.Count()}" : "");
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.CloseElement();
						}
						renderTreeBuilder.CloseElement();
					}
					if (seat.Overlay.Banned.Count > 0)
					{
						renderTreeBuilder.OpenElement(889, "p");
						renderTreeBuilder.AddAttribute(890, "class", "t-small");
						renderTreeBuilder.AddMarkupContent(891, "<span class=\"t-ink-3\">Banned for the campaign:</span>\n                ");
						renderTreeBuilder.OpenElement(892, "span");
						renderTreeBuilder.AddAttribute(893, "class", "crun__banned");
						renderTreeBuilder.AddContent(894, string.Join(", ", seat.Overlay.Banned));
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.CloseElement();
					}
					if (seat.Overlay.DeckLocked)
					{
						renderTreeBuilder.OpenElement(895, "details");
						renderTreeBuilder.AddAttribute(896, "class", "chap__setup");
						renderTreeBuilder.OpenElement(897, "summary");
						renderTreeBuilder.AddAttribute(898, "class", "t-small");
						renderTreeBuilder.AddContent(899, "Deck locked: ");
						renderTreeBuilder.AddContent(900, seat.Overlay.LockedCards.Count);
						renderTreeBuilder.AddContent(901, " aspect and basic cards are fixed");
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.AddMarkupContent(902, "\n                ");
						renderTreeBuilder.OpenElement(903, "ul");
						renderTreeBuilder.AddAttribute(904, "class", "t-small t-ink-2");
						foreach (CampaignCardRefDto lockedCard in seat.Overlay.LockedCards)
						{
							renderTreeBuilder.OpenElement(905, "li");
							renderTreeBuilder.AddContent(906, lockedCard.Name);
							renderTreeBuilder.CloseElement();
						}
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.CloseElement();
					}
					if ((seat.IsYou || (run.IsHost && !seat.HasMember)) && !string.IsNullOrEmpty(seat.HeroName) && run.Status == "Active")
					{
						renderTreeBuilder.OpenElement(907, "a");
						renderTreeBuilder.AddAttribute(908, "class", "t-small crun__decklink");
						renderTreeBuilder.AddAttribute(909, "href", DeckBuilderHref(seat));
						renderTreeBuilder.AddContent(910, "Build a deck for ");
						renderTreeBuilder.AddContent(911, seat.HeroName);
						renderTreeBuilder.CloseElement();
					}
					renderTreeBuilder.CloseElement();
				}
			}));
			__builder.CloseComponent();
			if (run.Status == "Active" && run.IsHost)
			{
				__builder.OpenComponent<Panel>(912);
				__builder.AddComponentParameter(913, "Title", "Friends");
				__builder.AddComponentParameter(914, "Class", "crun__invite");
				__builder.AddAttribute(915, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					if (!string.IsNullOrEmpty(run.InviteCode))
					{
						renderTreeBuilder.AddMarkupContent(916, "<p class=\"t-small t-ink-2\">Anyone with this code or link can take a free seat in the run.</p>\n            ");
						renderTreeBuilder.OpenElement(917, "div");
						renderTreeBuilder.AddAttribute(918, "class", "crun__code");
						renderTreeBuilder.OpenElement(919, "span");
						renderTreeBuilder.AddAttribute(920, "class", "crun__codetext");
						renderTreeBuilder.AddContent(921, run.InviteCode);
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.AddMarkupContent(922, "\n              ");
						renderTreeBuilder.OpenComponent<Button>(923);
						renderTreeBuilder.AddComponentParameter(924, "Size", "sm");
						renderTreeBuilder.AddComponentParameter(925, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)CopyInvite)));
						renderTreeBuilder.AddAttribute(926, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
						{
							renderTreeBuilder2.AddContent(927, copied ? "Copied" : "Copy link");
						}));
						renderTreeBuilder.CloseComponent();
						renderTreeBuilder.AddMarkupContent(928, "\n              ");
						renderTreeBuilder.OpenComponent<Button>(929);
						renderTreeBuilder.AddComponentParameter(930, "Size", "sm");
						renderTreeBuilder.AddComponentParameter(931, "Weight", "quiet");
						renderTreeBuilder.AddComponentParameter(932, "Disabled", RuntimeHelpers.TypeCheck(busy));
						renderTreeBuilder.AddComponentParameter(933, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Invite(regenerate: true))));
						renderTreeBuilder.AddAttribute(934, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
						{
							renderTreeBuilder2.AddContent(935, "New code");
						}));
						renderTreeBuilder.CloseComponent();
						renderTreeBuilder.AddMarkupContent(936, "\n              ");
						renderTreeBuilder.OpenComponent<Button>(937);
						renderTreeBuilder.AddComponentParameter(938, "Size", "sm");
						renderTreeBuilder.AddComponentParameter(939, "Weight", "quiet");
						renderTreeBuilder.AddComponentParameter(940, "Disabled", RuntimeHelpers.TypeCheck(busy));
						renderTreeBuilder.AddComponentParameter(941, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)RevokeInvite)));
						renderTreeBuilder.AddAttribute(942, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
						{
							renderTreeBuilder2.AddContent(943, "Withdraw");
						}));
						renderTreeBuilder.CloseComponent();
						renderTreeBuilder.CloseElement();
					}
					else
					{
						renderTreeBuilder.AddMarkupContent(944, "<p class=\"t-small t-ink-2\">Invite friends to play their own heroes online. Members keep their seat between chapters.</p>\n            ");
						renderTreeBuilder.OpenComponent<Button>(945);
						renderTreeBuilder.AddComponentParameter(946, "Size", "sm");
						renderTreeBuilder.AddComponentParameter(947, "Disabled", RuntimeHelpers.TypeCheck(busy));
						renderTreeBuilder.AddComponentParameter(948, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Invite(regenerate: false))));
						renderTreeBuilder.AddAttribute(949, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
						{
							renderTreeBuilder2.AddContent(950, "Invite friends");
						}));
						renderTreeBuilder.CloseComponent();
					}
				}));
				__builder.CloseComponent();
			}
			foreach (var track in Tracks)
			{
				__builder.OpenComponent<Panel>(951);
				__builder.AddComponentParameter(952, "Title", RuntimeHelpers.TypeCheck(track.Label));
				__builder.AddComponentParameter(953, "Class", "cmp__log");
				__builder.AddAttribute(954, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.OpenElement(955, "p");
					renderTreeBuilder.AddAttribute(956, "class", "t-small");
					renderTreeBuilder.OpenElement(957, "b");
					renderTreeBuilder.AddContent(958, Math.Min(track.View.Marked, track.View.Nodes));
					renderTreeBuilder.AddContent(959, " of ");
					renderTreeBuilder.AddContent(960, track.View.Nodes);
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.AddContent(961, " nodes marked");
					renderTreeBuilder.AddContent(962, (track.View.Marked > track.View.Nodes) ? $", plus {track.View.Marked - track.View.Nodes} past the track" : "");
					renderTreeBuilder.AddMarkupContent(963, ".\n          ");
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.AddMarkupContent(964, "\n          ");
					renderTreeBuilder.OpenElement(965, "ul");
					renderTreeBuilder.AddAttribute(966, "class", "cmp__logrows t-small");
					foreach (TrackBox item11 in from b in track.View.Boxes
						orderby b.Node, (!(b.Side == "left")) ? 1 : 0
						select b)
					{
						bool flag = track.View.Marked >= item11.Node;
						renderTreeBuilder.OpenElement(967, "li");
						renderTreeBuilder.OpenElement(968, "span");
						renderTreeBuilder.AddAttribute(969, "class", "t-ink-3");
						renderTreeBuilder.AddContent(970, "Node ");
						renderTreeBuilder.AddContent(971, item11.Node);
						renderTreeBuilder.AddMarkupContent(972, " · ");
						RenderTreeBuilder renderTreeBuilder2 = renderTreeBuilder;
						string textContent = ((!flag) ? "not reached" : (item11.Setup ? "every scenario" : "resolved"));
						renderTreeBuilder2.AddContent(973, textContent);
						renderTreeBuilder.CloseElement();
						if (flag)
						{
							renderTreeBuilder.OpenElement(974, "b");
							renderTreeBuilder.AddContent(975, item11.Text);
							renderTreeBuilder.CloseElement();
						}
						else
						{
							renderTreeBuilder.OpenElement(976, "span");
							renderTreeBuilder.AddAttribute(977, "class", "t-ink-3");
							renderTreeBuilder.AddContent(978, item11.Text);
							renderTreeBuilder.CloseElement();
						}
						renderTreeBuilder.CloseElement();
					}
					renderTreeBuilder.CloseElement();
				}));
				__builder.CloseComponent();
			}
			foreach (var dossier in Dossiers)
			{
				DossierView view = dossier.View;
				__builder.OpenComponent<Panel>(979);
				__builder.AddComponentParameter(980, "Title", RuntimeHelpers.TypeCheck(dossier.Label));
				__builder.AddComponentParameter(981, "Class", "cmp__log");
				__builder.AddAttribute(982, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					if (view.Revealed && !string.IsNullOrEmpty(view.Mole))
					{
						renderTreeBuilder.OpenElement(983, "p");
						renderTreeBuilder.AddAttribute(984, "class", "t-small");
						renderTreeBuilder.AddMarkupContent(985, "\n              The mole was the ");
						renderTreeBuilder.OpenElement(986, "b");
						renderTreeBuilder.AddContent(987, view.Mole);
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.AddContent(988, ": ");
						renderTreeBuilder.AddContent(989, string.Join(", ", view.Solution ?? new List<string>()));
						renderTreeBuilder.AddMarkupContent(990, ".\n");
						if (!string.IsNullOrEmpty(view.Accused))
						{
							renderTreeBuilder.OpenElement(991, "span");
							renderTreeBuilder.AddContent(992, " You accused the ");
							renderTreeBuilder.AddContent(993, view.Accused);
							renderTreeBuilder.AddContent(994, " (");
							renderTreeBuilder.AddContent(995, string.Join(", ", view.Guess ?? new List<string>()));
							renderTreeBuilder.AddContent(996, ").");
							renderTreeBuilder.CloseElement();
						}
						renderTreeBuilder.CloseElement();
					}
					else
					{
						renderTreeBuilder.OpenElement(997, "p");
						renderTreeBuilder.AddAttribute(998, "class", "t-small");
						renderTreeBuilder.OpenElement(999, "b");
						renderTreeBuilder.AddContent(1000, view.Gained.Count);
						renderTreeBuilder.AddContent(1001, " of 6");
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.AddContent(1002, " evidence card");
						renderTreeBuilder.AddContent(1003, (view.Gained.Count == 1) ? "" : "s");
						renderTreeBuilder.AddContent(1004, " gained, ");
						renderTreeBuilder.AddContent(1005, view.ShieldRemaining);
						renderTreeBuilder.AddMarkupContent(1006, " left in the S.H.I.E.L.D. envelope.\n              The A.I.M. envelope stays sealed until the accusation.\n            ");
						renderTreeBuilder.CloseElement();
					}
					if (view.Gained.Count > 0)
					{
						renderTreeBuilder.AddMarkupContent(1007, "<div class=\"t-label crun__sub\">Evidence gained</div>\n            ");
						renderTreeBuilder.OpenElement(1008, "ul");
						renderTreeBuilder.AddAttribute(1009, "class", "cmp__logrows t-small");
						foreach (DossierCard item12 in view.Gained)
						{
							renderTreeBuilder.OpenElement(1010, "li");
							renderTreeBuilder.OpenElement(1011, "span");
							renderTreeBuilder.AddAttribute(1012, "class", "t-ink-3");
							renderTreeBuilder.AddContent(1013, item12.Category);
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.AddContent(1014, " ");
							renderTreeBuilder.OpenElement(1015, "b");
							renderTreeBuilder.AddContent(1016, item12.Name);
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.CloseElement();
						}
						renderTreeBuilder.CloseElement();
					}
					if (view.History.Count > 0)
					{
						renderTreeBuilder.AddMarkupContent(1017, "<div class=\"t-label crun__sub\">Remaining secret counters by scenario</div>\n            ");
						renderTreeBuilder.OpenElement(1018, "ul");
						renderTreeBuilder.AddAttribute(1019, "class", "cmp__logrows t-small");
						foreach (DossierScenario scenario in view.History)
						{
							renderTreeBuilder.OpenElement(1020, "li");
							renderTreeBuilder.OpenElement(1021, "span");
							renderTreeBuilder.AddAttribute(1022, "class", "t-ink-3");
							renderTreeBuilder.AddContent(1023, "Scenario ");
							renderTreeBuilder.AddContent(1024, scenario.Scenario);
							renderTreeBuilder.AddContent(1025, scenario.EvidenceGained ? " · evidence gained" : "");
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.AddMarkupContent(1026, "\n                  ");
							renderTreeBuilder.OpenElement(1027, "b");
							renderTreeBuilder.AddContent(1028, string.Join(" · ", view.Members.Select((DossierMember m, int i) => $"{m.Name} {((i < scenario.Secrets.Count) ? scenario.Secrets[i] : 0)}")));
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.CloseElement();
						}
						renderTreeBuilder.CloseElement();
					}
					foreach (DossierMember member in view.Members)
					{
						int num = member.Combos.Count((DossierCombo c) => !c.CrossedOut);
						renderTreeBuilder.OpenElement(1029, "div");
						renderTreeBuilder.AddAttribute(1030, "class", "t-label crun__sub");
						renderTreeBuilder.AddContent(1031, member.Name);
						renderTreeBuilder.AddMarkupContent(1032, " · ");
						renderTreeBuilder.AddContent(1033, member.Secrets);
						renderTreeBuilder.AddContent(1034, " secret counter");
						renderTreeBuilder.AddContent(1035, (member.Secrets == 1) ? "" : "s");
						renderTreeBuilder.AddContent(1036, member.JoinedVillain ? " · turned against the heroes" : "");
						renderTreeBuilder.AddMarkupContent(1037, " · ");
						renderTreeBuilder.AddContent(1038, num);
						renderTreeBuilder.AddContent(1039, " of ");
						renderTreeBuilder.AddContent(1040, member.Combos.Count);
						renderTreeBuilder.AddMarkupContent(1041, " combinations open\n            ");
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.AddMarkupContent(1042, "\n            ");
						renderTreeBuilder.OpenElement(1043, "ul");
						renderTreeBuilder.AddAttribute(1044, "class", "cmp__logrows t-small");
						foreach (DossierCombo combo in member.Combos)
						{
							renderTreeBuilder.OpenElement(1045, "li");
							if (combo.CrossedOut)
							{
								renderTreeBuilder.OpenElement(1046, "s");
								renderTreeBuilder.AddAttribute(1047, "class", "t-ink-3");
								renderTreeBuilder.AddContent(1048, combo.Means);
								renderTreeBuilder.AddMarkupContent(1049, " · ");
								renderTreeBuilder.AddContent(1050, combo.Motive);
								renderTreeBuilder.AddMarkupContent(1051, " · ");
								renderTreeBuilder.AddContent(1052, combo.Opportunity);
								renderTreeBuilder.CloseElement();
							}
							else if (combo.Solution)
							{
								renderTreeBuilder.OpenElement(1053, "b");
								renderTreeBuilder.AddContent(1054, combo.Means);
								renderTreeBuilder.AddMarkupContent(1055, " · ");
								renderTreeBuilder.AddContent(1056, combo.Motive);
								renderTreeBuilder.AddMarkupContent(1057, " · ");
								renderTreeBuilder.AddContent(1058, combo.Opportunity);
								renderTreeBuilder.AddMarkupContent(1059, " — the mole");
								renderTreeBuilder.CloseElement();
							}
							else
							{
								renderTreeBuilder.OpenElement(1060, "span");
								renderTreeBuilder.AddContent(1061, combo.Means);
								renderTreeBuilder.AddMarkupContent(1062, " · ");
								renderTreeBuilder.AddContent(1063, combo.Motive);
								renderTreeBuilder.AddMarkupContent(1064, " · ");
								renderTreeBuilder.AddContent(1065, combo.Opportunity);
								renderTreeBuilder.CloseElement();
							}
							renderTreeBuilder.CloseElement();
						}
						renderTreeBuilder.CloseElement();
					}
				}));
				__builder.CloseComponent();
			}
			foreach (var map in Maps)
			{
				MapView view2 = map.View;
				__builder.OpenComponent<Panel>(1066);
				__builder.AddComponentParameter(1067, "Title", RuntimeHelpers.TypeCheck(map.Label));
				__builder.AddComponentParameter(1068, "Class", "cmp__log");
				__builder.AddAttribute(1069, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					if (!string.IsNullOrEmpty(view2.LastSetup))
					{
						renderTreeBuilder.OpenElement(1070, "p");
						renderTreeBuilder.AddAttribute(1071, "class", "t-small");
						renderTreeBuilder.AddContent(1072, view2.LastSetup);
						renderTreeBuilder.CloseElement();
					}
					renderTreeBuilder.OpenElement(1073, "ul");
					renderTreeBuilder.AddAttribute(1074, "class", "cmp__logrows t-small");
					foreach (MapScenario scenario2 in view2.Scenarios)
					{
						renderTreeBuilder.OpenElement(1075, "li");
						renderTreeBuilder.OpenElement(1076, "span");
						renderTreeBuilder.AddAttribute(1077, "class", "t-ink-3");
						renderTreeBuilder.AddContent(1078, scenario2.Name);
						renderTreeBuilder.AddMarkupContent(1079, " · ");
						renderTreeBuilder.OpenElement(1080, "span");
						renderTreeBuilder.AddAttribute(1081, "aria-label", $"{scenario2.Marks} of 3 progress marks");
						renderTreeBuilder.AddContent(1082, MarkBoxes(scenario2.Marks));
						renderTreeBuilder.CloseElement();
						if (!string.IsNullOrEmpty(scenario2.Villain))
						{
							renderTreeBuilder.OpenElement(1083, "span");
							renderTreeBuilder.AddMarkupContent(1084, " · ");
							renderTreeBuilder.AddContent(1085, scenario2.Villain);
							renderTreeBuilder.CloseElement();
						}
						renderTreeBuilder.CloseElement();
						if (scenario2.Completed)
						{
							renderTreeBuilder.AddMarkupContent(1086, "<b class=\"crun__won\">Completed</b>");
						}
						else if (scenario2.Failed)
						{
							renderTreeBuilder.OpenElement(1087, "b");
							renderTreeBuilder.AddAttribute(1088, "class", "crun__lost");
							renderTreeBuilder.AddContent(1089, "Failed");
							renderTreeBuilder.AddContent(1090, scenario2.FlippedByKingpin ? " (flipped by Kingpin)" : "");
							renderTreeBuilder.CloseElement();
						}
						else
						{
							renderTreeBuilder.AddMarkupContent(1091, "<span>Open</span>");
						}
						renderTreeBuilder.CloseElement();
					}
					renderTreeBuilder.OpenElement(1092, "li");
					renderTreeBuilder.AddMarkupContent(1093, "<span class=\"t-ink-3\">Kingpin</span> ");
					renderTreeBuilder.OpenElement(1094, "span");
					renderTreeBuilder.AddContent(1095, view2.Kingpin);
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.CloseElement();
					if (view2.Scenarios.Any((MapScenario s) => !string.IsNullOrEmpty(s.Environment)))
					{
						renderTreeBuilder.AddMarkupContent(1096, "<div class=\"t-label crun__sub\">Campaign environments</div>\n            ");
						renderTreeBuilder.OpenElement(1097, "ul");
						renderTreeBuilder.AddAttribute(1098, "class", "t-small");
						foreach (MapScenario item13 in view2.Scenarios.Where((MapScenario s) => !string.IsNullOrEmpty(s.Environment)))
						{
							renderTreeBuilder.OpenElement(1099, "li");
							renderTreeBuilder.OpenElement(1100, "b");
							renderTreeBuilder.AddContent(1101, item13.Name);
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.AddMarkupContent(1102, " — ");
							renderTreeBuilder.AddContent(1103, item13.Environment);
							renderTreeBuilder.CloseElement();
						}
						renderTreeBuilder.CloseElement();
					}
					renderTreeBuilder.AddMarkupContent(1104, "<div class=\"t-label crun__sub\">Allies and persona supports removed from the campaign</div>\n          ");
					renderTreeBuilder.OpenElement(1105, "p");
					renderTreeBuilder.AddAttribute(1106, "class", "t-small");
					renderTreeBuilder.AddContent(1107, (view2.Removed.Count == 0) ? "None." : string.Join(", ", view2.Removed));
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.AddMarkupContent(1108, "\n          ");
					renderTreeBuilder.OpenElement(1109, "ul");
					renderTreeBuilder.AddAttribute(1110, "class", "cmp__logrows t-small");
					renderTreeBuilder.OpenElement(1111, "li");
					renderTreeBuilder.AddMarkupContent(1112, "<span class=\"t-ink-3\">Trust Established?</span> ");
					renderTreeBuilder.OpenElement(1113, "b");
					renderTreeBuilder.AddContent(1114, view2.TrustEstablished ? "Yes" : "No");
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.AddMarkupContent(1115, "\n            ");
					renderTreeBuilder.OpenElement(1116, "li");
					renderTreeBuilder.AddMarkupContent(1117, "<span class=\"t-ink-3\">Mary Defeated?</span> ");
					renderTreeBuilder.OpenElement(1118, "b");
					renderTreeBuilder.AddContent(1119, view2.MaryDefeated ? "Yes" : "No");
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.CloseElement();
					if (!string.IsNullOrEmpty(view2.EnvironmentNote))
					{
						renderTreeBuilder.OpenElement(1120, "p");
						renderTreeBuilder.AddAttribute(1121, "class", "t-small t-ink-3");
						renderTreeBuilder.AddContent(1122, view2.EnvironmentNote);
						renderTreeBuilder.CloseElement();
					}
				}));
				__builder.CloseComponent();
			}
			foreach (var missionPanel in MissionPanels)
			{
				MissionsView view3 = missionPanel.View;
				__builder.OpenComponent<Panel>(1123);
				__builder.AddComponentParameter(1124, "Title", RuntimeHelpers.TypeCheck(missionPanel.Label));
				__builder.AddComponentParameter(1125, "Class", "cmp__log");
				__builder.AddAttribute(1126, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.OpenElement(1127, "p");
					renderTreeBuilder.AddAttribute(1128, "class", "t-small");
					renderTreeBuilder.OpenElement(1129, "b");
					renderTreeBuilder.AddContent(1130, view3.Missions.Count((MissionRow m) => m.Status == "Available" && m.Name != "Protect the Professor"));
					renderTreeBuilder.AddContent(1131, " of ");
					renderTreeBuilder.AddContent(1132, view3.Missions.Count((MissionRow m) => m.Name != "Protect the Professor"));
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.AddMarkupContent(1133, " missions still available\n            (Protect the Professor is reserved for scenario #5);\n            ");
					renderTreeBuilder.OpenElement(1134, "b");
					renderTreeBuilder.AddContent(1135, view3.Overseers.Count((OverseerRow o) => !o.Struck));
					renderTreeBuilder.AddContent(1136, " of ");
					renderTreeBuilder.AddContent(1137, view3.Overseers.Count);
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.AddMarkupContent(1138, " Overseers still at large.\n          ");
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.AddMarkupContent(1139, "\n          ");
					renderTreeBuilder.OpenElement(1140, "ul");
					renderTreeBuilder.AddAttribute(1141, "class", "cmp__logrows t-small");
					foreach (MissionRow mission in view3.Missions)
					{
						renderTreeBuilder.OpenElement(1142, "li");
						renderTreeBuilder.OpenElement(1143, "span");
						renderTreeBuilder.AddAttribute(1144, "class", "t-ink-3");
						renderTreeBuilder.AddContent(1145, mission.Name);
						renderTreeBuilder.CloseElement();
						if (mission.Status == "Defeated")
						{
							renderTreeBuilder.AddMarkupContent(1146, "<b class=\"crun__won\">Defeated</b> ");
							renderTreeBuilder.OpenElement(1147, "span");
							renderTreeBuilder.AddContent(1148, mission.Defeated);
							renderTreeBuilder.CloseElement();
						}
						else if (mission.Status == "Not defeated")
						{
							renderTreeBuilder.AddMarkupContent(1149, "<b class=\"crun__lost\">Not defeated</b> ");
							renderTreeBuilder.OpenElement(1150, "span");
							renderTreeBuilder.AddContent(1151, mission.NotDefeated);
							renderTreeBuilder.CloseElement();
						}
						else
						{
							renderTreeBuilder.OpenElement(1152, "span");
							renderTreeBuilder.AddContent(1153, (mission.Name == "Protect the Professor") ? "Scenario #5" : "Available");
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.AddContent(1154, " ");
							renderTreeBuilder.OpenElement(1155, "span");
							renderTreeBuilder.AddAttribute(1156, "class", "t-ink-3");
							renderTreeBuilder.AddMarkupContent(1157, "· Setup: ");
							renderTreeBuilder.AddContent(1158, mission.Setup);
							renderTreeBuilder.CloseElement();
						}
						renderTreeBuilder.CloseElement();
					}
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.AddMarkupContent(1159, "\n          ");
					renderTreeBuilder.AddMarkupContent(1160, "<div class=\"t-label crun__sub\">Available Overseer minions</div>\n          ");
					renderTreeBuilder.OpenElement(1161, "ul");
					renderTreeBuilder.AddAttribute(1162, "class", "cmp__logrows t-small");
					foreach (OverseerRow overseer in view3.Overseers)
					{
						renderTreeBuilder.OpenElement(1163, "li");
						if (overseer.Struck)
						{
							renderTreeBuilder.OpenElement(1164, "s");
							renderTreeBuilder.AddAttribute(1165, "class", "t-ink-3");
							renderTreeBuilder.AddContent(1166, overseer.Name);
							renderTreeBuilder.CloseElement();
							renderTreeBuilder.AddContent(1167, " ");
							renderTreeBuilder.AddMarkupContent(1168, "<span class=\"t-ink-3\">defeated</span>");
						}
						else
						{
							renderTreeBuilder.OpenElement(1169, "span");
							renderTreeBuilder.AddContent(1170, overseer.Name);
							renderTreeBuilder.CloseElement();
						}
						renderTreeBuilder.CloseElement();
					}
					renderTreeBuilder.CloseElement();
				}));
				__builder.CloseComponent();
			}
			__builder.OpenComponent<Panel>(1171);
			__builder.AddComponentParameter(1172, "Title", "Campaign log");
			__builder.AddComponentParameter(1173, "Class", "cmp__log");
			__builder.AddAttribute(1174, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				if (VisibleLog.Count == 0)
				{
					renderTreeBuilder.AddMarkupContent(1175, "<p class=\"t-small t-ink-3\">Nothing recorded yet.</p>");
					return;
				}
				foreach (IGrouping<int, CampaignLogEntryDto> item14 in from e in VisibleLog
					group e by e.Seat.GetValueOrDefault() into g
					orderby g.Key
					select g)
				{
					renderTreeBuilder.OpenElement(1176, "div");
					renderTreeBuilder.AddAttribute(1177, "class", "t-label crun__sub");
					renderTreeBuilder.AddContent(1178, (item14.Key == 0) ? "The table" : SeatName(item14.Key));
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.AddMarkupContent(1179, "\n            ");
					renderTreeBuilder.OpenElement(1180, "ul");
					renderTreeBuilder.AddAttribute(1181, "class", "cmp__logrows t-small");
					foreach (CampaignLogEntryDto item15 in item14)
					{
						renderTreeBuilder.OpenElement(1182, "li");
						renderTreeBuilder.OpenElement(1183, "span");
						renderTreeBuilder.AddAttribute(1184, "class", "t-ink-3");
						renderTreeBuilder.AddContent(1185, item15.Label ?? Humanize(item15.Key));
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.AddMarkupContent(1186, "\n                  ");
						renderTreeBuilder.OpenElement(1187, "b");
						renderTreeBuilder.AddContent(1188, ValueText(item15.Value));
						renderTreeBuilder.CloseElement();
						renderTreeBuilder.CloseElement();
					}
					renderTreeBuilder.CloseElement();
				}
			}));
			__builder.CloseComponent();
			__builder.OpenElement(1189, "div");
			__builder.AddAttribute(1190, "class", "cmp__abandon");
			if (run.IsHost)
			{
				__builder.OpenElement(1191, "div");
				__builder.AddAttribute(1192, "class", "crun__rename");
				__builder.OpenElement(1193, "label");
				__builder.AddAttribute(1194, "class", "field");
				__builder.AddMarkupContent(1195, "<span class=\"t-label\">Name this run</span>\n              ");
				__builder.OpenElement(1196, "input");
				__builder.AddAttribute(1197, "class", "field__input");
				__builder.AddAttribute(1198, "type", "text");
				__builder.AddAttribute(1199, "maxlength", "100");
				__builder.AddAttribute(1200, "placeholder", run.CampaignTitle);
				__builder.AddAttribute(1201, "value", BindConverter.FormatValue(renameText));
				__builder.AddAttribute(1202, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					renameText = __value;
				}, renameText));
				__builder.SetUpdatesAttributeName("value");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(1203, "\n            ");
				__builder.OpenComponent<Button>(1204);
				__builder.AddComponentParameter(1205, "Size", "sm");
				__builder.AddComponentParameter(1206, "Weight", "quiet");
				__builder.AddComponentParameter(1207, "Disabled", RuntimeHelpers.TypeCheck(busy));
				__builder.AddComponentParameter(1208, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Rename)));
				__builder.AddAttribute(1209, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(1210, "Save name");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
			}
			if (run.IsHost && run.Status == "Active")
			{
				__builder.OpenElement(1211, "p");
				__builder.AddAttribute(1212, "class", "t-small");
				__builder.OpenElement(1213, "button");
				__builder.AddAttribute(1214, "type", "button");
				__builder.AddAttribute(1215, "class", "t-small t-ink-3");
				__builder.AddAttribute(1216, "disabled", busy);
				__builder.AddAttribute(1217, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)CopyRun));
				__builder.AddContent(1218, "Make a practice copy");
				__builder.CloseElement();
				__builder.AddMarkupContent(1219, "\n            ");
				__builder.AddMarkupContent(1220, "<span class=\"t-tiny t-ink-3\">A second run at this chapter, to try it as often as you like. Nothing in the copy counts.</span>");
				__builder.CloseElement();
				if (!confirmAbandon)
				{
					__builder.OpenElement(1221, "button");
					__builder.AddAttribute(1222, "type", "button");
					__builder.AddAttribute(1223, "class", "t-small t-ink-3");
					__builder.AddAttribute(1224, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						confirmAbandon = true;
					}));
					__builder.AddContent(1225, "Abandon this run");
					__builder.CloseElement();
				}
				else
				{
					__builder.AddMarkupContent(1226, "<p class=\"t-small\">\n              Abandoning ends this run: no more chapters can be played in it. Its campaign log stays\n              readable here, and your other runs are not affected.\n            </p>\n            ");
					__builder.OpenComponent<Button>(1227);
					__builder.AddComponentParameter(1228, "Weight", "danger");
					__builder.AddComponentParameter(1229, "Size", "sm");
					__builder.AddComponentParameter(1230, "Disabled", RuntimeHelpers.TypeCheck(busy));
					__builder.AddComponentParameter(1231, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Abandon)));
					__builder.AddAttribute(1232, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(1233, "Abandon it");
					}));
					__builder.CloseComponent();
					__builder.AddMarkupContent(1234, "\n            ");
					__builder.OpenComponent<Button>(1235);
					__builder.AddComponentParameter(1236, "Weight", "quiet");
					__builder.AddComponentParameter(1237, "Size", "sm");
					__builder.AddComponentParameter(1238, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
					{
						confirmAbandon = false;
					})));
					__builder.AddAttribute(1239, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(1240, "Keep playing");
					}));
					__builder.CloseComponent();
				}
			}
			else if (!run.IsHost && run.Status == "Active")
			{
				if (!confirmLeave)
				{
					__builder.OpenElement(1241, "button");
					__builder.AddAttribute(1242, "type", "button");
					__builder.AddAttribute(1243, "class", "t-small t-ink-3");
					__builder.AddAttribute(1244, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						confirmLeave = true;
					}));
					__builder.AddContent(1245, "Leave this run");
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(1246, "p");
					__builder.AddAttribute(1247, "class", "t-small");
					__builder.AddContent(1248, "Your seat goes back to ");
					__builder.AddContent(1249, run.HostName);
					__builder.AddContent(1250, ", who plays your hero's hand until someone takes it.");
					__builder.CloseElement();
					__builder.AddMarkupContent(1251, "\n            ");
					__builder.OpenComponent<Button>(1252);
					__builder.AddComponentParameter(1253, "Weight", "danger");
					__builder.AddComponentParameter(1254, "Size", "sm");
					__builder.AddComponentParameter(1255, "Disabled", RuntimeHelpers.TypeCheck(busy));
					__builder.AddComponentParameter(1256, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Leave)));
					__builder.AddAttribute(1257, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(1258, "Leave");
					}));
					__builder.CloseComponent();
					__builder.AddMarkupContent(1259, "\n            ");
					__builder.OpenComponent<Button>(1260);
					__builder.AddComponentParameter(1261, "Weight", "quiet");
					__builder.AddComponentParameter(1262, "Size", "sm");
					__builder.AddComponentParameter(1263, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
					{
						confirmLeave = false;
					})));
					__builder.AddAttribute(1264, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(1265, "Stay");
					}));
					__builder.CloseComponent();
				}
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(1266, "\n\n");
		__builder.OpenComponent<Peek>(1267);
		__builder.AddComponentParameter(1268, "State", RuntimeHelpers.TypeCheck(_peek));
		__builder.CloseComponent();
		__builder.AddMarkupContent(1269, "\n\n");
		__builder.AddMarkupContent(1270, "<style>\n  /* Card choices on the interlude: a tile per option. Tokens only, so both themes hold. */\n  .ccard__how { margin: var(--s-2) 0 0; }\n  .ccard__subject { display: flex; align-items: center; gap: var(--s-2); margin-top: var(--s-2); }\n  .ccard__filters { display: flex; flex-wrap: wrap; align-items: center; gap: var(--s-2); margin-top: var(--s-2); }\n  .ccard__search { flex: 1 1 14rem; min-width: 0; max-width: 22rem; }\n  .ccard__chips { display: flex; flex-wrap: wrap; gap: var(--s-1); }\n  .ccard__chip {\n    min-height: 32px; padding: 0 var(--s-2); border-radius: var(--r-chip);\n    border: 1px solid var(--line-2); background: var(--surface-raised); color: var(--ink-2);\n    font: inherit; font-size: var(--fs-small); cursor: pointer;\n  }\n  .ccard__chip.is-on { border-color: var(--accent); color: var(--ink-1); background: var(--accent-soft); }\n  .ccard__chip--aggression { box-shadow: inset 3px 0 0 var(--aspect-aggression); }\n  .ccard__chip--justice { box-shadow: inset 3px 0 0 var(--aspect-justice); }\n  .ccard__chip--leadership { box-shadow: inset 3px 0 0 var(--aspect-leadership); }\n  .ccard__chip--protection { box-shadow: inset 3px 0 0 var(--aspect-protection); }\n  .ccard__chip--basic { box-shadow: inset 3px 0 0 var(--aspect-basic); }\n\n  .ccard__grid {\n    display: grid; gap: var(--s-3); margin-top: var(--s-3);\n    grid-template-columns: repeat(auto-fill, minmax(132px, 1fr));\n  }\n  .ccard__grid--scroll {\n    max-height: min(70dvh, 760px); overflow-y: auto; overscroll-behavior: contain;\n    padding: var(--s-2); border: 1px solid var(--line-1); border-radius: var(--r-inset); background: var(--surface-inset);\n  }\n  .ccard {\n    position: relative; display: flex; flex-direction: column; gap: var(--s-1); min-width: 0;\n    padding: var(--s-1); border-radius: var(--r-card); border: 2px solid transparent;\n  }\n  .ccard--wide { grid-column: span 2; }\n  .ccard.is-mine { border-color: var(--line-3); background: var(--surface-raised); }\n  .ccard.is-decided { border-color: var(--accent); background: var(--accent-soft); }\n  .ccard__pick {\n    display: flex; flex-direction: column; gap: var(--s-1); width: 100%; min-width: 0;\n    padding: 0; border: 0; background: none; color: inherit; font: inherit; text-align: left; cursor: pointer;\n  }\n  .ccard__pick:disabled { cursor: default; opacity: .7; }\n  .ccard__pick:focus-visible { outline: 2px solid var(--focus-ring); outline-offset: var(--focus-offset); border-radius: var(--r-card); }\n  .ccard__art {\n    display: block; width: 100%; aspect-ratio: .716; object-fit: cover;\n    border-radius: var(--r-card); background: var(--surface-inset); box-shadow: var(--e-card);\n  }\n  .ccard--wide .ccard__art { aspect-ratio: 1.397; }\n  .ccard__name { font-size: var(--fs-small); line-height: var(--lh-caption); color: var(--ink-1); overflow-wrap: anywhere; }\n  .ccard__text {\n    display: flex; align-items: center; min-height: 72px; padding: var(--s-2);\n    border: 1px dashed var(--line-2); border-radius: var(--r-card); font-size: var(--fs-small); color: var(--ink-1);\n  }\n  .ccard__more { display: flex; flex-wrap: wrap; gap: var(--s-1); }\n  .ccard__thumb {\n    display: block; height: 64px; width: auto; aspect-ratio: .716; object-fit: cover;\n    border-radius: var(--r-inset); background: var(--surface-inset); cursor: zoom-in;\n  }\n  .ccard__thumb--wide { aspect-ratio: 1.397; }\n  .ccard__tags { display: flex; flex-wrap: wrap; gap: var(--s-1); }\n  .ccard__tag {\n    font-size: var(--fs-tiny); line-height: 1.4; padding: 1px var(--s-1); border-radius: var(--r-chip);\n    background: var(--surface-inset); color: var(--ink-2); border: 1px solid var(--line-1);\n  }\n  .ccard__tag--decided { background: var(--accent); color: var(--on-accent); border-color: var(--accent); }\n\n  .ccard__owned { list-style: none; margin: var(--s-1) 0 0; padding: 0; display: flex; flex-wrap: wrap; gap: var(--s-2); }\n  .ccard__ownedcard { display: flex; align-items: center; gap: var(--s-1); min-width: 0; }\n  .ccard__ownedcard .t-small { overflow-wrap: anywhere; }\n  .ccard__mini {\n    display: block; height: 44px; width: auto; aspect-ratio: .716; object-fit: cover;\n    border-radius: var(--r-inset); background: var(--surface-inset); cursor: zoom-in;\n  }\n\n  @media (max-width: 520px) {\n    .ccard__grid { grid-template-columns: repeat(auto-fill, minmax(104px, 1fr)); gap: var(--s-2); }\n    .ccard--wide { grid-column: 1 / -1; }\n    .ccard__thumb { height: 52px; }\n  }\n</style>");
	}

	private string? PendingHero(int seatNumber)
	{
		CampaignRunDto? campaignRunDto = run;
		if (campaignRunDto == null || !campaignRunDto.IsHost)
		{
			return null;
		}
		int num = seatNumber - 1;
		if (tableMode && num > 0)
		{
			return null;
		}
		if (num < 0 || num >= launchSeats.Count || !launchSeats[num].IsReady)
		{
			return null;
		}
		return launchSeats[num].HeroName;
	}

	private static List<CampaignLogChangeDto> ShownChanges(CampaignChapterResultDto last)
	{
		return last.Changes.Where((CampaignLogChangeDto c) => !c.Key.EndsWith("Track") && !c.Key.EndsWith("Dossier") && !c.Key.EndsWith("Map") && !c.Key.EndsWith("Missions")).ToList();
	}

	private static string MarkBoxes(int marks)
	{
		return string.Concat(from i in Enumerable.Range(1, 3)
			select (i > marks) ? "☐" : "☒");
	}

	protected override async Task OnInitializedAsync()
	{
		isAuthenticated = (await AuthState.GetAuthenticationStateAsync()).User.Identity?.IsAuthenticated ?? false;
		try
		{
			await Recents.LoadAsync();
		}
		catch
		{
		}
		if (isAuthenticated)
		{
			await Load();
			tableMode = StyleQuery == "table" && (run?.IsHost ?? false);
			ResetLaunchSeats();
			if (StyleQuery == "hands" && Locked.Count == 0 && launchSeats.Count < 2)
			{
				launchSeats.Add(new LaunchSeat());
			}
			if (HandsQuery.Length > 0)
			{
				await Load();
			}
			await TakeDeckFromBuilder();
			await WatchAsync();
		}
		loaded = true;
	}

	private async Task Load()
	{
		_ = 3;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.GetAsync($"api/campaigns/runs/{RunId}/interlude{HandsQuery}");
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				string text = ((httpResponseMessage.StatusCode != HttpStatusCode.NotFound) ? (await httpResponseMessage.Content.ReadAsStringAsync()) : "That campaign run could not be found, or you are not in it.");
				error = text;
				interlude = null;
			}
			else
			{
				Apply(await httpResponseMessage.Content.ReadFromJsonAsync<CampaignInterludeDto>());
				detail = await Http.GetFromJsonAsync<CampaignDetailDto>($"api/campaigns/runs/{RunId}");
			}
		}
		catch (Exception ex)
		{
			error = "That campaign run could not be loaded: " + ex.Message;
		}
	}

	private void Apply(CampaignInterludeDto? dto)
	{
		if (dto != null)
		{
			interlude = dto;
			if (dto.SupportAsk)
			{
				showSupport = true;
			}
			if (string.IsNullOrEmpty(renameText))
			{
				renameText = dto.Run.Name ?? "";
			}
		}
	}

	private void ResetLaunchSeats()
	{
		if (run == null)
		{
			return;
		}
		List<LaunchSeat> list = launchSeats.ToList();
		launchSeats.Clear();
		int val = ((Locked.Count > 0) ? Locked.Count : Math.Max(MinHands, list.Count));
		for (int i = 0; i < Math.Max(1, val); i++)
		{
			string text = ((i < Locked.Count) ? Locked[i] : null);
			LaunchSeat launchSeat = list.ElementAtOrDefault(i);
			if (launchSeat != null && (text == null || string.Equals(launchSeat.HeroName, text, StringComparison.OrdinalIgnoreCase)))
			{
				launchSeat.LockedHero = text;
				launchSeats.Add(launchSeat);
			}
			else
			{
				launchSeats.Add(new LaunchSeat
				{
					HeroName = text,
					LockedHero = text
				});
			}
		}
	}

	private async Task TakeDeckFromBuilder()
	{
		if (string.IsNullOrWhiteSpace(DeckQuery))
		{
			return;
		}
		int num = Math.Max(1, SeatQuery ?? 1) - 1;
		CampaignRunDto? campaignRunDto = run;
		if (campaignRunDto != null && campaignRunDto.IsHost && !(run.Status != "Active"))
		{
			while (launchSeats.Count <= num && launchSeats.Count < 4 && Locked.Count == 0)
			{
				launchSeats.Add(new LaunchSeat());
			}
			if (num < launchSeats.Count)
			{
				await UseDeck(launchSeats[num], DeckQuery);
			}
		}
	}

	private async Task WatchAsync()
	{
		Hub.OnCampaignRunUpdated += OnRunUpdated;
		try
		{
			if (!Hub.IsConnected)
			{
				await Hub.StartAsync();
			}
			await Hub.WatchCampaignRunAsync(RunId);
			watching = true;
		}
		catch
		{
		}
	}

	private void OnRunUpdated(int runId, string what)
	{
		if (runId == RunId)
		{
			InvokeAsync(async () =>
			{
				await Load();
				ResetLaunchSeats();
				StateHasChanged();
			});
		}
	}

	public void Dispose()
	{
		Hub.OnCampaignRunUpdated -= OnRunUpdated;
		if (watching)
		{
			UnwatchAsync();
		}
	}

	private async Task UnwatchAsync()
	{
		try
		{
			await Hub.UnwatchCampaignRunAsync(RunId);
		}
		catch
		{
		}
	}

	private string MyVote(CampaignInterludeChoiceDto c)
	{
		return c.Votes.FirstOrDefault((CampaignVoteDto v) => v.IsYou)?.Value ?? "";
	}

	private static bool HasCards(CampaignInterludeChoiceDto c)
	{
		return c.Options.Any((CampaignChoiceOptionDto o) => o.Cards.Count > 0);
	}

	private static bool SameValue(string? a, string? b)
	{
		return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
	}

	private static List<string> FacetsOf(CampaignInterludeChoiceDto c, Func<CampaignOptionCardDto, string?> facet)
	{
		return (from o in c.Options
			select o.Cards.FirstOrDefault() into f
			where f != null
			select facet(f) into v
			where !string.IsNullOrWhiteSpace(v)
			select (v)).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy((string v) => v, StringComparer.OrdinalIgnoreCase).ToList();
	}

	private List<CampaignChoiceOptionDto> FilteredOptions(CampaignInterludeChoiceDto c)
	{
		if (c.Options.Count <= 12)
		{
			return c.Options;
		}
		string search = _search.GetValueOrDefault(c.Id)?.Trim();
		string aspect = _aspect.GetValueOrDefault(c.Id);
		string type = _type.GetValueOrDefault(c.Id);
		return c.Options.Where((CampaignChoiceOptionDto o) =>
		{
			CampaignOptionCardDto campaignOptionCardDto = o.Cards.FirstOrDefault();
			if (!string.IsNullOrEmpty(search) && !o.Label.Contains(search, StringComparison.OrdinalIgnoreCase) && !(campaignOptionCardDto?.Name ?? "").Contains(search, StringComparison.OrdinalIgnoreCase))
			{
				return false;
			}
			if (aspect != null && !SameValue(campaignOptionCardDto?.Aspect, aspect))
			{
				return false;
			}
			return (type == null || SameValue(campaignOptionCardDto?.Type, type)) ? true : false;
		}).ToList();
	}

	private static void ToggleFacet(Dictionary<string, string> facet, string choiceId, string value)
	{
		if (facet.TryGetValue(choiceId, out string value2) && value2 == value)
		{
			facet.Remove(choiceId);
		}
		else
		{
			facet[choiceId] = value;
		}
	}

	private static string AspectSlug(string aspect)
	{
		return new string(aspect.ToLowerInvariant().Where(char.IsLetter).ToArray());
	}

	private static string TileName(CampaignChoiceOptionDto o, CampaignOptionCardDto face)
	{
		if (o.Label.Length > 48)
		{
			return face.Name;
		}
		return o.Label;
	}

	private Task TapOption(CampaignInterludeChoiceDto c, CampaignChoiceOptionDto o, bool picked)
	{
		if (_peek.Pinned)
		{
			return Task.CompletedTask;
		}
		string value = (picked ? "" : o.Value);
		if (!c.YouDecide)
		{
			return Vote(c, value);
		}
		return Decide(c, value);
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (!firstRender)
		{
			return;
		}
		try
		{
			CardPeek peek = _peek;
			peek.Viewport = await JSRuntimeExtensions.InvokeAsync<double>(JS, "mcUi.viewportWidth", Array.Empty<object>());
		}
		catch
		{
		}
	}

	private static string OptionLabel(CampaignInterludeChoiceDto c, string value)
	{
		return c.Options.FirstOrDefault((CampaignChoiceOptionDto o) => string.Equals(o.Value, value, StringComparison.OrdinalIgnoreCase))?.Label ?? value;
	}

	private Task Vote(CampaignInterludeChoiceDto c, string? value)
	{
		return SendChoice("vote", c, value);
	}

	private Task Decide(CampaignInterludeChoiceDto c, string? value)
	{
		return SendChoice("decide", c, value);
	}

	private async Task SendChoice(string action, CampaignInterludeChoiceDto c, string? value)
	{
		busy = true;
		actionError = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync($"api/campaigns/runs/{RunId}/interlude/{action}{HandsQuery}", new CampaignChoiceRequest
			{
				Key = c.Key,
				Seat = c.Seat,
				Value = value
			});
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				Apply(await httpResponseMessage.Content.ReadFromJsonAsync<CampaignInterludeDto>());
				return;
			}
			actionError = await httpResponseMessage.Content.ReadAsStringAsync();
			await Load();
		}
		catch (Exception ex)
		{
			actionError = ex.Message;
		}
		finally
		{
			busy = false;
		}
	}

	private static string MarketCardName(CampaignMarketDto market, string code)
	{
		return market.Cards.FirstOrDefault((CampaignMarketCardDto c) => c.Code == code)?.Name ?? code;
	}

	private void PickMarketCard(int seat, string code)
	{
		if (!_peek.Pinned)
		{
			if (marketPicks.GetValueOrDefault(seat) == code)
			{
				marketPicks.Remove(seat);
			}
			else
			{
				marketPicks[seat] = code;
			}
		}
	}

	private async Task BuyPicked(int seat)
	{
		string valueOrDefault = marketPicks.GetValueOrDefault(seat);
		if (!string.IsNullOrEmpty(valueOrDefault))
		{
			await SendMarket(seat, "buy", valueOrDefault);
			marketPicks.Remove(seat);
		}
	}

	private async Task SendMarket(int seat, string action, string? code)
	{
		busy = true;
		actionError = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync($"api/campaigns/runs/{RunId}/market{HandsQuery}", new CampaignMarketRequest
			{
				Seat = seat,
				Action = action,
				Code = code
			});
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				Apply(await httpResponseMessage.Content.ReadFromJsonAsync<CampaignInterludeDto>());
				return;
			}
			actionError = await httpResponseMessage.Content.ReadAsStringAsync();
			await Load();
		}
		catch (Exception ex)
		{
			actionError = ex.Message;
		}
		finally
		{
			busy = false;
		}
	}

	private Task PressCooperationBox(string requirementId, CampaignCooperationVictoryCardDto? holder, CampaignCooperationVictoryCardDto? picked)
	{
		if (picked == null)
		{
			return Task.CompletedTask;
		}
		coopPick = picked.Index;
		if (holder != picked)
		{
			return SendCooperation(0, "assign", null, picked.Index, requirementId);
		}
		return SendCooperation(0, "assign", null, picked.Index, "");
	}

	private async Task SendCooperation(int seat, string action, string? code, int index, string? requirementId)
	{
		if (_peek.Pinned)
		{
			return;
		}
		busy = true;
		actionError = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync($"api/campaigns/runs/{RunId}/cooperation{HandsQuery}", new CampaignCooperationRequest
			{
				Seat = seat,
				Action = action,
				Code = code,
				Index = index,
				RequirementId = requirementId
			});
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				Apply(await httpResponseMessage.Content.ReadFromJsonAsync<CampaignInterludeDto>());
				return;
			}
			actionError = await httpResponseMessage.Content.ReadAsStringAsync();
			await Load();
		}
		catch (Exception ex)
		{
			actionError = ex.Message;
		}
		finally
		{
			busy = false;
		}
	}

	private async Task CopyRun()
	{
		busy = true;
		actionError = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync($"api/campaigns/runs/{RunId}/copy", new { });
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				actionError = (await httpResponseMessage.Content.ReadAsStringAsync()).Trim('"');
				return;
			}
			CampaignRunDto campaignRunDto = await httpResponseMessage.Content.ReadFromJsonAsync<CampaignRunDto>();
			if (campaignRunDto != null)
			{
				Navigation.NavigateTo($"/campaigns/run/{campaignRunDto.Id}", forceLoad: true);
			}
		}
		catch (Exception ex)
		{
			actionError = ex.Message;
		}
		finally
		{
			busy = false;
		}
	}

	private async Task SetTableMode(bool on)
	{
		tableMode = on;
		launchError = null;
		if (Locked.Count == 0 && launchSeats.Count > 1 && interlude?.NextChapter != null)
		{
			await Load();
		}
	}

	private async Task AddHand()
	{
		launchSeats.Add(new LaunchSeat());
		await ReloadForHands();
	}

	private async Task RemoveHand(int index)
	{
		launchSeats.RemoveAt(index);
		await ReloadForHands();
	}

	private async Task ReloadForHands()
	{
		if (Locked.Count <= 0 && !tableMode && interlude?.NextChapter != null)
		{
			await Load();
		}
	}

	private void ClearSeat(LaunchSeat seat)
	{
		seat.HeroName = seat.LockedHero;
		seat.DeckId = null;
		seat.Aspect = null;
		seat.DeckName = null;
		seat.Error = null;
		seat.Input = "";
	}

	private Task SeatKeyUp(KeyboardEventArgs e, LaunchSeat seat)
	{
		if (!(e.Key == "Enter"))
		{
			return Task.CompletedTask;
		}
		return ValidateSeat(seat);
	}

	private Task UseDeck(LaunchSeat seat, string deckId)
	{
		seat.Input = deckId;
		return ValidateSeat(seat);
	}

	private async Task ValidateSeat(LaunchSeat seat)
	{
		if (string.IsNullOrWhiteSpace(seat.Input))
		{
			return;
		}
		if (!MarvelCdbDeckInput.TryExtractDeckId(seat.Input, out var deckId))
		{
			seat.Error = "Enter a MarvelCDB deck ID, or a deck URL from MarvelCDB (marvelcdb.com/decklist/view/... or marvelcdb.com/deck/view/...) or MC4DB (mc4db.merlindumesnil.net/deck/view/...).";
			return;
		}
		seat.IsValidating = true;
		seat.Error = null;
		StateHasChanged();
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/challenge/validate-deck", new
			{
				DeckId = deckId
			});
			ValidateResponse validateResponse = ((!httpResponseMessage.IsSuccessStatusCode) ? null : (await httpResponseMessage.Content.ReadFromJsonAsync<ValidateResponse>()));
			ValidateResponse validateResponse2 = validateResponse;
			if (validateResponse2 != null && validateResponse2.IsValid && !string.IsNullOrEmpty(validateResponse2.HeroName))
			{
				if (string.IsNullOrEmpty(seat.LockedHero) || string.Equals(seat.LockedHero, validateResponse2.HeroName, StringComparison.OrdinalIgnoreCase))
				{
					seat.DeckId = deckId;
					seat.HeroName = validateResponse2.HeroName;
					seat.Aspect = validateResponse2.Aspect;
					seat.DeckName = validateResponse2.DeckName;
					seat.Input = "";
					try
					{
						await Recents.RememberAsync(deckId, validateResponse2.HeroName, validateResponse2.Aspect, validateResponse2.Aspect2, validateResponse2.DeckName);
						return;
					}
					catch
					{
						return;
					}
				}
				seat.Error = "This seat is locked to " + seat.LockedHero + " for the whole campaign.";
			}
			else
			{
				seat.Error = validateResponse2?.Error ?? validateResponse2?.Errors?.FirstOrDefault() ?? "That deck could not be loaded.";
			}
		}
		catch (Exception ex)
		{
			seat.Error = "Error: " + ex.Message;
		}
		finally
		{
			seat.IsValidating = false;
		}
	}

	private async Task Launch()
	{
		if (run == null)
		{
			return;
		}
		busy = true;
		launchError = null;
		try
		{
			LaunchChapterRequest value = new LaunchChapterRequest
			{
				CampaignId = run.CampaignId,
				Seats = launchSeats.Select((LaunchSeat s) => new CampaignSeatRequest
				{
					HeroName = s.HeroName,
					Aspect = (s.Aspect ?? "aggression"),
					DeckId = s.DeckId
				}).ToList()
			};
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync($"api/campaigns/runs/{RunId}/launch", value);
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				launchError = await httpResponseMessage.Content.ReadAsStringAsync();
				return;
			}
			LaunchChapterResponse launchChapterResponse = await httpResponseMessage.Content.ReadFromJsonAsync<LaunchChapterResponse>();
			if (launchChapterResponse != null)
			{
				Navigation.NavigateTo("/game/" + launchChapterResponse.GameId);
			}
		}
		catch (Exception ex)
		{
			launchError = ex.Message;
		}
		finally
		{
			busy = false;
		}
	}

	private async Task OpenTable()
	{
		if (run == null || launchSeats.Count == 0 || !launchSeats[0].IsReady)
		{
			return;
		}
		LaunchSeat launchSeat = launchSeats[0];
		busy = true;
		launchError = null;
		try
		{
			string text = await TableLauncher.OpenAsync(GameApi, detail?.Title ?? run.CampaignTitle ?? "Campaign", "", new List<string>(), "Standard", launchSeat.HeroName, launchSeat.Aspect, launchSeat.DeckId, null, null, Math.Max(1, SeatViews.Count - 1), null, endeavorExpert: false, 1, 0, RunId);
			if (text != null)
			{
				Navigation.NavigateTo("/game/" + text);
			}
			else
			{
				launchError = "The table could not be opened. Check that every seat has a member, then try again.";
			}
		}
		catch (Exception ex)
		{
			launchError = ex.Message;
		}
		finally
		{
			busy = false;
		}
	}

	private Task ReleaseChapter()
	{
		return Post($"api/campaigns/runs/{RunId}/release", new { });
	}

	private Task Invite(bool regenerate)
	{
		return Post($"api/campaigns/runs/{RunId}/invite{(regenerate ? "?regenerate=true" : "")}", new { });
	}

	private async Task RevokeInvite()
	{
		busy = true;
		actionError = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.DeleteAsync($"api/campaigns/runs/{RunId}/invite");
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				actionError = await httpResponseMessage.Content.ReadAsStringAsync();
			}
			await Load();
		}
		catch (Exception ex)
		{
			actionError = ex.Message;
		}
		finally
		{
			busy = false;
		}
	}

	private async Task CopyInvite()
	{
		try
		{
			await JS.InvokeVoidAsync("navigator.clipboard.writeText", InviteLink);
			copied = true;
		}
		catch
		{
			actionError = "Copy this link: " + InviteLink;
		}
	}

	private Task RemoveMember(int seatNumber)
	{
		return Post($"api/campaigns/runs/{RunId}/seats/{seatNumber}/remove", new { });
	}

	private Task Rename()
	{
		return Post($"api/campaigns/runs/{RunId}/rename", new RenameCampaignRunRequest
		{
			Name = renameText
		});
	}

	private Task Abandon()
	{
		return Post($"api/campaigns/runs/{RunId}/abandon", new DeleteCampaignRunRequest
		{
			Confirm = RunId.ToString()
		});
	}

	private async Task DeleteRun()
	{
		busy = true;
		actionError = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync($"api/campaigns/runs/{RunId}/delete", new DeleteCampaignRunRequest
			{
				Confirm = RunId.ToString()
			});
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				Navigation.NavigateTo("/campaigns");
			}
			else
			{
				actionError = await httpResponseMessage.Content.ReadAsStringAsync();
			}
		}
		catch (Exception ex)
		{
			actionError = ex.Message;
		}
		finally
		{
			busy = false;
			confirmDelete = false;
		}
	}

	private async Task Leave()
	{
		busy = true;
		actionError = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync($"api/campaigns/runs/{RunId}/leave", new { });
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				Navigation.NavigateTo("/campaigns");
			}
			else
			{
				actionError = await httpResponseMessage.Content.ReadAsStringAsync();
			}
		}
		catch (Exception ex)
		{
			actionError = ex.Message;
		}
		finally
		{
			busy = false;
			confirmLeave = false;
		}
	}

	private async Task Post(string url, object body)
	{
		busy = true;
		actionError = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync(url, body);
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				actionError = await httpResponseMessage.Content.ReadAsStringAsync();
			}
			await Load();
			ResetLaunchSeats();
		}
		catch (Exception ex)
		{
			actionError = ex.Message;
		}
		finally
		{
			busy = false;
			confirmAbandon = false;
		}
	}

	private Task SupportClicked()
	{
		return Support.TrackClickAsync("campaign-complete");
	}

	private string SeatName(int seat)
	{
		string text = SeatViews.FirstOrDefault((CampaignSeatDto x) => x.SeatNumber == seat)?.HeroName;
		if (text != null && text.Length > 0)
		{
			return $"Player {seat} ({text})";
		}
		return $"Player {seat}";
	}

	private string SeatSuffix(int? seat)
	{
		if (seat.HasValue)
		{
			int valueOrDefault = seat.GetValueOrDefault();
			return " · " + SeatName(valueOrDefault);
		}
		return "";
	}

	private string SeatHolder(CampaignSeatDto seat)
	{
		if (seat.IsYou)
		{
			return "you";
		}
		if (seat.HasMember)
		{
			return seat.MemberName ?? "a member";
		}
		if (seat.SeatNumber != 1)
		{
			CampaignRunDto? campaignRunDto = run;
			return "a hand " + ((campaignRunDto != null && campaignRunDto.IsHost) ? "you play" : (run?.HostName + " plays"));
		}
		return seat.MemberName ?? "the host";
	}

	private string DeckBuilderHref(CampaignSeatDto seat)
	{
		return $"/decks/new?hero={Uri.EscapeDataString(seat.HeroName ?? "")}&campaignRun={RunId}&campaignSeat={seat.SeatNumber}&returnUrl={Uri.EscapeDataString($"/campaigns/run/{RunId}?seat={seat.SeatNumber}")}";
	}

	private static string MapClass(CampaignChapterDto ch)
	{
		if (!ch.IsComplete)
		{
			if (!ch.IsCurrent)
			{
				return "crun__mapstep--locked";
			}
			return "crun__mapstep--now";
		}
		return "crun__mapstep--done";
	}

	private static string StatusLabel(string status)
	{
		return status switch
		{
			"Won" => "Won",
			"Lost" => "Lost",
			"Abandoned" => "Abandoned",
			_ => "In progress",
		};
	}

	private static string OutcomeLabel(string outcome)
	{
		return outcome switch
		{
			"won" => "the campaign is won",
			"lost" => "the campaign is over",
			"replay" => "this chapter can be played again",
			_ => "the campaign moves on",
		};
	}

	private async Task ChangeDifficulty(ChangeEventArgs e, bool standard)
	{
		if (run == null || !int.TryParse(e.Value?.ToString(), out var result))
		{
			return;
		}
		SetCampaignDifficultyRequest request = new SetCampaignDifficultyRequest
		{
			StandardTier = (standard ? result : run.StandardTier),
			ExpertTier = (standard ? run.ExpertTier : result)
		};
		launchError = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync($"api/campaigns/runs/{RunId}/difficulty", request);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				run.StandardTier = request.StandardTier;
				run.ExpertTier = request.ExpertTier;
			}
			else
			{
				launchError = await httpResponseMessage.Content.ReadAsStringAsync();
			}
		}
		catch (Exception ex)
		{
			launchError = "Could not change the difficulty: " + ex.Message;
		}
		StateHasChanged();
	}

	internal static string DifficultyLabel(int standard, int expert)
	{
		return standard switch
		{
			2 => "Standard II",
			3 => "Standard III",
			4 => "Standard Skrull",
			_ => "Standard I",
		} + expert switch
		{
			1 => " · Expert I",
			2 => " · Expert II",
			3 => " · Expert Skrull",
			_ => "",
		};
	}

	private static string Humanize(string key)
	{
		string text = string.Concat(key.Select((char ch, int i) => (!char.IsUpper(ch) || i <= 0) ? ch.ToString() : (" " + char.ToLower(ch)))).Replace("_", " ").Replace("-", " ")
			.Trim();
		if (text.Length != 0)
		{
			ReadOnlySpan<char> readOnlySpan = new ReadOnlySpan<char>(char.ToUpper(text[0]));
			string text2 = text;
			return string.Concat(readOnlySpan, text2.Substring(1, text2.Length - 1));
		}
		return key;
	}

	private static string ValueText(string? value)
	{
		if (!string.IsNullOrEmpty(value))
		{
			return string.Join(", ", value.Split('|', StringSplitOptions.RemoveEmptyEntries));
		}
		return "—";
	}

	private static string Title(string id)
	{
		return string.Join(' ', from w in id.Split('-', StringSplitOptions.RemoveEmptyEntries)
			select char.ToUpper(w[0]) + w.Substring(1, w.Length - 1));
	}

	private static RenderFragment Paragraphs(string text)
	{
		return (RenderTreeBuilder builder) =>
		{
			int num = 0;
			string[] array = text.Split("\n\n", StringSplitOptions.RemoveEmptyEntries);
			foreach (string text2 in array)
			{
				builder.OpenElement(num++, "p");
				builder.AddAttribute(num++, "class", "t-prose");
				builder.AddContent(num++, text2.Trim());
				builder.CloseElement();
			}
		};
	}
}
