using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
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

public class TableRoom : ComponentBase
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

	private Dictionary<string, int>? _slots;

	private bool _validating;

	private bool _editing;

	private bool _copied;

	private string? _error;

	private string _wants = "any";

	private int _firstPlayer = -1;

	private bool _waitForAbsent;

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
	public EventCallback<(string Hero, string Aspect, long? DeckId, Dictionary<string, int>? DeckSlots)> OnLockIn { get; set; }

	[Parameter]
	public EventCallback<(int FirstPlayer, bool WaitForAbsent)> OnStart { get; set; }

	[Parameter]
	public EventCallback OnLeave { get; set; }

	[Parameter]
	public EventCallback<string> OnLfg { get; set; }

	[Parameter]
	public EventCallback OnLfgRemove { get; set; }

	[Parameter]
	public EventCallback<int> OnSeats { get; set; }

	[Parameter]
	public EventCallback<string> OnRemovePlayer { get; set; }

	private bool DraftSwapsAllowed
	{
		get
		{
			if (string.IsNullOrEmpty(Game.EndeavorVtChallengeId))
			{
				return !Game.CampaignRunId.HasValue;
			}
			return false;
		}
	}

	private bool IsHost => string.Equals(Game.HostUserId, MyUserId, StringComparison.OrdinalIgnoreCase);

	private bool AllLocked
	{
		get
		{
			if (Game.Players.Count > 0)
			{
				return Game.Players.All((GamePlayerDto p) => p.IsReady);
			}
			return false;
		}
	}

	private GamePlayerDto? Offline => Game.Players.FirstOrDefault((GamePlayerDto p) => !p.IsConnected && !string.Equals(p.UserId, MyUserId, StringComparison.OrdinalIgnoreCase));

	private bool CanStart
	{
		get
		{
			if (AllLocked && Game.Players.Count >= Game.MaxPlayers)
			{
				return Offline == null;
			}
			return false;
		}
	}

	private string StartHint
	{
		get
		{
			if (Game.Players.Count >= Game.MaxPlayers)
			{
				if (AllLocked)
				{
					return Offline?.DisplayName + " is offline";
				}
				return "Waiting for everyone to lock in";
			}
			return $"Waiting for {Game.MaxPlayers - Game.Players.Count} more";
		}
	}

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private IDeckBuilderApiService Builder { get; set; }

	[Inject]
	private RecentDecksService Recents { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "section");
		__builder.AddAttribute(1, "class", "table");
		__builder.OpenElement(2, "header");
		__builder.AddAttribute(3, "class", "table__head");
		__builder.OpenElement(4, "div");
		__builder.OpenElement(5, "div");
		__builder.AddAttribute(6, "class", "page__eyebrow");
		__builder.AddContent(7, Game.Name);
		__builder.CloseElement();
		__builder.AddMarkupContent(8, "\n            ");
		__builder.OpenElement(9, "h1");
		__builder.AddAttribute(10, "class", "table__villain");
		__builder.AddContent(11, Game.VillainName);
		__builder.CloseElement();
		__builder.AddMarkupContent(12, "\n            ");
		__builder.OpenElement(13, "p");
		__builder.AddAttribute(14, "class", "t-small t-ink-2");
		__builder.AddContent(15, Game.Difficulty);
		__builder.AddContent(16, (Game.Modules.Count > 0) ? (" · " + string.Join(", ", Game.Modules.Select((string m) => GameModeTokens.Describe(m) ?? m))) : "");
		__builder.AddMarkupContent(17, "\n                · ");
		__builder.AddContent(18, Game.MaxPlayers);
		__builder.AddMarkupContent(19, " seats\n            ");
		__builder.CloseElement();
		if (Game.CampaignRunId.HasValue)
		{
			__builder.AddMarkupContent(20, "<p class=\"t-small t-ink-3\">\n                    Campaign chapter. Each seat belongs to a member of the run and plays its locked hero;\n                    the run's deck changes (added and banned cards) are applied when the host starts.\n                </p>");
		}
		if (!string.IsNullOrEmpty(Game.EndeavorVtChallengeId))
		{
			__builder.AddMarkupContent(21, "<p class=\"t-small t-ink-3\">\n                    Endeavor mission. Every seat needs an account with this hero recruited and a deck\n                    from their own library; the result goes to each campaign.\n                </p>");
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(22, "\n        ");
		__builder.OpenElement(23, "div");
		__builder.AddAttribute(24, "class", "table__invite");
		__builder.OpenElement(25, "div");
		__builder.AddAttribute(26, "class", "table__code");
		__builder.AddAttribute(27, "title", "Friends can type this on the Play page");
		__builder.AddContent(28, Game.JoinCode ?? "—");
		__builder.CloseElement();
		__builder.AddMarkupContent(29, "\n            ");
		__builder.OpenElement(30, "div");
		__builder.AddAttribute(31, "class", "table__link t-tiny t-ink-3");
		__builder.AddContent(32, InviteLink);
		__builder.CloseElement();
		__builder.AddMarkupContent(33, "\n            ");
		__builder.OpenComponent<Button>(34);
		__builder.AddComponentParameter(35, "Size", "sm");
		__builder.AddComponentParameter(36, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)CopyLink)));
		__builder.AddAttribute(37, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
		{
			renderTreeBuilder3.AddContent(38, _copied ? "Copied" : "Copy link");
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.CloseElement();
		if (IsHost && Game.Players.Count < Game.MaxPlayers && !Game.CampaignRunId.HasValue)
		{
			__builder.OpenElement(39, "div");
			__builder.AddAttribute(40, "class", "table__lfg");
			__builder.OpenElement(41, "div");
			__builder.AddAttribute(42, "class", "table__lfg-row");
			__builder.OpenElement(43, "select");
			__builder.AddAttribute(44, "class", "field__input");
			__builder.AddAttribute(45, "disabled", Busy);
			__builder.AddAttribute(46, "aria-label", "Looking for");
			__builder.AddAttribute(47, "value", BindConverter.FormatValue(_wants));
			__builder.AddAttribute(48, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				_wants = __value;
			}, _wants));
			__builder.SetUpdatesAttributeName("value");
			foreach (var item in LfgWants.All)
			{
				__builder.OpenElement(49, "option");
				__builder.AddAttribute(50, "value", item.Key);
				__builder.AddContent(51, item.Label);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(52, "\n                ");
			__builder.OpenComponent<Button>(53);
			__builder.AddComponentParameter(54, "Size", "sm");
			__builder.AddComponentParameter(55, "Weight", RuntimeHelpers.TypeCheck(Game.LfgPosted ? "quiet" : "primary"));
			__builder.AddComponentParameter(56, "Disabled", RuntimeHelpers.TypeCheck(Busy));
			__builder.AddComponentParameter(57, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)PostLfg)));
			__builder.AddAttribute(58, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
			{
				renderTreeBuilder3.AddContent(59, Game.LfgPosted ? "Update" : "Find players");
			}));
			__builder.CloseComponent();
			if (Game.LfgPosted)
			{
				__builder.OpenComponent<Button>(60);
				__builder.AddComponentParameter(61, "Size", "sm");
				__builder.AddComponentParameter(62, "Weight", "quiet");
				__builder.AddComponentParameter(63, "Disabled", RuntimeHelpers.TypeCheck(Busy));
				__builder.AddComponentParameter(64, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnLfgRemove)));
				__builder.AddAttribute(65, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
				{
					renderTreeBuilder3.AddContent(66, "Take down");
				}));
				__builder.CloseComponent();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(67, "\n            ");
			__builder.OpenElement(68, "span");
			__builder.AddAttribute(69, "class", "t-tiny t-ink-3");
			RenderTreeBuilder renderTreeBuilder = __builder;
			string textContent;
			if (Game.LfgPosted)
			{
				textContent = (Game.LfgAvailable ? "Listed on the Play page and posted in the community Discord. Both follow the table as seats fill and come down when it closes." : "Listed on the Play page. The listing follows the table as seats fill and comes down when it closes.");
			}
			else
			{
				textContent = (Game.LfgAvailable ? "Looking for players? List the table on the Play page and post it, with its link, to the community Discord." : "Looking for players? List the table on the Play page.");
			}
			renderTreeBuilder.AddContent(70, textContent);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.OpenElement(71, "div");
		__builder.AddAttribute(72, "class", "table__seats");
		foreach (GamePlayerDto p in Game.Players.OrderBy((GamePlayerDto gamePlayerDto) => gamePlayerDto.PlayerNumber))
		{
			bool flag = string.Equals(p.UserId, MyUserId, StringComparison.OrdinalIgnoreCase);
			bool flag2 = !flag && !p.IsConnected;
			__builder.OpenElement(73, "div");
			__builder.AddAttribute(74, "class", "tseat " + (flag ? "is-mine" : "") + " " + (p.IsReady ? "is-ready" : "") + " " + (flag2 ? "is-offline" : ""));
			__builder.OpenElement(75, "div");
			__builder.AddAttribute(76, "class", "tseat__who");
			__builder.OpenElement(77, "b");
			__builder.AddAttribute(78, "class", "tseat__hero");
			if (!string.IsNullOrEmpty(p.HeroName))
			{
				__builder.OpenComponent<HeroRing>(79);
				__builder.AddComponentParameter(80, "Tier", RuntimeHelpers.TypeCheck(p.HeroRingTier));
				__builder.AddComponentParameter(81, "Hero", RuntimeHelpers.TypeCheck(p.HeroName));
				__builder.CloseComponent();
			}
			RenderTreeBuilder renderTreeBuilder2 = __builder;
			string? textContent2;
			if (string.IsNullOrEmpty(p.HeroName))
			{
				textContent2 = (flag ? "Your seat" : "Choosing…");
			}
			else
			{
				textContent2 = p.HeroName;
			}
			renderTreeBuilder2.AddContent(82, textContent2);
			__builder.CloseElement();
			__builder.AddMarkupContent(83, "\n                    ");
			__builder.OpenElement(84, "span");
			__builder.AddAttribute(85, "class", "t-small t-ink-3");
			if (!string.IsNullOrEmpty(p.PublicSlug))
			{
				__builder.OpenElement(86, "a");
				__builder.AddAttribute(87, "class", "t-ink-2");
				__builder.AddAttribute(88, "href", "/u/" + p.PublicSlug);
				__builder.AddAttribute(89, "target", "_blank");
				__builder.AddAttribute(90, "rel", "noopener");
				__builder.AddContent(91, p.DisplayName);
				__builder.CloseElement();
			}
			else
			{
				__builder.AddContent(92, p.DisplayName);
			}
			__builder.AddContent(93, p.IsHost ? " · host" : "");
			__builder.AddContent(94, flag ? " · you" : "");
			__builder.AddMarkupContent(95, "\n                        ");
			__builder.AddContent(96, (!string.IsNullOrEmpty(p.Aspect) && !string.IsNullOrEmpty(p.HeroName)) ? (" · " + p.Aspect) : "");
			__builder.CloseElement();
			__builder.AddMarkupContent(97, "\n                    ");
			__builder.OpenComponent<NameplateTitle>(98);
			__builder.AddComponentParameter(99, "Title", RuntimeHelpers.TypeCheck(p.Title));
			__builder.CloseComponent();
			long? marvelCdbDeckId = p.MarvelCdbDeckId;
			if (marvelCdbDeckId.HasValue)
			{
				long valueOrDefault = marvelCdbDeckId.GetValueOrDefault();
				__builder.OpenElement(100, "a");
				__builder.AddAttribute(101, "class", "t-tiny t-ink-3");
				__builder.AddAttribute(102, "href", DeckReference.WebUrl(valueOrDefault));
				__builder.AddAttribute(103, "target", "_blank");
				__builder.AddAttribute(104, "rel", "noopener");
				__builder.AddContent(105, p.DeckName ?? DeckReference.FallbackName(valueOrDefault));
				__builder.CloseElement();
			}
			__builder.CloseElement();
			if (flag && (!p.IsReady || _editing))
			{
				__builder.OpenElement(106, "div");
				__builder.AddAttribute(107, "class", "tseat__pick");
				__builder.OpenElement(108, "label");
				__builder.AddAttribute(109, "class", "field");
				__builder.AddMarkupContent(110, "<span class=\"t-label\">Your deck</span>\n                            ");
				__builder.OpenElement(111, "input");
				__builder.AddAttribute(112, "class", "field__input");
				__builder.AddAttribute(113, "type", "text");
				__builder.AddAttribute(114, "placeholder", "Deck ID or marvelcdb.com link");
				__builder.AddAttribute(115, "value", _input);
				__builder.AddAttribute(116, "oninput", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
				{
					_input = e.Value?.ToString() ?? string.Empty;
				}));
				__builder.AddAttribute(117, "onkeyup", EventCallback.Factory.Create((object)this, (Func<KeyboardEventArgs, Task>)KeyUp));
				__builder.AddAttribute(118, "disabled", Busy || _validating);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(119, "\n                        ");
				__builder.OpenElement(120, "div");
				__builder.AddAttribute(121, "class", "hand-seat__acts");
				__builder.OpenComponent<Button>(122);
				__builder.AddComponentParameter(123, "Size", "sm");
				__builder.AddComponentParameter(124, "Weight", "primary");
				__builder.AddComponentParameter(125, "Disabled", RuntimeHelpers.TypeCheck(Busy || _validating || string.IsNullOrWhiteSpace(_input)));
				__builder.AddComponentParameter(126, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)LockIn)));
				__builder.AddAttribute(127, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
				{
					renderTreeBuilder3.AddContent(128, _validating ? "Checking…" : "Lock in");
				}));
				__builder.CloseComponent();
				__builder.AddMarkupContent(129, "\n                            ");
				__builder.OpenComponent<BuiltDeckPicker>(130);
				__builder.AddComponentParameter(131, "Size", "sm");
				__builder.AddComponentParameter(132, "Disabled", RuntimeHelpers.TypeCheck(Busy || _validating));
				__builder.AddComponentParameter(133, "OnPicked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)UseBuiltDeck)));
				__builder.CloseComponent();
				__builder.AddMarkupContent(134, "\n                            ");
				__builder.OpenComponent<PreconPicker>(135);
				__builder.AddComponentParameter(136, "Size", "sm");
				__builder.AddComponentParameter(137, "Disabled", RuntimeHelpers.TypeCheck(Busy || _validating));
				__builder.AddComponentParameter(138, "OnPicked", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)UseDeck)));
				__builder.CloseComponent();
				__builder.CloseElement();
				if (DraftSwapsAllowed)
				{
					__builder.OpenComponent<DraftSwap>(139);
					__builder.AddComponentParameter(140, "Deck", RuntimeHelpers.TypeCheck(_input));
					__builder.AddComponentParameter(141, "Slots", RuntimeHelpers.TypeCheck(_slots));
					__builder.AddComponentParameter(142, "SlotsChanged", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, (Dictionary<string, int> v) =>
					{
						_slots = v;
					})));
					__builder.AddComponentParameter(143, "Disabled", RuntimeHelpers.TypeCheck(Busy || _validating));
					__builder.CloseComponent();
				}
				if (Recents.Decks.Count > 0)
				{
					__builder.OpenElement(144, "div");
					__builder.AddAttribute(145, "class", "hand-seat__recent");
					__builder.AddMarkupContent(146, "<span class=\"t-tiny t-ink-3\">Recent</span>");
					foreach (RecentDecksService.RecentDeck deck in Recents.Decks)
					{
						RecentDecksService.RecentDeck rd = deck;
						__builder.OpenComponent<Button>(147);
						__builder.AddComponentParameter(148, "Size", "sm");
						__builder.AddComponentParameter(149, "Weight", "quiet");
						__builder.AddComponentParameter(150, "Disabled", RuntimeHelpers.TypeCheck(Busy || _validating));
						__builder.AddComponentParameter(151, "Title", RuntimeHelpers.TypeCheck(rd.Name + (string.IsNullOrEmpty(rd.Aspect) ? "" : (" · " + rd.Aspect))));
						__builder.AddComponentParameter(152, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => UseDeck(rd.Id.ToString()))));
						__builder.AddAttribute(153, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
						{
							renderTreeBuilder3.AddContent(154, rd.Label);
						}));
						__builder.CloseComponent();
					}
					__builder.CloseElement();
				}
				if (!string.IsNullOrEmpty(_error))
				{
					__builder.OpenElement(155, "p");
					__builder.AddAttribute(156, "class", "t-small t-danger");
					__builder.AddContent(157, _error);
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			else if (flag2)
			{
				__builder.OpenElement(158, "span");
				__builder.AddAttribute(159, "class", "chip is-off");
				__builder.AddAttribute(160, "title", p.CanRemove ? "Not connected" : "Their connection dropped; waiting for them to come back");
				__builder.AddContent(161, p.CanRemove ? "Offline" : $"Reconnecting… {p.ReconnectSecondsLeft}s");
				__builder.CloseElement();
				if (IsHost && p.CanRemove)
				{
					__builder.OpenComponent<Button>(162);
					__builder.AddComponentParameter(163, "Size", "sm");
					__builder.AddComponentParameter(164, "Weight", "quiet");
					__builder.AddComponentParameter(165, "Disabled", RuntimeHelpers.TypeCheck(Busy));
					__builder.AddComponentParameter(166, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => OnRemovePlayer.InvokeAsync(p.UserId))));
					__builder.AddAttribute(167, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
					{
						renderTreeBuilder3.AddContent(168, "Remove");
					}));
					__builder.CloseComponent();
				}
			}
			else
			{
				__builder.OpenElement(169, "span");
				__builder.AddAttribute(170, "class", "chip " + (p.IsReady ? "is-ok" : ""));
				__builder.AddContent(171, p.IsReady ? "Ready" : "Waiting");
				__builder.CloseElement();
				if (flag && p.IsReady)
				{
					__builder.OpenComponent<Button>(172);
					__builder.AddComponentParameter(173, "Size", "sm");
					__builder.AddComponentParameter(174, "Weight", "quiet");
					__builder.AddComponentParameter(175, "Disabled", RuntimeHelpers.TypeCheck(Busy));
					__builder.AddComponentParameter(176, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () =>
					{
						_editing = true;
					})));
					__builder.AddAttribute(177, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
					{
						renderTreeBuilder3.AddContent(178, "Change deck");
					}));
					__builder.CloseComponent();
				}
			}
			__builder.CloseElement();
		}
		for (int num = Game.Players.Count; num < Game.MaxPlayers; num++)
		{
			__builder.OpenElement(179, "div");
			__builder.AddAttribute(180, "class", "tseat is-open");
			__builder.OpenElement(181, "div");
			__builder.AddAttribute(182, "class", "tseat__who");
			__builder.AddMarkupContent(183, "<b class=\"tseat__hero t-ink-3\">Open seat</b>\n                    ");
			__builder.OpenElement(184, "span");
			__builder.AddAttribute(185, "class", "t-small t-ink-3");
			__builder.AddContent(186, Game.CampaignRunId.HasValue ? "For a member of the campaign run" : "Anyone with the code or link can take it");
			__builder.CloseElement();
			__builder.CloseElement();
			if (IsHost && !Game.CampaignRunId.HasValue)
			{
				__builder.OpenComponent<Button>(187);
				__builder.AddComponentParameter(188, "Size", "sm");
				__builder.AddComponentParameter(189, "Weight", "quiet");
				__builder.AddComponentParameter(190, "Disabled", RuntimeHelpers.TypeCheck(Busy));
				__builder.AddComponentParameter(191, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)RemoveOpenSeats)));
				__builder.AddAttribute(192, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
				{
					renderTreeBuilder3.AddContent(193, "Remove");
				}));
				__builder.CloseComponent();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		if (IsHost && Game.Players.Count > 1 && !Game.CampaignRunId.HasValue)
		{
			__builder.OpenElement(194, "label");
			__builder.AddAttribute(195, "class", "field table__first");
			__builder.AddMarkupContent(196, "<span class=\"t-label\">First player</span>\n            ");
			__builder.OpenElement(197, "select");
			__builder.AddAttribute(198, "class", "field__input");
			__builder.AddAttribute(199, "value", _firstPlayer);
			__builder.AddAttribute(200, "onchange", EventCallback.Factory.Create((object)this, (Action<ChangeEventArgs>)FirstPlayerPicked));
			__builder.AddAttribute(201, "disabled", Busy);
			foreach (GamePlayerDto item2 in Game.Players.OrderBy((GamePlayerDto gamePlayerDto) => gamePlayerDto.PlayerNumber))
			{
				__builder.OpenElement(202, "option");
				__builder.AddAttribute(203, "value", item2.PlayerNumber);
				__builder.AddContent(204, FirstPlayerLabel(item2));
				__builder.CloseElement();
			}
			__builder.OpenElement(205, "option");
			__builder.AddAttribute(206, "value", "0");
			__builder.AddContent(207, "Random");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		if (IsHost && Game.MaxPlayers > 1)
		{
			__builder.OpenElement(208, "label");
			__builder.AddAttribute(209, "class", "table__wait");
			__builder.OpenElement(210, "input");
			__builder.AddAttribute(211, "type", "checkbox");
			__builder.AddAttribute(212, "checked", _waitForAbsent);
			__builder.AddAttribute(213, "disabled", Busy);
			__builder.AddAttribute(214, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) =>
			{
				object value = e.Value;
				bool flag3 = default;
				int num2;
				if (value is bool)
				{
					flag3 = (bool)value;
					num2 = 1;
				}
				else
				{
					num2 = 0;
				}
				_waitForAbsent = (byte)((uint)num2 & (flag3 ? 1u : 0u)) != 0;
			}));
			__builder.CloseElement();
			__builder.AddMarkupContent(215, "\n            ");
			__builder.AddMarkupContent(216, "<span>\n                Wait for players who go offline\n                <span class=\"t-tiny t-ink-3\">Off: their turn is passed after 2 minutes. On: the table waits until they are back.</span></span>");
			__builder.CloseElement();
		}
		__builder.OpenElement(217, "div");
		__builder.AddAttribute(218, "class", "table__acts");
		if (IsHost)
		{
			__builder.OpenComponent<Button>(219);
			__builder.AddComponentParameter(220, "Weight", "primary");
			__builder.AddComponentParameter(221, "Disabled", RuntimeHelpers.TypeCheck(Busy || !CanStart));
			__builder.AddComponentParameter(222, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Start)));
			__builder.AddComponentParameter(223, "Title", RuntimeHelpers.TypeCheck(CanStart ? "Start the game" : StartHint));
			__builder.AddAttribute(224, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
			{
				renderTreeBuilder3.AddContent(225, CanStart ? "Start" : StartHint);
			}));
			__builder.CloseComponent();
		}
		else
		{
			__builder.OpenElement(226, "span");
			__builder.AddAttribute(227, "class", "t-small t-ink-2");
			__builder.AddContent(228, AllLocked ? "Everyone is ready. Waiting for the host to start." : "The host starts once everyone has locked in.");
			__builder.CloseElement();
		}
		__builder.OpenComponent<Button>(229);
		__builder.AddComponentParameter(230, "Weight", "quiet");
		__builder.AddComponentParameter(231, "Disabled", RuntimeHelpers.TypeCheck(Busy));
		__builder.AddComponentParameter(232, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnLeave)));
		__builder.AddAttribute(233, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
		{
			renderTreeBuilder3.AddContent(234, IsHost ? "Close the table" : "Leave");
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
		if (!string.IsNullOrEmpty(Error))
		{
			__builder.OpenElement(235, "p");
			__builder.AddAttribute(236, "class", "t-small t-danger");
			__builder.AddContent(237, Error);
			__builder.CloseElement();
		}
		__builder.OpenComponent<LobbyChat>(238);
		__builder.AddComponentParameter(239, "GameId", RuntimeHelpers.TypeCheck(Game.Id));
		__builder.CloseComponent();
		__builder.CloseElement();
	}

	protected override async Task OnInitializedAsync()
	{
		if (!string.IsNullOrEmpty(Game.LfgWants))
		{
			_wants = Game.LfgWants;
		}
		try
		{
			await Recents.LoadAsync();
		}
		catch
		{
		}
	}

	protected override void OnParametersSet()
	{
		if (_firstPlayer != 0 && !Game.Players.Any((GamePlayerDto p) => p.PlayerNumber == _firstPlayer))
		{
			_firstPlayer = Game.Players.FirstOrDefault((GamePlayerDto p) => p.IsHost)?.PlayerNumber ?? Game.Players.OrderBy((GamePlayerDto p) => p.PlayerNumber).FirstOrDefault()?.PlayerNumber ?? 1;
		}
	}

	private void FirstPlayerPicked(ChangeEventArgs e)
	{
		_firstPlayer = ((!int.TryParse(e.Value?.ToString(), out var result)) ? 1 : result);
	}

	private static string FirstPlayerLabel(GamePlayerDto p)
	{
		string text = (string.IsNullOrEmpty(p.HeroName) ? "choosing a hero" : p.HeroName);
		return p.DisplayName + " · " + text;
	}

	private Task Start()
	{
		return OnStart.InvokeAsync(((_firstPlayer < 0) ? 1 : _firstPlayer, _waitForAbsent));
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

	private async Task PostLfg()
	{
		try
		{
			await JS.InvokeVoidAsync("mcTurn.ask");
		}
		catch
		{
		}
		await OnLfg.InvokeAsync(_wants);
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

	private async Task UseBuiltDeck(string deckId)
	{
		if (DraftSwapsAllowed && long.TryParse(deckId, out var deckRef))
		{
			try
			{
				SavedDraftDto savedDraftDto = (await Builder.GetDecksAsync()).FirstOrDefault((SavedDraftDto d) => d.DeckRef == deckRef);
				if (savedDraftDto != null && savedDraftDto.DraftSlots.Values.Sum() > 0)
				{
					_input = deckId;
					_error = null;
					return;
				}
			}
			catch
			{
			}
		}
		await UseDeck(deckId);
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
				try
				{
					await Recents.RememberAsync(deckId, v.HeroName, v.Aspect, v.Aspect2, v.DeckName);
				}
				catch
				{
				}
				await OnLockIn.InvokeAsync((v.HeroName, v.Aspect ?? "aggression", deckId, DraftSwapsAllowed ? _slots : null));
				_input = "";
				_slots = null;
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

	private Task RemoveOpenSeats()
	{
		return OnSeats.InvokeAsync(Math.Max(1, Game.Players.Count));
	}
}
