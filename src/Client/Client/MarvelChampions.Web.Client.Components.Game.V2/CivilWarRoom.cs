using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class CivilWarRoom : ComponentBase, IDisposable
{
	private sealed class ValidateRequest
	{
		public long? DeckId { get; set; }
	}

	private sealed class ValidateResponse
	{
		public bool IsValid { get; set; }

		public string? Error { get; set; }

		public string? DeckName { get; set; }

		public string? HeroName { get; set; }

		public string? Aspect { get; set; }

		public string? Aspect2 { get; set; }

		public List<string> Errors { get; set; } = new List<string>();
	}

	private string _input = "";

	private bool _validating;

	private bool _editing;

	private bool _copied;

	private bool _saving;

	private string? _error;

	private readonly HashSet<int> _editingScenario = new HashSet<int>();

	private readonly Dictionary<int, CompetitiveScenarioDto> _drafts = new Dictionary<int, CompetitiveScenarioDto>();

	private readonly Dictionary<int, string?> _scenarioErrors = new Dictionary<int, string>();

	private Timer? _poll;

	private HashSet<string> _hiddenLeaders = new HashSet<string>();

	[Parameter]
	[EditorRequired]
	public GameSessionDto Game { get; set; } = new GameSessionDto();

	[Parameter]
	public string? MyUserId { get; set; }

	[Parameter]
	public string InviteLink { get; set; } = "";

	[Parameter]
	public bool Busy { get; set; }

	[Parameter]
	public string? Error { get; set; }

	[Parameter]
	public EventCallback<(string Hero, string Aspect, long? DeckId)> OnLockIn { get; set; }

	[Parameter]
	public EventCallback<int> OnStart { get; set; }

	[Parameter]
	public EventCallback OnLeave { get; set; }

	[Parameter]
	public EventCallback<string> OnRemovePlayer { get; set; }

	[Parameter]
	public EventCallback OnChanged { get; set; }

	private CompetitiveTableDto Table => Game.Competitive ?? new CompetitiveTableDto
	{
		TeamSize = Math.Max(1, Game.MaxPlayers / 2)
	};

	private GamePlayerDto? Me => Game.Players.FirstOrDefault((GamePlayerDto p) => string.Equals(p.UserId, MyUserId, StringComparison.OrdinalIgnoreCase));

	private bool IsHost => string.Equals(Game.HostUserId, MyUserId, StringComparison.OrdinalIgnoreCase);

	private bool CanStart
	{
		get
		{
			if (Game.Players.Count < Table.TeamSize * 2)
			{
				return false;
			}
			if (Game.Players.Any((GamePlayerDto p) => p.Side == 0 || !p.IsReady || string.IsNullOrWhiteSpace(p.HeroName)))
			{
				return false;
			}
			int[] array = new int[2] { 1, 2 };
			foreach (int side in array)
			{
				if (Game.Players.Count((GamePlayerDto p) => p.Side == side) != Table.TeamSize)
				{
					return false;
				}
				if (Table.ScenarioFor(side).Validate() != null)
				{
					return false;
				}
			}
			return !Game.Players.Any((GamePlayerDto p) => !p.IsConnected && !string.Equals(p.UserId, MyUserId, StringComparison.OrdinalIgnoreCase));
		}
	}

	private string StartHint
	{
		get
		{
			if (Game.Players.Count < Table.TeamSize * 2)
			{
				return $"Waiting for {Table.TeamSize * 2 - Game.Players.Count} more";
			}
			if (Game.Players.Any((GamePlayerDto p) => p.Side == 0))
			{
				return "Everyone picks a side";
			}
			int[] array = new int[2] { 1, 2 };
			foreach (int side in array)
			{
				if (Game.Players.Count((GamePlayerDto p) => p.Side == side) != Table.TeamSize)
				{
					return $"{CivilWarCatalog.SideName(side)} needs {Table.TeamSize} player(s)";
				}
			}
			if (Game.Players.Any((GamePlayerDto p) => !p.IsReady || string.IsNullOrWhiteSpace(p.HeroName)))
			{
				return "Waiting for everyone to lock in";
			}
			array = new int[2] { 1, 2 };
			foreach (int side2 in array)
			{
				string text = Table.ScenarioFor(side2).Validate();
				if (text != null)
				{
					return text;
				}
			}
			GamePlayerDto gamePlayerDto = Game.Players.FirstOrDefault((GamePlayerDto p) => !p.IsConnected && !string.Equals(p.UserId, MyUserId, StringComparison.OrdinalIgnoreCase));
			if (gamePlayerDto == null)
			{
				return "Start";
			}
			return gamePlayerDto.DisplayName + " is offline";
		}
	}

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private RecentDecksService Recents { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "section");
		__builder.AddAttribute(1, "class", "table cw-room");
		__builder.OpenElement(2, "header");
		__builder.AddAttribute(3, "class", "table__head");
		__builder.OpenElement(4, "div");
		__builder.AddMarkupContent(5, "<div class=\"page__eyebrow\">Civil War · competitive</div>\n            ");
		__builder.OpenElement(6, "h1");
		__builder.AddAttribute(7, "class", "table__villain");
		__builder.AddContent(8, Table.TeamSize);
		__builder.AddContent(9, "v");
		__builder.AddContent(10, Table.TeamSize);
		__builder.AddContent(11, ": Registration vs Resistance");
		__builder.CloseElement();
		__builder.AddMarkupContent(12, "\n            ");
		__builder.AddMarkupContent(13, "<p class=\"t-small t-ink-2\">\n                Pick a side and a deck. Each side builds the scenario the other side will face. The Registration\n                team goes first each round; both sides play the same number of phases before the game is decided.\n            </p>");
		__builder.CloseElement();
		__builder.AddMarkupContent(14, "\n        ");
		__builder.OpenElement(15, "div");
		__builder.AddAttribute(16, "class", "table__invite");
		__builder.OpenElement(17, "div");
		__builder.AddAttribute(18, "class", "table__code");
		__builder.AddAttribute(19, "title", "Friends can type this on the Play page");
		__builder.AddContent(20, Game.JoinCode ?? "—");
		__builder.CloseElement();
		__builder.AddMarkupContent(21, "\n            ");
		__builder.OpenElement(22, "div");
		__builder.AddAttribute(23, "class", "table__link t-tiny t-ink-3");
		__builder.AddContent(24, InviteLink);
		__builder.CloseElement();
		__builder.AddMarkupContent(25, "\n            ");
		__builder.OpenComponent<Button>(26);
		__builder.AddComponentParameter(27, "Size", "sm");
		__builder.AddComponentParameter(28, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)CopyLink)));
		__builder.AddAttribute(29, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
		{
			renderTreeBuilder3.AddContent(30, _copied ? "Copied" : "Copy link");
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.CloseElement();
		GamePlayerDto me = Me;
		if (me != null && me.Side == 0)
		{
			__builder.OpenElement(31, "div");
			__builder.AddAttribute(32, "class", "cw-pick");
			__builder.AddMarkupContent(33, "<span class=\"t-label\">Your side</span>\n            ");
			__builder.OpenComponent<Button>(34);
			__builder.AddComponentParameter(35, "Weight", "primary");
			__builder.AddComponentParameter(36, "Disabled", RuntimeHelpers.TypeCheck(Busy || SideFull(1)));
			__builder.AddComponentParameter(37, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => PickSide(1))));
			__builder.AddAttribute(38, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
			{
				renderTreeBuilder3.AddContent(39, "Join Registration");
			}));
			__builder.CloseComponent();
			__builder.AddMarkupContent(40, "\n            ");
			__builder.OpenComponent<Button>(41);
			__builder.AddComponentParameter(42, "Weight", "primary");
			__builder.AddComponentParameter(43, "Disabled", RuntimeHelpers.TypeCheck(Busy || SideFull(2)));
			__builder.AddComponentParameter(44, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => PickSide(2))));
			__builder.AddAttribute(45, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
			{
				renderTreeBuilder3.AddContent(46, "Join Resistance");
			}));
			__builder.CloseComponent();
			__builder.AddMarkupContent(47, "\n            ");
			__builder.AddMarkupContent(48, "<span class=\"t-small t-ink-3\">Registration: Iron Man, Captain Marvel, She-Hulk. Resistance: Captain America, Spider-Woman, Vision.</span>");
			__builder.CloseElement();
		}
		__builder.OpenElement(49, "div");
		__builder.AddAttribute(50, "class", "cw-sides");
		int[] array = new int[2] { 1, 2 };
		foreach (int num2 in array)
		{
			int s = num2;
			CompetitiveScenarioDto competitiveScenarioDto = Table.ScenarioFor(s);
			CivilWarCatalog.Leader leader = CivilWarCatalog.LeaderById(competitiveScenarioDto.LeaderId);
			bool flag = Edit(s);
			__builder.OpenElement(51, "div");
			__builder.AddAttribute(52, "class", "cw-side " + ((s == 1) ? "is-reg" : "is-res"));
			__builder.OpenElement(53, "h2");
			__builder.AddAttribute(54, "class", "cw-side__title");
			__builder.AddContent(55, CivilWarCatalog.SideName(s));
			__builder.CloseElement();
			__builder.AddMarkupContent(56, "\n\n                ");
			__builder.OpenElement(57, "div");
			__builder.AddAttribute(58, "class", "table__seats");
			foreach (GamePlayerDto p in from gamePlayerDto in Game.Players
				where gamePlayerDto.Side == s
				orderby gamePlayerDto.PlayerNumber
				select gamePlayerDto)
			{
				bool flag2 = string.Equals(p.UserId, MyUserId, StringComparison.OrdinalIgnoreCase);
				bool flag3 = !flag2 && !p.IsConnected;
				__builder.OpenElement(59, "div");
				__builder.AddAttribute(60, "class", "tseat " + (flag2 ? "is-mine" : "") + " " + (p.IsReady ? "is-ready" : "") + " " + (flag3 ? "is-offline" : ""));
				__builder.OpenElement(61, "div");
				__builder.AddAttribute(62, "class", "tseat__who");
				__builder.OpenElement(63, "b");
				__builder.AddAttribute(64, "class", "tseat__hero");
				if (!string.IsNullOrEmpty(p.HeroName))
				{
					__builder.OpenComponent<HeroRing>(65);
					__builder.AddComponentParameter(66, "Tier", RuntimeHelpers.TypeCheck(p.HeroRingTier));
					__builder.AddComponentParameter(67, "Hero", RuntimeHelpers.TypeCheck(p.HeroName));
					__builder.CloseComponent();
				}
				RenderTreeBuilder renderTreeBuilder = __builder;
				string? textContent;
				if (string.IsNullOrEmpty(p.HeroName))
				{
					textContent = (flag2 ? "Your seat" : "Choosing…");
				}
				else
				{
					textContent = p.HeroName;
				}
				renderTreeBuilder.AddContent(68, textContent);
				__builder.CloseElement();
				__builder.AddMarkupContent(69, "\n                                ");
				__builder.OpenElement(70, "span");
				__builder.AddAttribute(71, "class", "t-small t-ink-3");
				if (!string.IsNullOrEmpty(p.PublicSlug))
				{
					__builder.OpenElement(72, "a");
					__builder.AddAttribute(73, "class", "t-ink-2");
					__builder.AddAttribute(74, "href", "/u/" + p.PublicSlug);
					__builder.AddAttribute(75, "target", "_blank");
					__builder.AddAttribute(76, "rel", "noopener");
					__builder.AddContent(77, p.DisplayName);
					__builder.CloseElement();
				}
				else
				{
					__builder.AddContent(78, p.DisplayName);
				}
				__builder.AddContent(79, p.IsHost ? " · host" : "");
				__builder.AddContent(80, flag2 ? " · you" : "");
				__builder.AddMarkupContent(81, "\n                                    ");
				__builder.AddContent(82, (!string.IsNullOrEmpty(p.Aspect) && !string.IsNullOrEmpty(p.HeroName)) ? (" · " + p.Aspect) : "");
				__builder.CloseElement();
				__builder.AddMarkupContent(83, "\n                                ");
				__builder.OpenComponent<NameplateTitle>(84);
				__builder.AddComponentParameter(85, "Title", RuntimeHelpers.TypeCheck(p.Title));
				__builder.CloseComponent();
				long? marvelCdbDeckId = p.MarvelCdbDeckId;
				if (marvelCdbDeckId.HasValue)
				{
					long valueOrDefault = marvelCdbDeckId.GetValueOrDefault();
					__builder.OpenElement(86, "a");
					__builder.AddAttribute(87, "class", "t-tiny t-ink-3");
					__builder.AddAttribute(88, "href", DeckReference.WebUrl(valueOrDefault));
					__builder.AddAttribute(89, "target", "_blank");
					__builder.AddAttribute(90, "rel", "noopener");
					__builder.AddContent(91, p.DeckName ?? DeckReference.FallbackName(valueOrDefault));
					__builder.CloseElement();
				}
				__builder.CloseElement();
				if (flag2 && (!p.IsReady || _editing))
				{
					__builder.OpenElement(92, "div");
					__builder.AddAttribute(93, "class", "tseat__pick");
					__builder.OpenElement(94, "label");
					__builder.AddAttribute(95, "class", "field");
					__builder.AddMarkupContent(96, "<span class=\"t-label\">Your deck</span>\n                                        ");
					__builder.OpenElement(97, "input");
					__builder.AddAttribute(98, "class", "field__input");
					__builder.AddAttribute(99, "type", "text");
					__builder.AddAttribute(100, "placeholder", "Deck ID or marvelcdb.com link");
					__builder.AddAttribute(101, "value", _input);
					__builder.AddAttribute(102, "oninput", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
					{
						_input = e.Value?.ToString() ?? string.Empty;
					}));
					__builder.AddAttribute(103, "onkeyup", EventCallback.Factory.Create((object)this, (Func<KeyboardEventArgs, Task>)KeyUp));
					__builder.AddAttribute(104, "disabled", Busy || _validating);
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(105, "\n                                    ");
					__builder.OpenElement(106, "div");
					__builder.AddAttribute(107, "class", "hand-seat__acts");
					__builder.OpenComponent<Button>(108);
					__builder.AddComponentParameter(109, "Size", "sm");
					__builder.AddComponentParameter(110, "Weight", "primary");
					__builder.AddComponentParameter(111, "Disabled", RuntimeHelpers.TypeCheck(Busy || _validating || string.IsNullOrWhiteSpace(_input)));
					__builder.AddComponentParameter(112, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)LockIn)));
					__builder.AddAttribute(113, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
					{
						renderTreeBuilder3.AddContent(114, _validating ? "Checking…" : "Lock in");
					}));
					__builder.CloseComponent();
					__builder.AddMarkupContent(115, "\n                                        ");
					__builder.OpenComponent<BuiltDeckPicker>(116);
					__builder.AddComponentParameter(117, "Size", "sm");
					__builder.AddComponentParameter(118, "Disabled", RuntimeHelpers.TypeCheck(Busy || _validating));
					__builder.AddComponentParameter(119, "OnPicked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)UseDeck)));
					__builder.CloseComponent();
					__builder.AddMarkupContent(120, "\n                                        ");
					__builder.OpenComponent<PreconPicker>(121);
					__builder.AddComponentParameter(122, "Size", "sm");
					__builder.AddComponentParameter(123, "Disabled", RuntimeHelpers.TypeCheck(Busy || _validating));
					__builder.AddComponentParameter(124, "OnPicked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)UseDeck)));
					__builder.CloseComponent();
					__builder.CloseElement();
					if (Recents.Decks.Count > 0)
					{
						__builder.OpenElement(125, "div");
						__builder.AddAttribute(126, "class", "hand-seat__recent");
						__builder.AddMarkupContent(127, "<span class=\"t-tiny t-ink-3\">Recent</span>");
						foreach (RecentDecksService.RecentDeck deck in Recents.Decks)
						{
							RecentDecksService.RecentDeck rd = deck;
							__builder.OpenComponent<Button>(128);
							__builder.AddComponentParameter(129, "Size", "sm");
							__builder.AddComponentParameter(130, "Weight", "quiet");
							__builder.AddComponentParameter(131, "Disabled", RuntimeHelpers.TypeCheck(Busy || _validating));
							__builder.AddComponentParameter(132, "Title", RuntimeHelpers.TypeCheck(rd.Name + (string.IsNullOrEmpty(rd.Aspect) ? "" : (" · " + rd.Aspect))));
							__builder.AddComponentParameter(133, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => UseDeck(rd.Id.ToString()))));
							__builder.AddAttribute(134, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
							{
								renderTreeBuilder3.AddContent(135, rd.Label);
							}));
							__builder.CloseComponent();
						}
						__builder.CloseElement();
					}
					if (leader != null)
					{
						__builder.OpenElement(136, "span");
						__builder.AddAttribute(137, "class", "t-tiny t-ink-3");
						__builder.AddContent(138, "Not ");
						__builder.AddContent(139, leader.Title);
						__builder.AddContent(140, ": no hero may share a title with its own side's leader.");
						__builder.CloseElement();
					}
					if (!string.IsNullOrEmpty(_error))
					{
						__builder.OpenElement(141, "p");
						__builder.AddAttribute(142, "class", "t-small t-danger");
						__builder.AddContent(143, _error);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				else if (flag3)
				{
					__builder.OpenElement(144, "span");
					__builder.AddAttribute(145, "class", "chip is-off");
					__builder.AddAttribute(146, "title", p.CanRemove ? "Not connected" : "Their connection dropped; waiting for them to come back");
					__builder.AddContent(147, p.CanRemove ? "Offline" : $"Reconnecting… {p.ReconnectSecondsLeft}s");
					__builder.CloseElement();
					if (IsHost && p.CanRemove)
					{
						__builder.OpenComponent<Button>(148);
						__builder.AddComponentParameter(149, "Size", "sm");
						__builder.AddComponentParameter(150, "Weight", "quiet");
						__builder.AddComponentParameter(151, "Disabled", RuntimeHelpers.TypeCheck(Busy));
						__builder.AddComponentParameter(152, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => OnRemovePlayer.InvokeAsync(p.UserId))));
						__builder.AddAttribute(153, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
						{
							renderTreeBuilder3.AddContent(154, "Remove");
						}));
						__builder.CloseComponent();
					}
				}
				else
				{
					__builder.OpenElement(155, "span");
					__builder.AddAttribute(156, "class", "chip " + (p.IsReady ? "is-ok" : ""));
					__builder.AddContent(157, p.IsReady ? "Ready" : "Waiting");
					__builder.CloseElement();
					if (flag2 && p.IsReady)
					{
						__builder.OpenComponent<Button>(158);
						__builder.AddComponentParameter(159, "Size", "sm");
						__builder.AddComponentParameter(160, "Weight", "quiet");
						__builder.AddComponentParameter(161, "Disabled", RuntimeHelpers.TypeCheck(Busy));
						__builder.AddComponentParameter(162, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
						{
							_editing = true;
						})));
						__builder.AddAttribute(163, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
						{
							renderTreeBuilder3.AddContent(164, "Change deck");
						}));
						__builder.CloseComponent();
					}
				}
				if (flag2 && !SideFull(CivilWarCatalog.OtherSide(s)))
				{
					__builder.OpenComponent<Button>(165);
					__builder.AddComponentParameter(166, "Size", "sm");
					__builder.AddComponentParameter(167, "Weight", "quiet");
					__builder.AddComponentParameter(168, "Disabled", RuntimeHelpers.TypeCheck(Busy));
					__builder.AddComponentParameter(169, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => PickSide(CivilWarCatalog.OtherSide(s)))));
					__builder.AddAttribute(170, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
					{
						renderTreeBuilder3.AddContent(171, "Switch to ");
						renderTreeBuilder3.AddContent(172, CivilWarCatalog.SideName(CivilWarCatalog.OtherSide(s)));
					}));
					__builder.CloseComponent();
				}
				__builder.CloseElement();
			}
			for (int num3 = Game.Players.Count((GamePlayerDto gamePlayerDto) => gamePlayerDto.Side == s); num3 < Table.TeamSize; num3++)
			{
				__builder.AddMarkupContent(173, "<div class=\"tseat is-open\"><div class=\"tseat__who\"><b class=\"tseat__hero t-ink-3\">Open seat</b>\n                                <span class=\"t-small t-ink-3\">Anyone with the code or link can take it</span></div></div>");
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(174, "\n\n                ");
			__builder.OpenElement(175, "div");
			__builder.AddAttribute(176, "class", "cw-scenario");
			__builder.OpenElement(177, "div");
			__builder.AddAttribute(178, "class", "cw-scenario__head");
			__builder.AddMarkupContent(179, "<span class=\"t-label\">Scenario this side hands to the enemy</span>");
			if (flag && !_editingScenario.Contains(s))
			{
				__builder.OpenComponent<Button>(180);
				__builder.AddComponentParameter(181, "Size", "sm");
				__builder.AddComponentParameter(182, "Weight", "quiet");
				__builder.AddComponentParameter(183, "Disabled", RuntimeHelpers.TypeCheck(Busy));
				__builder.AddComponentParameter(184, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
				{
					BeginEditScenario(s);
				})));
				__builder.AddAttribute(185, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
				{
					renderTreeBuilder3.AddContent(186, (leader == null) ? "Build it" : "Change");
				}));
				__builder.CloseComponent();
			}
			__builder.CloseElement();
			if (flag && _editingScenario.Contains(s))
			{
				CompetitiveScenarioDto draft = _drafts[s];
				CivilWarCatalog.Leader leader2 = CivilWarCatalog.LeaderById(draft.LeaderId);
				__builder.OpenElement(187, "label");
				__builder.AddAttribute(188, "class", "field");
				__builder.AddMarkupContent(189, "<span class=\"t-label\">Leader</span>\n                            ");
				__builder.OpenElement(190, "select");
				__builder.AddAttribute(191, "class", "field__input");
				__builder.AddAttribute(192, "value", draft.LeaderId ?? "");
				__builder.AddAttribute(193, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
				{
					DraftLeader(s, e.Value?.ToString());
				}));
				__builder.AddAttribute(194, "disabled", Busy);
				__builder.OpenElement(195, "option");
				__builder.AddAttribute(196, "value");
				__builder.AddContent(197, "Choose a leader");
				__builder.CloseElement();
				foreach (CivilWarCatalog.Leader item in LeadersFor(s))
				{
					__builder.OpenElement(198, "option");
					__builder.AddAttribute(199, "value", item.VillainId);
					__builder.AddContent(200, item.Title);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(201, "\n                        ");
				__builder.OpenElement(202, "div");
				__builder.AddAttribute(203, "class", "cw-mods");
				__builder.OpenElement(204, "span");
				__builder.AddAttribute(205, "class", "t-label");
				__builder.AddMarkupContent(206, "Modular sets (3 or 4) · ");
				__builder.AddContent(207, draft.ModuleIds.Count);
				__builder.AddContent(208, " picked");
				__builder.CloseElement();
				__builder.AddMarkupContent(209, "\n                            ");
				__builder.OpenElement(210, "div");
				__builder.AddAttribute(211, "class", "cw-mods__grid");
				foreach (string item2 in CivilWarCatalog.ModulesFor(s))
				{
					string mid = item2;
					bool flag4 = draft.ModuleIds.Contains(mid, StringComparer.OrdinalIgnoreCase);
					__builder.OpenElement(212, "label");
					__builder.AddAttribute(213, "class", "cw-mod " + (flag4 ? "is-on" : ""));
					__builder.OpenElement(214, "input");
					__builder.AddAttribute(215, "type", "checkbox");
					__builder.AddAttribute(216, "checked", flag4);
					__builder.AddAttribute(217, "disabled", Busy || (!flag4 && draft.ModuleIds.Count >= 4));
					__builder.AddAttribute(218, "onchange", EventCallback.Factory.Create<ChangeEventArgs>(this, () =>
					{
						ToggleModule(s, mid);
					}));
					__builder.CloseElement();
					__builder.AddMarkupContent(219, "\n                                        ");
					__builder.OpenElement(220, "span");
					__builder.AddContent(221, ModuleName(mid));
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				if (leader2 != null)
				{
					__builder.OpenElement(222, "div");
					__builder.AddAttribute(223, "class", "cw-stages");
					__builder.OpenElement(224, "label");
					__builder.AddAttribute(225, "class", "field");
					__builder.AddMarkupContent(226, "<span class=\"t-label\">Stage 1 main scheme</span>\n                                    ");
					__builder.OpenElement(227, "select");
					__builder.AddAttribute(228, "class", "field__input");
					__builder.AddAttribute(229, "value", draft.MainSchemeStage1 ?? "");
					__builder.AddAttribute(230, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
					{
						draft.MainSchemeStage1 = e.Value?.ToString();
					}));
					__builder.AddAttribute(231, "disabled", Busy);
					__builder.OpenElement(232, "option");
					__builder.AddAttribute(233, "value");
					__builder.AddContent(234, "Choose");
					__builder.CloseElement();
					string[] stage1Options = leader2.Stage1Options;
					foreach (string text in stage1Options)
					{
						__builder.OpenElement(235, "option");
						__builder.AddAttribute(236, "value", text);
						__builder.AddContent(237, text);
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(238, "\n                                ");
					__builder.OpenElement(239, "label");
					__builder.AddAttribute(240, "class", "field");
					__builder.AddMarkupContent(241, "<span class=\"t-label\">Stage 2 main scheme</span>\n                                    ");
					__builder.OpenElement(242, "select");
					__builder.AddAttribute(243, "class", "field__input");
					__builder.AddAttribute(244, "value", draft.MainSchemeStage2 ?? "");
					__builder.AddAttribute(245, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
					{
						draft.MainSchemeStage2 = e.Value?.ToString();
					}));
					__builder.AddAttribute(246, "disabled", Busy);
					__builder.OpenElement(247, "option");
					__builder.AddAttribute(248, "value");
					__builder.AddContent(249, "Choose");
					__builder.CloseElement();
					stage1Options = leader2.Stage2Options;
					foreach (string text2 in stage1Options)
					{
						__builder.OpenElement(250, "option");
						__builder.AddAttribute(251, "value", text2);
						__builder.AddContent(252, text2);
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.OpenElement(253, "label");
				__builder.AddAttribute(254, "class", "cw-expert");
				__builder.OpenElement(255, "input");
				__builder.AddAttribute(256, "type", "checkbox");
				__builder.AddAttribute(257, "checked", draft.Expert);
				__builder.AddAttribute(258, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
				{
					CompetitiveScenarioDto competitiveScenarioDto2 = draft;
					object value2 = e.Value;
					bool flag5 = default;
					int num5;
					if (value2 is bool)
					{
						flag5 = (bool)value2;
						num5 = 1;
					}
					else
					{
						num5 = 0;
					}
					competitiveScenarioDto2.Expert = (byte)((uint)num5 & (flag5 ? 1u : 0u)) != 0;
				}));
				__builder.AddAttribute(259, "disabled", Busy);
				__builder.CloseElement();
				__builder.AddMarkupContent(260, "\n                            ");
				__builder.AddMarkupContent(261, "<span>Expert (leader stages III and IV)</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(262, "\n                        ");
				__builder.OpenElement(263, "div");
				__builder.AddAttribute(264, "class", "table__acts");
				__builder.OpenComponent<Button>(265);
				__builder.AddComponentParameter(266, "Size", "sm");
				__builder.AddComponentParameter(267, "Weight", "primary");
				__builder.AddComponentParameter(268, "Disabled", RuntimeHelpers.TypeCheck(Busy || _saving));
				__builder.AddComponentParameter(269, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => SaveScenario(s))));
				__builder.AddAttribute(270, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
				{
					renderTreeBuilder3.AddContent(271, _saving ? "Saving…" : "Save scenario");
				}));
				__builder.CloseComponent();
				__builder.AddMarkupContent(272, "\n                            ");
				__builder.OpenComponent<Button>(273);
				__builder.AddComponentParameter(274, "Size", "sm");
				__builder.AddComponentParameter(275, "Weight", "quiet");
				__builder.AddComponentParameter(276, "Disabled", RuntimeHelpers.TypeCheck(Busy));
				__builder.AddComponentParameter(277, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
				{
					_editingScenario.Remove(s);
				})));
				__builder.AddAttribute(278, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
				{
					renderTreeBuilder3.AddContent(279, "Cancel");
				}));
				__builder.CloseComponent();
				__builder.AddMarkupContent(280, "\n                            ");
				__builder.OpenComponent<Button>(281);
				__builder.AddComponentParameter(282, "Size", "sm");
				__builder.AddComponentParameter(283, "Weight", "quiet");
				__builder.AddComponentParameter(284, "Disabled", RuntimeHelpers.TypeCheck(Busy));
				__builder.AddComponentParameter(285, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
				{
					RandomizeScenario(s);
				})));
				__builder.AddComponentParameter(286, "Title", "Rulebook: choose leader, sets and schemes at random");
				__builder.AddAttribute(287, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
				{
					renderTreeBuilder3.AddContent(288, "Surprise me");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
				if (_scenarioErrors.TryGetValue(s, out string value) && !string.IsNullOrEmpty(value))
				{
					__builder.OpenElement(289, "p");
					__builder.AddAttribute(290, "class", "t-small t-danger");
					__builder.AddContent(291, value);
					__builder.CloseElement();
				}
			}
			else
			{
				__builder.OpenElement(292, "div");
				__builder.AddAttribute(293, "class", "cw-scenario__summary");
				__builder.OpenElement(294, "b");
				__builder.AddContent(295, leader?.Title ?? "No leader chosen");
				__builder.CloseElement();
				RenderTreeBuilder renderTreeBuilder2 = __builder;
				string textContent2;
				if (leader == null)
				{
					textContent2 = "";
				}
				else
				{
					textContent2 = (competitiveScenarioDto.Expert ? " · Expert" : " · Standard");
				}
				renderTreeBuilder2.AddContent(296, textContent2);
				__builder.AddMarkupContent(297, "\n                            ");
				__builder.OpenElement(298, "div");
				__builder.AddAttribute(299, "class", "t-small t-ink-2");
				__builder.AddContent(300, (competitiveScenarioDto.ModuleIds.Count == 0) ? "No modular sets chosen" : string.Join(", ", competitiveScenarioDto.ModuleIds.Select(ModuleName)));
				__builder.CloseElement();
				__builder.AddMarkupContent(301, "\n                            ");
				__builder.OpenElement(302, "div");
				__builder.AddAttribute(303, "class", "t-small t-ink-3");
				__builder.AddContent(304, string.IsNullOrEmpty(competitiveScenarioDto.MainSchemeStage1) ? "Stage 1: choose" : ("Stage 1: " + competitiveScenarioDto.MainSchemeStage1));
				__builder.AddMarkupContent(305, "\n                                · ");
				__builder.AddContent(306, string.IsNullOrEmpty(competitiveScenarioDto.MainSchemeStage2) ? "Stage 2: choose" : ("Stage 2: " + competitiveScenarioDto.MainSchemeStage2));
				__builder.CloseElement();
				if (competitiveScenarioDto.Validate() != null && !flag)
				{
					__builder.OpenElement(307, "span");
					__builder.AddAttribute(308, "class", "t-tiny t-ink-3");
					__builder.AddContent(309, "Waiting on the ");
					__builder.AddContent(310, CivilWarCatalog.SideName(s));
					__builder.AddContent(311, " side to finish building.");
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		if (Game.Players.Any((GamePlayerDto gamePlayerDto) => gamePlayerDto.Side == 0 && !string.Equals(gamePlayerDto.UserId, MyUserId, StringComparison.OrdinalIgnoreCase)))
		{
			__builder.OpenElement(312, "p");
			__builder.AddAttribute(313, "class", "t-small t-ink-3");
			__builder.AddContent(314, "Choosing a side: ");
			__builder.AddContent(315, string.Join(", ", from gamePlayerDto in Game.Players
				where gamePlayerDto.Side == 0 && !string.Equals(gamePlayerDto.UserId, MyUserId, StringComparison.OrdinalIgnoreCase)
				select gamePlayerDto.DisplayName));
			__builder.CloseElement();
		}
		__builder.OpenElement(316, "div");
		__builder.AddAttribute(317, "class", "table__acts");
		if (IsHost)
		{
			__builder.OpenComponent<Button>(318);
			__builder.AddComponentParameter(319, "Weight", "primary");
			__builder.AddComponentParameter(320, "Disabled", RuntimeHelpers.TypeCheck(Busy || !CanStart));
			__builder.AddComponentParameter(321, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => OnStart.InvokeAsync(1))));
			__builder.AddComponentParameter(322, "Title", RuntimeHelpers.TypeCheck(CanStart ? "Start the game" : StartHint));
			__builder.AddAttribute(323, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
			{
				renderTreeBuilder3.AddContent(324, CanStart ? "Start" : StartHint);
			}));
			__builder.CloseComponent();
		}
		else
		{
			__builder.OpenElement(325, "span");
			__builder.AddAttribute(326, "class", "t-small t-ink-2");
			__builder.AddContent(327, CanStart ? "Everything is set. Waiting for the host to start." : StartHint);
			__builder.CloseElement();
		}
		__builder.OpenComponent<Button>(328);
		__builder.AddComponentParameter(329, "Weight", "quiet");
		__builder.AddComponentParameter(330, "Disabled", RuntimeHelpers.TypeCheck(Busy));
		__builder.AddComponentParameter(331, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnLeave)));
		__builder.AddAttribute(332, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
		{
			renderTreeBuilder3.AddContent(333, IsHost ? "Close the table" : "Leave");
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
		if (!string.IsNullOrEmpty(Error))
		{
			__builder.OpenElement(334, "p");
			__builder.AddAttribute(335, "class", "t-small t-danger");
			__builder.AddContent(336, Error);
			__builder.CloseElement();
		}
		__builder.OpenComponent<LobbyChat>(337);
		__builder.AddComponentParameter(338, "GameId", RuntimeHelpers.TypeCheck(Game.Id));
		__builder.CloseComponent();
		__builder.CloseElement();
	}

	private bool SideFull(int side)
	{
		return Game.Players.Count((GamePlayerDto p) => p.Side == side && !string.Equals(p.UserId, MyUserId, StringComparison.OrdinalIgnoreCase)) >= Table.TeamSize;
	}

	private bool Edit(int side)
	{
		if (!IsHost)
		{
			GamePlayerDto? me = Me;
			if (me == null)
			{
				return false;
			}
			return me.Side == side;
		}
		return true;
	}

	private static string ModuleName(string id)
	{
		return OfficialCatalog.Modules.FirstOrDefault((SimpleModule m) => string.Equals(m.Id, id, StringComparison.OrdinalIgnoreCase))?.Name ?? id;
	}

	private static string ScenarioKey(string s)
	{
		return new string(s.Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
	}

	private IEnumerable<CivilWarCatalog.Leader> LeadersFor(int side)
	{
		return from l in CivilWarCatalog.LeadersFor(side)
			where !_hiddenLeaders.Contains(ScenarioKey(l.VillainId))
			select l;
	}

	protected override async Task OnInitializedAsync()
	{
		try
		{
			await Recents.LoadAsync();
		}
		catch
		{
		}
		try
		{
			PrivateScenarioAccessDto privateScenarioAccessDto = await Http.GetFromJsonAsync<PrivateScenarioAccessDto>("api/cards/private-scenarios");
			if (privateScenarioAccessDto != null)
			{
				_hiddenLeaders = new HashSet<string>(privateScenarioAccessDto.Hidden);
			}
		}
		catch
		{
		}
		_poll = new Timer((object? _) =>
		{
			InvokeAsync(async () =>
			{
				try
				{
					await OnChanged.InvokeAsync();
				}
				catch
				{
				}
			});
		}, null, 4000, 4000);
	}

	public void Dispose()
	{
		_poll?.Dispose();
	}

	private async Task PickSide(int side)
	{
		_error = null;
		HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/game/" + Game.Id + "/side", new UpdateCompetitiveSideRequest
		{
			Side = side
		});
		if (!httpResponseMessage.IsSuccessStatusCode)
		{
			_error = (await httpResponseMessage.Content.ReadAsStringAsync()).Trim().Trim('"');
		}
		await OnChanged.InvokeAsync();
	}

	private void BeginEditScenario(int side)
	{
		CompetitiveScenarioDto competitiveScenarioDto = Table.ScenarioFor(side);
		_drafts[side] = new CompetitiveScenarioDto
		{
			Side = side,
			LeaderId = competitiveScenarioDto.LeaderId,
			ModuleIds = competitiveScenarioDto.ModuleIds.ToList(),
			Expert = competitiveScenarioDto.Expert,
			MainSchemeStage1 = competitiveScenarioDto.MainSchemeStage1,
			MainSchemeStage2 = competitiveScenarioDto.MainSchemeStage2
		};
		_scenarioErrors[side] = null;
		_editingScenario.Add(side);
	}

	private void DraftLeader(int side, string? leaderId)
	{
		CompetitiveScenarioDto competitiveScenarioDto = _drafts[side];
		competitiveScenarioDto.LeaderId = (string.IsNullOrEmpty(leaderId) ? null : leaderId);
		CivilWarCatalog.Leader leader = CivilWarCatalog.LeaderById(competitiveScenarioDto.LeaderId);
		if (leader == null || !Enumerable.Contains(leader.Stage1Options, competitiveScenarioDto.MainSchemeStage1 ?? ""))
		{
			competitiveScenarioDto.MainSchemeStage1 = null;
		}
		if (leader == null || !Enumerable.Contains(leader.Stage2Options, competitiveScenarioDto.MainSchemeStage2 ?? ""))
		{
			competitiveScenarioDto.MainSchemeStage2 = null;
		}
	}

	private void ToggleModule(int side, string id)
	{
		CompetitiveScenarioDto competitiveScenarioDto = _drafts[side];
		string text = competitiveScenarioDto.ModuleIds.FirstOrDefault((string m) => string.Equals(m, id, StringComparison.OrdinalIgnoreCase));
		if (text != null)
		{
			competitiveScenarioDto.ModuleIds.Remove(text);
		}
		else if (competitiveScenarioDto.ModuleIds.Count < 4)
		{
			competitiveScenarioDto.ModuleIds.Add(id);
		}
	}

	private void RandomizeScenario(int side)
	{
		Random rng = Random.Shared;
		CompetitiveScenarioDto competitiveScenarioDto = _drafts[side];
		List<CivilWarCatalog.Leader> list = LeadersFor(side).ToList();
		CivilWarCatalog.Leader leader = list[rng.Next(list.Count)];
		competitiveScenarioDto.LeaderId = leader.VillainId;
		competitiveScenarioDto.ModuleIds = (from _ in CivilWarCatalog.ModulesFor(side)
			orderby rng.Next()
			select _).Take(rng.Next(3, 5)).ToList();
		competitiveScenarioDto.MainSchemeStage1 = leader.Stage1Options[rng.Next(leader.Stage1Options.Length)];
		competitiveScenarioDto.MainSchemeStage2 = leader.Stage2Options[rng.Next(leader.Stage2Options.Length)];
	}

	private async Task SaveScenario(int side)
	{
		_saving = true;
		_scenarioErrors[side] = null;
		try
		{
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/game/" + Game.Id + "/competitive/scenario", _drafts[side]);
			if (!httpResponseMessage.IsSuccessStatusCode)
			{
				Dictionary<int, string?> scenarioErrors = _scenarioErrors;
				scenarioErrors[side] = (await httpResponseMessage.Content.ReadAsStringAsync()).Trim().Trim('"');
			}
			else
			{
				_editingScenario.Remove(side);
				await OnChanged.InvokeAsync();
			}
		}
		catch (Exception ex)
		{
			_scenarioErrors[side] = ex.Message;
		}
		finally
		{
			_saving = false;
		}
	}

	private async Task CopyLink()
	{
		try
		{
			await JS.InvokeVoidAsync("mcTurn.ask");
		}
		catch
		{
		}
		try
		{
			await JS.InvokeVoidAsync("navigator.clipboard.writeText", InviteLink);
			_copied = true;
		}
		catch
		{
			_copied = false;
		}
	}

	private Task KeyUp(KeyboardEventArgs e)
	{
		if (!(e.Key == "Enter"))
		{
			return Task.CompletedTask;
		}
		return LockIn();
	}

	private Task UseDeck(string deckId)
	{
		_input = deckId;
		return LockIn();
	}

	private async Task LockIn()
	{
		if (string.IsNullOrWhiteSpace(_input))
		{
			return;
		}
		if (!MarvelCdbDeckInput.TryExtractDeckId(_input, out var deckId))
		{
			_error = "Enter a MarvelCDB deck ID, or a deck URL from MarvelCDB (marvelcdb.com/decklist/view/... or marvelcdb.com/deck/view/...) or MC4DB (mc4db.merlindumesnil.net/deck/view/...).";
			return;
		}
		_validating = true;
		_error = null;
		StateHasChanged();
		try
		{
			try
			{
				await JS.InvokeVoidAsync("mcTurn.ask");
			}
			catch
			{
			}
			HttpResponseMessage httpResponseMessage = await Http.PostAsJsonAsync("api/challenge/validate-deck", new ValidateRequest
			{
				DeckId = deckId
			});
			ValidateResponse validateResponse = ((!httpResponseMessage.IsSuccessStatusCode) ? null : (await httpResponseMessage.Content.ReadFromJsonAsync<ValidateResponse>()));
			ValidateResponse v = validateResponse;
			if ((v?.IsValid ?? false) && !string.IsNullOrEmpty(v.HeroName))
			{
				GamePlayerDto me = Me;
				CivilWarCatalog.Leader leader = ((me != null && me.Side > 0) ? CivilWarCatalog.LeaderById(Table.ScenarioFor(me.Side).LeaderId) : null);
				if (CivilWarCatalog.HeroSharesTitle(v.HeroName, leader))
				{
					_error = v.HeroName + " shares a title with your side's leader. Pick another hero.";
					return;
				}
				try
				{
					await Recents.RememberAsync(deckId, v.HeroName, v.Aspect, v.Aspect2, v.DeckName);
				}
				catch
				{
				}
				await OnLockIn.InvokeAsync((v.HeroName, v.Aspect ?? "aggression", deckId));
				_input = "";
				_editing = false;
			}
			else
			{
				_error = v?.Error ?? v?.Errors?.FirstOrDefault() ?? "That deck could not be loaded.";
			}
		}
		catch (Exception ex)
		{
			_error = "Error: " + ex.Message;
		}
		finally
		{
			_validating = false;
		}
	}
}
