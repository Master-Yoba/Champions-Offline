using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.Home.V2;

public class Journeys : ComponentBase
{
	private sealed record LadderCycle(int N, string Name, int Won, int Total);

	private static readonly (int N, string Name)[] Cycles = new (int, string)[11]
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
		(11, "Fear No Evil")
	};

	private bool isGuest;

	private bool isSignedIn;

	private bool campaignsLoaded;

	private EndeavorStateDto? endeavor;

	private AltArtWallDto? wall;

	private AltArtSquareDto? wallPick;

	private int wallUnseen;

	private LeagueSeasonDto? season;

	private LeagueRoundDto? round;

	private LeagueRunDto? bestRun;

	private List<CampaignSummaryDto>? campaigns;

	private CampaignSummaryDto? activeCampaign;

	private List<SavedDraftDto>? decks;

	private MyNameplatesDto? plates;

	private MyNameplatesService.WorkingGoal? platesNext;

	[Parameter]
	public Dictionary<int, (int Won, int Total)> CycleStats { get; set; } = new Dictionary<int, (int, int)>();

	[Parameter]
	public bool ShowEndeavor { get; set; }

	[Parameter]
	public bool ShowLeagues { get; set; }

	[Parameter]
	public bool ShowCampaigns { get; set; }

	[Parameter]
	public HashSet<string> Hidden { get; set; } = new HashSet<string>();

	private string PlatesNext
	{
		get
		{
			MyNameplatesService.WorkingGoal workingGoal = platesNext;
			if ((object)workingGoal == null)
			{
				MyNameplatesDto myNameplatesDto = plates;
				if (myNameplatesDto != null)
				{
					List<NameplateTitleDto> titles = myNameplatesDto.Titles;
					if (titles != null && titles.Count == 0)
					{
						return "Win any game for your first title";
					}
				}
				return "Choose the title you wear";
			}
			return $"{workingGoal.Subject.Name}: {NameplateTiers.Name(workingGoal.Goal.Tier)}, {workingGoal.Goal.Title}{(workingGoal.Goal.Open ? "" : " (opens later)")}";
		}
	}

	private string EndeavorLine
	{
		get
		{
			int count = endeavor.UnlockedHeroes.Count;
			return $"{count} {((count == 1) ? "hero" : "heroes")} recruited · {endeavor.UnlockedVillains.Count} of {endeavor.TotalVillains} villains in the pool";
		}
	}

	private string? EndeavorNextLead
	{
		get
		{
			if (endeavor.PendingRecruitments <= 0)
			{
				if (endeavor.NextHero == null)
				{
					return null;
				}
				return $"Next recruit in {endeavor.WinsUntilNextHero} {((endeavor.WinsUntilNextHero == 1) ? "win" : "wins")}.";
			}
			return "A recruit is waiting:";
		}
	}

	private string EndeavorNext
	{
		get
		{
			if (endeavor.PendingRecruitments <= 0)
			{
				return "Take a briefing";
			}
			return "choose who joins";
		}
	}

	private List<LadderCycle> LadderCycles => (from c in Cycles
		select (!CycleStats.TryGetValue(c.N, out (int, int) value)) ? null : new LadderCycle(c.N, c.Name, value.Item1, value.Item2) into c
		where (object)c != null && c.Total > 0
		select (c)).ToList();

	private int LadderWon => CycleStats.Values.Sum(((int Won, int Total) v) => v.Won);

	private int LadderTotal => CycleStats.Values.Sum(((int Won, int Total) v) => v.Total);

	private LadderCycle? Closest => (from c in LadderCycles
		where c.Won < c.Total
		orderby (double)c.Won / (double)c.Total descending, c.N
		select c).FirstOrDefault();

	private string? LadderNextLead
	{
		get
		{
			if ((object)Closest != null)
			{
				if (LadderWon != 0)
				{
					return "Closest:";
				}
				return "Start with";
			}
			return null;
		}
	}

	private string LadderNext
	{
		get
		{
			LadderCycle closest = Closest;
			if ((object)closest == null)
			{
				return "Every challenge beaten. See your trophies";
			}
			if (LadderWon != 0)
			{
				return $"{closest.Name}, {closest.Total - closest.Won} to go";
			}
			return closest.Name;
		}
	}

	private string LadderHref => "/cycles";

	private string WallNext => wallUnseen switch
	{
		0 => wallPick.Condition ?? wallPick.Name,
		1 => wallPick.Name + " alternate art, switched on",
		_ => $"{wallUnseen} alternate arts, switched on",
	};

	private string? WallArt
	{
		get
		{
			if (wallPick != null)
			{
				if (!wallPick.Unlocked || wallPick.AltArtUrl == null)
				{
					return wallPick.BaseArtUrl;
				}
				return wallPick.AltArtUrl;
			}
			return null;
		}
	}

	private string SeasonLine
	{
		get
		{
			List<string> list = new List<string>();
			if (!string.IsNullOrEmpty(round.Title))
			{
				list.Add(round.Title);
			}
			list.Add(round.Difficulty);
			if (!string.IsNullOrEmpty(round.ModifierDisplay))
			{
				list.Add(round.ModifierDisplay);
			}
			return string.Join(" · ", list);
		}
	}

	[Inject]
	private AuthenticationStateProvider AuthState { get; set; }

	[Inject]
	private MyNameplatesService Plates { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "section");
		__builder.AddAttribute(1, "class", "journeys");
		__builder.AddAttribute(2, "aria-labelledby", "journeys-title");
		__builder.AddMarkupContent(3, "<header class=\"front__sechead\"><h2 id=\"journeys-title\" class=\"front__sectitle\">Your journeys</h2>\n        <p class=\"t-small t-ink-3\">Everything that remembers you, and the next step in each</p></header>\n\n    ");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "journeys__grid");
		if (ShowEndeavor && endeavor != null && Show("endeavor"))
		{
			if (!endeavor.HasProfile)
			{
				__builder.OpenComponent<JourneyCard>(6);
				__builder.AddComponentParameter(7, "Label", "Endeavor");
				__builder.AddComponentParameter(8, "Tone", "var(--accent)");
				__builder.AddComponentParameter(9, "Figure", "Not started");
				__builder.AddComponentParameter(10, "Line", "A campaign that remembers what you've unlocked: recruits, missions and a roster that grows.");
				__builder.AddComponentParameter(11, "Next", "Pick your first hero");
				__builder.AddComponentParameter(12, "Href", "/endeavor");
				__builder.CloseComponent();
			}
			else
			{
				__builder.OpenComponent<JourneyCard>(13);
				__builder.AddComponentParameter(14, "Label", "Endeavor");
				__builder.AddComponentParameter(15, "Tone", "var(--accent)");
				__builder.AddComponentParameter(16, "Tag", RuntimeHelpers.TypeCheck($"Clearance {endeavor.MaxBand + 1}/10"));
				__builder.AddComponentParameter(17, "Figure", RuntimeHelpers.TypeCheck(endeavor.Wins.ToString()));
				__builder.AddComponentParameter(18, "FigureOf", RuntimeHelpers.TypeCheck((endeavor.Wins == 1) ? "mission won" : "missions won"));
				__builder.AddComponentParameter(19, "Line", RuntimeHelpers.TypeCheck(EndeavorLine));
				__builder.AddComponentParameter(20, "NextLead", RuntimeHelpers.TypeCheck(EndeavorNextLead));
				__builder.AddComponentParameter(21, "Next", RuntimeHelpers.TypeCheck(EndeavorNext));
				__builder.AddComponentParameter(22, "Href", "/endeavor");
				__builder.AddAttribute(23, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					if (!endeavor.AtMaxBand && endeavor.WinsForNextBand > 0)
					{
						renderTreeBuilder.OpenElement(24, "div");
						renderTreeBuilder.AddAttribute(25, "class", "journey__pips");
						renderTreeBuilder.AddAttribute(26, "role", "img");
						renderTreeBuilder.AddAttribute(27, "aria-label", $"{endeavor.WinsAtMaxBand} of {endeavor.WinsForNextBand} wins to clearance {endeavor.MaxBand + 2}");
						for (int i = 0; i < endeavor.WinsForNextBand; i++)
						{
							renderTreeBuilder.OpenElement(28, "span");
							renderTreeBuilder.AddAttribute(29, "class", (i < endeavor.WinsAtMaxBand) ? "is-on" : "");
							renderTreeBuilder.CloseElement();
						}
						renderTreeBuilder.CloseElement();
					}
				}));
				__builder.CloseComponent();
			}
		}
		if (LadderTotal > 0 && Show("ladder"))
		{
			__builder.OpenComponent<JourneyCard>(30);
			__builder.AddComponentParameter(31, "Label", "Challenge ladder");
			__builder.AddComponentParameter(32, "Tone", "var(--hero)");
			__builder.AddComponentParameter(33, "Tag", RuntimeHelpers.TypeCheck($"{LadderCycles.Count} cycles"));
			__builder.AddComponentParameter(34, "Figure", RuntimeHelpers.TypeCheck(LadderWon.ToString()));
			__builder.AddComponentParameter(35, "FigureOf", RuntimeHelpers.TypeCheck($"/ {LadderTotal} beaten"));
			__builder.AddComponentParameter(36, "NextLead", RuntimeHelpers.TypeCheck(LadderNextLead));
			__builder.AddComponentParameter(37, "Next", RuntimeHelpers.TypeCheck(LadderNext));
			__builder.AddComponentParameter(38, "Href", RuntimeHelpers.TypeCheck(LadderHref));
			__builder.AddAttribute(39, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.OpenElement(40, "div");
				renderTreeBuilder.AddAttribute(41, "class", "journey__bars");
				foreach (LadderCycle ladderCycle in LadderCycles)
				{
					int val = ((ladderCycle.Total > 0) ? (ladderCycle.Won * 100 / ladderCycle.Total) : 0);
					renderTreeBuilder.OpenElement(42, "a");
					renderTreeBuilder.AddAttribute(43, "class", "journey__bar " + ((ladderCycle.Won >= ladderCycle.Total) ? "is-done" : ""));
					renderTreeBuilder.AddAttribute(44, "href", $"/cycle/{ladderCycle.N}");
					renderTreeBuilder.AddAttribute(45, "title", $"{ladderCycle.Name}: {ladderCycle.Won} of {ladderCycle.Total} beaten");
					renderTreeBuilder.AddAttribute(46, "aria-label", $"{ladderCycle.Name}: {ladderCycle.Won} of {ladderCycle.Total} beaten");
					renderTreeBuilder.OpenElement(47, "span");
					renderTreeBuilder.AddAttribute(48, "style", $"height:{Math.Max(val, 6)}%");
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.CloseElement();
				}
				renderTreeBuilder.CloseElement();
			}));
			__builder.CloseComponent();
		}
		if (wall != null && wallPick != null && Show("wall"))
		{
			__builder.OpenComponent<JourneyCard>(49);
			__builder.AddComponentParameter(50, "Label", "The Wall");
			__builder.AddComponentParameter(51, "Tone", "var(--ok)");
			__builder.AddComponentParameter(52, "Tag", RuntimeHelpers.TypeCheck((wallUnseen > 0) ? $"{wallUnseen} new" : null));
			__builder.AddComponentParameter(53, "TagIsNew", RuntimeHelpers.TypeCheck(wallUnseen > 0));
			__builder.AddComponentParameter(54, "Figure", RuntimeHelpers.TypeCheck(wall.UnlockedCount.ToString()));
			__builder.AddComponentParameter(55, "FigureOf", RuntimeHelpers.TypeCheck($"/ {wall.TotalCount}"));
			__builder.AddComponentParameter(56, "NextLead", RuntimeHelpers.TypeCheck((wallUnseen > 0) ? "Earned:" : "Next:"));
			__builder.AddComponentParameter(57, "Next", RuntimeHelpers.TypeCheck(WallNext));
			__builder.AddComponentParameter(58, "Href", "/wall");
			__builder.AddAttribute(59, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				if (!string.IsNullOrEmpty(WallArt))
				{
					renderTreeBuilder.OpenElement(60, "img");
					renderTreeBuilder.AddAttribute(61, "class", "journey__art");
					renderTreeBuilder.AddAttribute(62, "src", WallArt);
					renderTreeBuilder.AddAttribute(63, "alt");
					renderTreeBuilder.AddAttribute(64, "loading", "lazy");
					renderTreeBuilder.CloseElement();
				}
			}));
			__builder.CloseComponent();
		}
		if (plates != null && Show("nameplates"))
		{
			__builder.OpenComponent<JourneyCard>(65);
			__builder.AddComponentParameter(66, "Label", "Nameplates");
			__builder.AddComponentParameter(67, "Tone", "var(--tier-gold)");
			__builder.AddComponentParameter(68, "Figure", RuntimeHelpers.TypeCheck(plates.Titles.Count.ToString()));
			__builder.AddComponentParameter(69, "FigureOf", RuntimeHelpers.TypeCheck($"/ {plates.Available} titles"));
			__builder.AddComponentParameter(70, "NextLead", RuntimeHelpers.TypeCheck(((object)platesNext == null) ? null : "Next:"));
			__builder.AddComponentParameter(71, "Next", RuntimeHelpers.TypeCheck(PlatesNext));
			__builder.AddComponentParameter(72, "Href", "/nameplates");
			__builder.CloseComponent();
		}
		if (ShowLeagues && round != null && Show("season"))
		{
			__builder.OpenComponent<JourneyCard>(73);
			__builder.AddComponentParameter(74, "Label", "Competitive season");
			__builder.AddComponentParameter(75, "Tone", "var(--res-mental)");
			__builder.AddComponentParameter(76, "Tag", RuntimeHelpers.TypeCheck(season.Name));
			__builder.AddComponentParameter(77, "Figure", RuntimeHelpers.TypeCheck($"Round {round.Number}"));
			__builder.AddComponentParameter(78, "Line", RuntimeHelpers.TypeCheck(SeasonLine));
			__builder.AddComponentParameter(79, "NextLead", RuntimeHelpers.TypeCheck((bestRun == null) ? null : $"Best score {bestRun.TotalScore:0}."));
			__builder.AddComponentParameter(80, "Next", RuntimeHelpers.TypeCheck((bestRun == null) ? "Play this round" : "Try to beat it"));
			__builder.AddComponentParameter(81, "Href", "/leagues");
			__builder.CloseComponent();
		}
		if (Show("civil-war"))
		{
			__builder.OpenComponent<JourneyCard>(82);
			__builder.AddComponentParameter(83, "Label", "Civil War");
			__builder.AddComponentParameter(84, "Tone", "var(--danger)");
			__builder.AddComponentParameter(85, "Figure", "1v1 · 2v2");
			__builder.AddComponentParameter(86, "Line", "Two teams trade scenarios and race to defeat the other side's leader. Online, with friends.");
			__builder.AddComponentParameter(87, "Next", "Open a table");
			__builder.AddComponentParameter(88, "Href", "/civilwar");
			__builder.CloseComponent();
		}
		if (ShowCampaigns && campaigns != null && Show("campaigns"))
		{
			CampaignRunDto campaignRunDto = activeCampaign?.Run;
			if (campaignRunDto != null)
			{
				__builder.OpenComponent<JourneyCard>(89);
				__builder.AddComponentParameter(90, "Label", "Campaigns");
				__builder.AddComponentParameter(91, "Figure", RuntimeHelpers.TypeCheck($"Chapter {campaignRunDto.ChapterIndex + 1}"));
				__builder.AddComponentParameter(92, "FigureOf", RuntimeHelpers.TypeCheck((activeCampaign.ChapterCount > 0) ? $"of {activeCampaign.ChapterCount}" : null));
				__builder.AddComponentParameter(93, "Line", RuntimeHelpers.TypeCheck(campaignRunDto.CampaignTitle ?? activeCampaign.Title));
				__builder.AddComponentParameter(94, "Next", "Continue the campaign");
				__builder.AddComponentParameter(95, "Href", RuntimeHelpers.TypeCheck($"/campaigns/run/{campaignRunDto.Id}"));
				__builder.CloseComponent();
			}
			else if (campaigns.Count > 0)
			{
				__builder.OpenComponent<JourneyCard>(96);
				__builder.AddComponentParameter(97, "Label", "Campaigns");
				__builder.AddComponentParameter(98, "Figure", RuntimeHelpers.TypeCheck(campaigns.Count.ToString()));
				__builder.AddComponentParameter(99, "FigureOf", RuntimeHelpers.TypeCheck((campaigns.Count == 1) ? "campaign to play" : "campaigns to play"));
				__builder.AddComponentParameter(100, "Line", "Scenarios played in order, each result carrying into the next. Solo or with friends.");
				__builder.AddComponentParameter(101, "Next", "Start one");
				__builder.AddComponentParameter(102, "Href", "/campaigns");
				__builder.CloseComponent();
			}
		}
		if (decks != null && Show("decks"))
		{
			if (decks.Count > 0)
			{
				SavedDraftDto savedDraftDto = decks[0];
				__builder.OpenComponent<JourneyCard>(103);
				__builder.AddComponentParameter(104, "Label", "Your decks");
				__builder.AddComponentParameter(105, "Tone", "var(--aspect-basic)");
				__builder.AddComponentParameter(106, "Tag", RuntimeHelpers.TypeCheck($"{decks.Count} built"));
				__builder.AddComponentParameter(107, "Figure", RuntimeHelpers.TypeCheck(savedDraftDto.HeroName));
				__builder.AddComponentParameter(108, "FigureOf", RuntimeHelpers.TypeCheck(string.IsNullOrEmpty(savedDraftDto.Aspect) ? null : savedDraftDto.Aspect));
				__builder.AddComponentParameter(109, "Line", RuntimeHelpers.TypeCheck(savedDraftDto.Name + ", last edited " + Ago(savedDraftDto.ModifiedAt)));
				__builder.AddComponentParameter(110, "Next", "Open the deck builder");
				__builder.AddComponentParameter(111, "Href", "/decks");
				__builder.CloseComponent();
			}
			else
			{
				__builder.OpenComponent<JourneyCard>(112);
				__builder.AddComponentParameter(113, "Label", "Your decks");
				__builder.AddComponentParameter(114, "Tone", "var(--aspect-basic)");
				__builder.AddComponentParameter(115, "Figure", "None yet");
				__builder.AddComponentParameter(116, "Line", "Build a deck card by card, then play it anywhere a deck goes.");
				__builder.AddComponentParameter(117, "Next", "Build your first deck");
				__builder.AddComponentParameter(118, "Href", "/decks/new");
				__builder.CloseComponent();
			}
		}
		if (isGuest)
		{
			__builder.OpenComponent<JourneyCard>(119);
			__builder.AddComponentParameter(120, "Label", "Your progress");
			__builder.AddComponentParameter(121, "Figure", "Sign in");
			__builder.AddComponentParameter(122, "Line", "Endeavor, the Wall and your decks remember you once you're signed in. Free, always.");
			__builder.AddComponentParameter(123, "Next", "Sign in or create an account");
			__builder.AddComponentParameter(124, "Href", "/login");
			__builder.CloseComponent();
		}
		if (Show("learn"))
		{
			__builder.OpenComponent<JourneyCard>(125);
			__builder.AddComponentParameter(126, "Label", "Learn to play");
			__builder.AddComponentParameter(127, "Tone", "var(--hero)");
			__builder.AddComponentParameter(128, "Figure", "Spider-Man vs Rhino");
			__builder.AddComponentParameter(129, "Line", "Your first game, with a coach that explains each part of a turn as it comes up.");
			__builder.AddComponentParameter(130, "Next", "Start the tutorial");
			__builder.AddComponentParameter(131, "Href", "/learn");
			__builder.CloseComponent();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private bool Show(string id)
	{
		return !Hidden.Contains(id);
	}

	protected override async Task OnInitializedAsync()
	{
		try
		{
			AuthenticationState authenticationState = await AuthState.GetAuthenticationStateAsync();
			Journeys journeys = this;
			ClaimsPrincipal user = authenticationState.User;
			journeys.isSignedIn = user != null && user.Identity?.IsAuthenticated == true;
		}
		catch
		{
			isSignedIn = false;
		}
		isGuest = !isSignedIn;
		_003C_003Ey__InlineArray6<Task> buffer = default;
		buffer[0] = LoadEndeavorAsync();
		buffer[1] = LoadWallAsync();
		buffer[2] = LoadPlatesAsync();
		buffer[3] = LoadSeasonAsync();
		buffer[4] = LoadDecksAsync();
		buffer[5] = LoadCampaignsAsync();
		await Task.WhenAll(buffer);
	}

	protected override async Task OnParametersSetAsync()
	{
		if (ShowCampaigns && isSignedIn && !campaignsLoaded)
		{
			await LoadCampaignsAsync();
		}
	}

	private async Task LoadEndeavorAsync()
	{
		if (!ShowEndeavor || !isSignedIn)
		{
			return;
		}
		try
		{
			endeavor = await Http.GetFromJsonAsync<EndeavorStateDto>("api/endeavor/state");
		}
		catch
		{
			endeavor = null;
		}
	}

	private async Task LoadPlatesAsync()
	{
		if (isSignedIn)
		{
			plates = await Plates.LoadAsync();
			platesNext = ((plates == null) ? null : MyNameplatesService.WorkingTowards(plates, 1).FirstOrDefault());
		}
	}

	private async Task LoadWallAsync()
	{
		if (!isSignedIn)
		{
			return;
		}
		try
		{
			wall = await Http.GetFromJsonAsync<AltArtWallDto>("api/altart/wall");
			if (wall == null)
			{
				return;
			}
			wallUnseen = wall.Unseen.Count;
			if (wallUnseen > 0)
			{
				wallPick = wall.Unseen[0];
				return;
			}
			List<AltArtSquareDto> list = wall.Squares.Where((AltArtSquareDto s) => !s.Unlocked && !s.Hidden && !string.IsNullOrEmpty(s.BaseArtUrl)).ToList();
			if (list.Count == 0)
			{
				list = wall.Squares.Where((AltArtSquareDto s) => !string.IsNullOrEmpty(s.BaseArtUrl)).ToList();
			}
			if (list.Count > 0)
			{
				wallPick = list[DateTime.UtcNow.DayOfYear % list.Count];
			}
		}
		catch
		{
			wall = null;
			wallPick = null;
		}
	}

	private async Task LoadSeasonAsync()
	{
		if (!ShowLeagues)
		{
			return;
		}
		try
		{
			season = await Http.GetFromJsonAsync<LeagueSeasonDto>("api/league/active");
			DateTime now = DateTime.UtcNow;
			round = season?.Rounds.FirstOrDefault((LeagueRoundDto r) => r.StartDate <= now && now <= r.EndDate);
			if (round != null && isSignedIn)
			{
				bestRun = (await Http.GetFromJsonAsync<List<LeagueRunDto>>($"api/league/rounds/{round.Id}/my-runs"))?.OrderByDescending((LeagueRunDto r) => r.TotalScore).FirstOrDefault();
			}
		}
		catch
		{
			if (round == null)
			{
				season = null;
			}
		}
	}

	private async Task LoadCampaignsAsync()
	{
		if (!ShowCampaigns || !isSignedIn || campaignsLoaded)
		{
			return;
		}
		campaignsLoaded = true;
		try
		{
			Task<List<CampaignSummaryDto>?> fromJsonAsync = Http.GetFromJsonAsync<List<CampaignSummaryDto>>("api/campaigns");
			Task<List<CampaignRunDto>?> runsTask = Http.GetFromJsonAsync<List<CampaignRunDto>>("api/campaigns/runs");
			campaigns = await fromJsonAsync;
			List<CampaignRunDto> source = (await runsTask) ?? new List<CampaignRunDto>();
			CampaignRunDto latest = (from r in source
				where r != null && r.Status == "Active" && !r.Completed
				orderby r.LastPlayedAt ?? r.CreatedAt descending
				select r).FirstOrDefault();
			if (latest != null && campaigns != null)
			{
				CampaignSummaryDto campaignSummaryDto = campaigns.FirstOrDefault((CampaignSummaryDto c) => string.Equals(c.Id, latest.CampaignId, StringComparison.OrdinalIgnoreCase));
				activeCampaign = new CampaignSummaryDto
				{
					Id = latest.CampaignId,
					Title = (campaignSummaryDto?.Title ?? latest.CampaignTitle ?? ""),
					ChapterCount = (campaignSummaryDto?.ChapterCount ?? 0),
					Run = latest
				};
			}
		}
		catch
		{
			campaigns = null;
		}
	}

	private async Task LoadDecksAsync()
	{
		if (!isSignedIn)
		{
			return;
		}
		try
		{
			decks = await Http.GetFromJsonAsync<List<SavedDraftDto>>("api/deck-builder/decks");
		}
		catch
		{
			decks = null;
		}
	}

	private static string Ago(DateTime whenUtc)
	{
		TimeSpan timeSpan = DateTime.UtcNow - DateTime.SpecifyKind(whenUtc, DateTimeKind.Utc);
		if (timeSpan.TotalMinutes < 60.0)
		{
			return "just now";
		}
		if (timeSpan.TotalHours < 24.0)
		{
			return "today";
		}
		if (timeSpan.TotalDays < 2.0)
		{
			return "yesterday";
		}
		if (timeSpan.TotalDays < 30.0)
		{
			return $"{(int)timeSpan.TotalDays} days ago";
		}
		return whenUtc.ToString("MMM d");
	}
}
