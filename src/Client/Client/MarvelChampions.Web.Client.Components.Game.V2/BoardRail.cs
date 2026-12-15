using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class BoardRail : ComponentBase, IDisposable
{
	private readonly record struct LogSegment(string Text, GameLogCardDto? Card);

	private bool _recallOpen;

	private bool _wasLive;

	private string _draft = "";

	private ElementReference _chatList;

	private int _seen = -1;

	private bool _bodyHidden;

	private bool _wide;

	private const string SeenKey = "mc-v2-feedback-seen";

	private const string ShownKey = "mc-v2-feedback-shown";

	private bool _callout;

	private bool _eligible;

	private int _shown;

	private bool _railJustOpened;

	private bool _lastRailOpen;

	private ElementReference _flag;

	private static readonly Regex IdSuffix = new Regex("\\s*\\(ID:\\s*[0-9a-fA-F-]{8,}\\)", RegexOptions.Compiled);

	private static readonly Regex PhaseStart = new Regex("^(?:Started (?<phase>player|villain) phase - Round (?<round>\\d+)|Turn (?<round>\\d+) - (?<phase>player|villain) phase begins!?|Turn (?<round>\\d+) begins!?|(?<phase>villain) phase begins\\b.*|=== (?<phase>villain) phase ===)\\s*$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

	private static readonly Regex SourcePrefix = new Regex("^(?<who>[^:.!?]{2,48}?)(?:\\s*\\((?<card>[^()]{2,40})\\))?:\\s", RegexOptions.Compiled);

	[Parameter]
	public RenderFragment? Prompt { get; set; }

	[Parameter]
	public bool WatchingPhase { get; set; }

	[Parameter]
	public EventCallback OnPhaseContinue { get; set; }

	[Parameter]
	public string? Class { get; set; }

	[Parameter]
	public EventCallback OnSettings { get; set; }

	[Parameter]
	public EventCallback OnHome { get; set; }

	[Parameter]
	public EventCallback OnFeedback { get; set; }

	[Parameter]
	public EventCallback OnRulesLookup { get; set; }

	[Parameter]
	public bool Peeking { get; set; }

	[Parameter]
	public EventCallback OnTogglePeek { get; set; }

	[Parameter]
	public bool Zooming { get; set; }

	[Parameter]
	public EventCallback OnToggleZoom { get; set; }

	[Parameter]
	public int Turn { get; set; }

	[Parameter]
	public List<GameLogEntryDto> Entries { get; set; } = new List<GameLogEntryDto>();

	[Parameter]
	public VillainLedgerDto? Ledger { get; set; }

	[Parameter]
	public bool CanUndo { get; set; }

	[Parameter]
	public string? UndoBlockedReason { get; set; }

	[Parameter]
	public bool CanEndTurn { get; set; } = true;

	[Parameter]
	public EventCallback OnUndo { get; set; }

	[Parameter]
	public string? UndoDescription { get; set; }

	[Parameter]
	public List<UndoStepDto> UndoHistory { get; set; } = new List<UndoStepDto>();

	[Parameter]
	public EventCallback<int> OnRewind { get; set; }

	[Parameter]
	public EventCallback OnClose { get; set; }

	[Parameter]
	public EventCallback OnEndTurn { get; set; }

	[Parameter]
	public string Tab { get; set; } = "log";

	[Parameter]
	public EventCallback<string> TabChanged { get; set; }

	[Parameter]
	public string EndTurnLabel { get; set; } = "End turn";

	[Parameter]
	public string? TakeHitLabel { get; set; }

	[Parameter]
	public EventCallback OnTakeHit { get; set; }

	[Parameter]
	public List<PlayerStateDto> Players { get; set; } = new List<PlayerStateDto>();

	[Parameter]
	public string? MyPlayerId { get; set; }

	private PlayerStateDto? MySeat => Players.FirstOrDefault((PlayerStateDto p) => p.PlayerId == MyPlayerId);

	private string? TypingMention
	{
		get
		{
			int num = _draft.LastIndexOf('@');
			if (num < 0 || (num > 0 && !char.IsWhiteSpace(_draft[num - 1])))
			{
				return null;
			}
			string draft = _draft;
			int num2 = num + 1;
			return draft.Substring(num2, draft.Length - num2);
		}
	}

	private List<string> MentionOptions
	{
		get
		{
			string typed = TypingMention;
			if (typed == null)
			{
				return new List<string>();
			}
			return (from n in HeroNames(othersOnly: true)
				where n.StartsWith(typed, StringComparison.OrdinalIgnoreCase) && !n.Equals(typed, StringComparison.OrdinalIgnoreCase)
				select n).Take(6).ToList();
		}
	}

	private bool RailVisible
	{
		get
		{
			if (!RailOpen)
			{
				return _wide;
			}
			return true;
		}
	}

	[Parameter]
	public bool RailOpen { get; set; }

	private IEnumerable<GameLogEntryDto> Recent
	{
		get
		{
			string text = null;
			List<GameLogEntryDto> list = new List<GameLogEntryDto>();
			foreach (GameLogEntryDto item in Entries.AsEnumerable().Reverse().Where(IsForPlayers))
			{
				string text2 = Clean(item.Message);
				if (!(text2 == text))
				{
					text = text2;
					list.Add((text2 == item.Message) ? item : Rewritten(item, text2));
					if (list.Count == 100)
					{
						break;
					}
				}
			}
			return list;
		}
	}

	[CascadingParameter]
	public CardPeek? Peek { get; set; }

	[Inject]
	private TableChatService Chat { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "aside");
		__builder.AddAttribute(1, "class", "rail " + Class);
		__builder.AddAttribute(2, "aria-label", "Game status");
		if (Prompt != null)
		{
			__builder.AddContent(3, Prompt);
		}
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "rail__head");
		__builder.OpenElement(6, "span");
		__builder.AddAttribute(7, "class", "rail__tabs");
		__builder.OpenElement(8, "button");
		__builder.AddAttribute(9, "type", "button");
		__builder.AddAttribute(10, "class", "rail__tab " + ((Tab == "log" && !_bodyHidden) ? "is-on" : ""));
		__builder.AddAttribute(11, "aria-pressed", (Tab == "log" && !_bodyHidden) ? "true" : "false");
		RenderTreeBuilder renderTreeBuilder = __builder;
		string? value;
		if (Tab == "log")
		{
			value = (_bodyHidden ? "Show the event log" : "Hide the event log");
		}
		else
		{
			value = null;
		}
		renderTreeBuilder.AddAttribute(12, "title", value);
		__builder.AddAttribute(13, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Show("log")));
		__builder.AddContent(14, "Event log");
		__builder.CloseElement();
		__builder.AddMarkupContent(15, "\n            ");
		__builder.OpenElement(16, "button");
		__builder.AddAttribute(17, "type", "button");
		__builder.AddAttribute(18, "class", "rail__tab " + ((Tab == "chat" && !_bodyHidden) ? "is-on" : ""));
		__builder.AddAttribute(19, "aria-pressed", (Tab == "chat" && !_bodyHidden) ? "true" : "false");
		RenderTreeBuilder renderTreeBuilder2 = __builder;
		string? value2;
		if (Tab == "chat")
		{
			value2 = (_bodyHidden ? "Show the chat" : "Hide the chat");
		}
		else
		{
			value2 = null;
		}
		renderTreeBuilder2.AddAttribute(20, "title", value2);
		__builder.AddAttribute(21, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Show("chat")));
		__builder.AddMarkupContent(22, "\n                Chat\n");
		if (Chat.Unread > 0 && Tab != "chat")
		{
			__builder.OpenElement(23, "span");
			__builder.AddAttribute(24, "class", "rail__tab-dot " + ((Chat.UnreadMentions > 0) ? "rail__tab-dot--at" : ""));
			__builder.AddAttribute(25, "title", (Chat.UnreadMentions > 0) ? "Someone mentioned you" : null);
			__builder.AddContent(26, (Chat.UnreadMentions > 0) ? "@" : "");
			__builder.AddContent(27, Chat.Unread);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(28, "\n        ");
		__builder.OpenElement(29, "span");
		__builder.AddAttribute(30, "class", "t-label");
		__builder.AddContent(31, "Turn ");
		__builder.AddContent(32, Turn);
		__builder.CloseElement();
		__builder.AddMarkupContent(33, "\n        ");
		__builder.OpenElement(34, "span");
		__builder.AddAttribute(35, "class", "callout-at rail__keys");
		__builder.AddElementReferenceCapture(36, (ElementReference __value) =>
		{
			_flag = __value;
		});
		__builder.OpenComponent<Button>(37);
		__builder.AddComponentParameter(38, "Size", "sm");
		__builder.AddComponentParameter(39, "Weight", "quiet");
		__builder.AddComponentParameter(40, "Icon", "flag");
		__builder.AddComponentParameter(41, "Title", "Report something");
		__builder.AddComponentParameter(42, "Class", RuntimeHelpers.TypeCheck(_callout ? "is-lit" : null));
		__builder.AddComponentParameter(43, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Feedback)));
		__builder.CloseComponent();
		if (_callout)
		{
			__builder.OpenElement(44, "div");
			__builder.AddAttribute(45, "class", "callout");
			__builder.AddAttribute(46, "role", "status");
			__builder.AddMarkupContent(47, "<div class=\"callout__title t-label\">In-game feedback</div>\n                    ");
			__builder.AddMarkupContent(48, "<p class=\"callout__body\">\n                        Spot a bug or something that looks wrong? Use the flag. Your\n                        note is filed with the board exactly as it stands, so the\n                        moment can be replayed rather than guessed at.\n                    </p>\n                    ");
			__builder.OpenComponent<Button>(49);
			__builder.AddComponentParameter(50, "Size", "sm");
			__builder.AddComponentParameter(51, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)DismissCallout)));
			__builder.AddAttribute(52, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
			{
				renderTreeBuilder3.AddContent(53, "Got it");
			}));
			__builder.CloseComponent();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(54, "\n        ");
		__builder.OpenComponent<Button>(55);
		__builder.AddComponentParameter(56, "Size", "sm");
		__builder.AddComponentParameter(57, "Weight", "quiet");
		__builder.AddComponentParameter(58, "Icon", "eye");
		__builder.AddComponentParameter(59, "Title", "See the board");
		__builder.AddComponentParameter(60, "aria-pressed", Peeking ? "true" : "false");
		__builder.AddComponentParameter(61, "Class", RuntimeHelpers.TypeCheck(Peeking ? "is-lit" : null));
		__builder.AddComponentParameter(62, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnTogglePeek)));
		__builder.CloseComponent();
		__builder.AddMarkupContent(63, "\n        ");
		__builder.OpenComponent<Button>(64);
		__builder.AddComponentParameter(65, "Size", "sm");
		__builder.AddComponentParameter(66, "Weight", "quiet");
		__builder.AddComponentParameter(67, "Icon", "search");
		__builder.AddComponentParameter(68, "Title", RuntimeHelpers.TypeCheck(Zooming ? "Zoom cards: on (tap a card to see it big)" : "Zoom cards: tap a card to see it big"));
		__builder.AddComponentParameter(69, "aria-pressed", Zooming ? "true" : "false");
		__builder.AddComponentParameter(70, "Class", RuntimeHelpers.TypeCheck(Zooming ? "is-lit" : null));
		__builder.AddComponentParameter(71, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnToggleZoom)));
		__builder.CloseComponent();
		__builder.AddMarkupContent(72, "\n        ");
		__builder.OpenComponent<Button>(73);
		__builder.AddComponentParameter(74, "Size", "sm");
		__builder.AddComponentParameter(75, "Weight", "quiet");
		__builder.AddComponentParameter(76, "Icon", "info");
		__builder.AddComponentParameter(77, "Title", "Rules reference (RRG)");
		__builder.AddComponentParameter(78, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)RulesAction)));
		__builder.CloseComponent();
		__builder.AddMarkupContent(79, "\n        ");
		__builder.OpenComponent<Button>(80);
		__builder.AddComponentParameter(81, "Size", "sm");
		__builder.AddComponentParameter(82, "Weight", "quiet");
		__builder.AddComponentParameter(83, "Icon", "home");
		__builder.AddComponentParameter(84, "Title", "Home");
		__builder.AddComponentParameter(85, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnHome)));
		__builder.CloseComponent();
		__builder.AddMarkupContent(86, "\n        ");
		__builder.OpenComponent<Button>(87);
		__builder.AddComponentParameter(88, "Size", "sm");
		__builder.AddComponentParameter(89, "Weight", "quiet");
		__builder.AddComponentParameter(90, "Icon", "settings");
		__builder.AddComponentParameter(91, "Title", "Settings");
		__builder.AddComponentParameter(92, "Class", "rail__settings");
		__builder.AddComponentParameter(93, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnSettings)));
		__builder.CloseComponent();
		if (!_wide)
		{
			__builder.OpenComponent<Button>(94);
			__builder.AddComponentParameter(95, "Size", "sm");
			__builder.AddComponentParameter(96, "Weight", "quiet");
			__builder.AddComponentParameter(97, "Icon", "close");
			__builder.AddComponentParameter(98, "Title", "Close");
			__builder.AddComponentParameter(99, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnClose)));
			__builder.CloseComponent();
		}
		__builder.CloseElement();
		if (_bodyHidden)
		{
			__builder.OpenElement(100, "div");
			__builder.AddAttribute(101, "class", "rail__hidden t-small t-ink-3");
			__builder.AddContent(102, (Tab == "chat") ? "Chat" : "Event log");
			__builder.AddMarkupContent(103, " hidden. Press its tab to show it again.\n        ");
			__builder.CloseElement();
		}
		else if (Tab == "log")
		{
			VillainLedgerDto ledger = Ledger;
			if (ledger != null)
			{
				List<VillainLedgerEntryDto> entries = ledger.Entries;
				if (entries != null && entries.Count > 0)
				{
					__builder.OpenElement(104, "div");
					__builder.AddAttribute(105, "class", "rail__recall " + (Ledger.Live ? "is-live" : ""));
					__builder.OpenElement(106, "button");
					__builder.AddAttribute(107, "type", "button");
					__builder.AddAttribute(108, "class", "rail__recallbtn");
					__builder.AddAttribute(109, "aria-expanded", _recallOpen ? "true" : "false");
					__builder.AddAttribute(110, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						_recallOpen = !_recallOpen;
					}));
					__builder.OpenElement(111, "span");
					__builder.AddAttribute(112, "class", "t-label");
					__builder.AddContent(113, Ledger.Live ? "The villain phase, so far" : "What just happened");
					__builder.CloseElement();
					__builder.AddMarkupContent(114, "\n                    ");
					__builder.OpenElement(115, "span");
					__builder.AddAttribute(116, "class", "rail__recallmark");
					__builder.AddAttribute(117, "aria-hidden", "true");
					__builder.AddContent(118, _recallOpen ? "▾" : "▸");
					__builder.CloseElement();
					__builder.CloseElement();
					if (_recallOpen)
					{
						__builder.OpenComponent<VillainLedger>(119);
						__builder.AddComponentParameter(120, "Ledger", RuntimeHelpers.TypeCheck(Ledger));
						__builder.AddComponentParameter(121, "Compact", RuntimeHelpers.TypeCheck(value: true));
						__builder.CloseComponent();
					}
					__builder.CloseElement();
				}
			}
			__builder.OpenElement(122, "ul");
			__builder.AddAttribute(123, "class", "log rail__log");
			__builder.AddAttribute(124, "aria-live", "polite");
			__builder.AddAttribute(125, "aria-relevant", "additions");
			string text = null;
			foreach (GameLogEntryDto item in Recent)
			{
				string text2 = PhaseBreak(item.Message);
				if (text2 != null)
				{
					__builder.OpenElement(126, "li");
					__builder.AddAttribute(127, "class", "log__row log__row--phase");
					__builder.OpenElement(128, "span");
					__builder.AddAttribute(129, "class", "log__phase");
					__builder.AddContent(130, text2);
					__builder.CloseElement();
					__builder.CloseElement();
					text = null;
					continue;
				}
				string text3 = EffectSource(item.Message);
				bool flag = text3 != null && text3 == text;
				text = text3;
				__builder.OpenElement(131, "li");
				__builder.AddAttribute(132, "class", "log__row log__row--" + Kind(item) + " " + (flag ? "log__row--cont" : ""));
				__builder.AddMarkupContent(133, "<b class=\"log__kind\" aria-hidden=\"true\"></b>\n                    ");
				__builder.OpenElement(134, "span");
				__builder.AddAttribute(135, "title", item.Message);
				foreach (LogSegment item2 in Segments(item))
				{
					if (item2.Card == null || Peek == null)
					{
						__builder.OpenComponent<RulesText>(136);
						__builder.AddComponentParameter(137, "Text", RuntimeHelpers.TypeCheck(item2.Text));
						__builder.CloseComponent();
						continue;
					}
					GameLogCardDto card = item2.Card;
					bool wide = CardShape.IsWide(card.Type);
					__builder.OpenElement(138, "span");
					__builder.AddAttribute(139, "class", "log__card");
					__builder.AddAttribute(140, "data-peek");
					__builder.AddAttribute(141, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs ev) => Peek.HoverAt(JS, ev.ClientX, ev.ClientY, card.ImageUrl, card.Name, wide)));
					__builder.AddAttribute(142, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						Peek.Clear();
					}));
					__builder.AddAttribute(143, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs ev) => Peek.BeginPress(card.ImageUrl, card.Name, wide, ev.PointerType)));
					__builder.AddAttribute(144, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
					{
						Peek.EndPress();
					}));
					__builder.AddAttribute(145, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
					{
						Peek.EndPress();
					}));
					__builder.AddContent(146, item2.Text);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (Entries.Count == 0)
			{
				__builder.AddMarkupContent(147, "<li class=\"log__row\"><b class=\"log__kind\"></b><span class=\"t-ink-3\">Nothing has happened yet.</span></li>");
			}
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(148, "ul");
			__builder.AddAttribute(149, "class", "chat rail__log");
			__builder.AddAttribute(150, "aria-live", "polite");
			__builder.AddAttribute(151, "aria-relevant", "additions");
			__builder.AddElementReferenceCapture(152, (ElementReference __value) =>
			{
				_chatList = __value;
			});
			foreach (TableChatMessage message in Chat.Messages)
			{
				__builder.OpenElement(153, "li");
				__builder.AddAttribute(154, "class", "chat__row " + (message.IsSystem ? "chat__row--note" : "") + " " + (message.IsSpectator ? "chat__row--watcher" : "") + " " + (message.MentionsMe ? "chat__row--mention" : ""));
				if (message.IsSystem)
				{
					__builder.OpenElement(155, "span");
					__builder.AddAttribute(156, "class", "chat__note");
					__builder.AddContent(157, message.Text);
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(158, "span");
					__builder.AddAttribute(159, "class", "chat__who");
					if (message.IsSpectator)
					{
						__builder.OpenComponent<Glyph>(160);
						__builder.AddComponentParameter(161, "Name", "eye");
						__builder.AddComponentParameter(162, "Size", RuntimeHelpers.TypeCheck(11));
						__builder.AddComponentParameter(163, "Title", "Watching");
						__builder.CloseComponent();
					}
					__builder.AddContent(164, message.Sender);
					__builder.AddMarkupContent(165, "\n                            ");
					__builder.OpenComponent<NameplateTitle>(166);
					__builder.AddComponentParameter(167, "Title", RuntimeHelpers.TypeCheck(message.SenderTitle));
					__builder.CloseComponent();
					__builder.CloseElement();
					__builder.AddMarkupContent(168, "\n                        ");
					__builder.OpenElement(169, "span");
					__builder.AddAttribute(170, "class", "chat__said");
					foreach (var item3 in Segments(message.Text))
					{
						var (textContent, _) = item3;
						if (item3.IsName)
						{
							__builder.OpenElement(171, "b");
							__builder.AddAttribute(172, "class", "chat__at");
							__builder.AddContent(173, textContent);
							__builder.CloseElement();
						}
						else
						{
							__builder.AddContent(174, textContent);
						}
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			if (Chat.Messages.Count == 0)
			{
				__builder.AddMarkupContent(175, "<li class=\"chat__row chat__row--note\"><span class=\"chat__note\">\n                        Nothing said yet. Anyone watching this game can talk here, and so can you.\n                    </span></li>");
			}
			__builder.CloseElement();
			List<string> mentionOptions = MentionOptions;
			if (mentionOptions != null && mentionOptions.Count > 0)
			{
				__builder.OpenElement(176, "div");
				__builder.AddAttribute(177, "class", "chat__mentions");
				__builder.AddAttribute(178, "role", "listbox");
				__builder.AddAttribute(179, "aria-label", "Mention a player");
				foreach (string name in mentionOptions)
				{
					__builder.OpenElement(180, "button");
					__builder.AddAttribute(181, "type", "button");
					__builder.AddAttribute(182, "class", "chat__mention");
					__builder.AddAttribute(183, "role", "option");
					__builder.AddAttribute(184, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
					{
						PickMention(name);
					}));
					__builder.AddContent(185, "@" + name);
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.OpenElement(186, "form");
			__builder.AddAttribute(187, "class", "chat__compose");
			__builder.AddAttribute(188, "onsubmit", EventCallback.Factory.Create<EventArgs>((object)this, (Func<Task>)Send));
			__builder.AddEventPreventDefaultAttribute(189, "onsubmit", value: true);
			__builder.OpenElement(190, "input");
			__builder.AddAttribute(191, "class", "chat__input");
			__builder.AddAttribute(192, "placeholder", "Say something…");
			__builder.AddAttribute(193, "maxlength", "500");
			__builder.AddAttribute(194, "aria-label", "Message the table");
			__builder.AddAttribute(195, "value", BindConverter.FormatValue(_draft));
			__builder.AddAttribute(196, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				_draft = __value;
			}, _draft));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.AddMarkupContent(197, "\n            ");
			__builder.OpenComponent<Button>(198);
			__builder.AddComponentParameter(199, "Size", "sm");
			__builder.AddComponentParameter(200, "Weight", "primary");
			__builder.AddComponentParameter(201, "Type", "submit");
			__builder.AddComponentParameter(202, "Icon", "chat");
			__builder.AddComponentParameter(203, "Title", "Send");
			__builder.AddComponentParameter(204, "Disabled", RuntimeHelpers.TypeCheck(string.IsNullOrWhiteSpace(_draft)));
			__builder.CloseComponent();
			__builder.CloseElement();
		}
		__builder.OpenElement(205, "div");
		__builder.AddAttribute(206, "class", "rail__foot");
		if (WatchingPhase)
		{
			__builder.OpenComponent<Button>(207);
			__builder.AddComponentParameter(208, "Weight", "primary");
			__builder.AddComponentParameter(209, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnPhaseContinue)));
			__builder.AddAttribute(210, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
			{
				renderTreeBuilder3.AddContent(211, "Continue");
			}));
			__builder.CloseComponent();
		}
		else
		{
			__builder.OpenComponent<UndoControl>(212);
			__builder.AddComponentParameter(213, "CanUndo", RuntimeHelpers.TypeCheck(CanUndo));
			__builder.AddComponentParameter(214, "Description", RuntimeHelpers.TypeCheck(UndoDescription));
			__builder.AddComponentParameter(215, "BlockedReason", RuntimeHelpers.TypeCheck(UndoBlockedReason));
			__builder.AddComponentParameter(216, "History", RuntimeHelpers.TypeCheck(UndoHistory));
			__builder.AddComponentParameter(217, "OnRewind", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnRewind)));
			__builder.CloseComponent();
			string takeHit = TakeHitLabel;
			if (takeHit != null)
			{
				__builder.OpenComponent<Button>(218);
				__builder.AddComponentParameter(219, "Weight", "primary");
				__builder.AddComponentParameter(220, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnTakeHit)));
				__builder.AddAttribute(221, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
				{
					renderTreeBuilder3.AddContent(222, takeHit);
				}));
				__builder.CloseComponent();
			}
			else
			{
				__builder.OpenComponent<Button>(223);
				__builder.AddComponentParameter(224, "Weight", "primary");
				__builder.AddComponentParameter(225, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnEndTurn)));
				__builder.AddComponentParameter(226, "Disabled", RuntimeHelpers.TypeCheck(!CanEndTurn));
				__builder.AddComponentParameter(227, "Icon", "end-turn");
				__builder.AddAttribute(228, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder3) =>
				{
					renderTreeBuilder3.AddContent(229, EndTurnLabel);
				}));
				__builder.CloseComponent();
			}
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private async Task RulesAction()
	{
		try
		{
			await JS.InvokeVoidAsync("open", "/docs/rules-reference.pdf", "_blank");
		}
		catch
		{
		}
		if (OnRulesLookup.HasDelegate)
		{
			await OnRulesLookup.InvokeAsync();
		}
	}

	private static string MentionName(PlayerStateDto p)
	{
		if (!string.IsNullOrWhiteSpace(p.HeroTitle))
		{
			return p.HeroTitle;
		}
		return p.HeroName;
	}

	private IEnumerable<string> HeroNames(bool othersOnly)
	{
		return (from n in Players.Where((PlayerStateDto p) => !othersOnly || p.PlayerId != MyPlayerId).SelectMany((PlayerStateDto p) => othersOnly ? new string[1] { MentionName(p) } : new string[2]
			{
				MentionName(p),
				p.HeroName
			})
			where !string.IsNullOrWhiteSpace(n)
			select n).Distinct(StringComparer.OrdinalIgnoreCase);
	}

	private void PickMention(string name)
	{
		int num = _draft.LastIndexOf('@');
		if (num >= 0)
		{
			_draft = _draft.Substring(0, num + 1) + name + " ";
		}
	}

	private List<(string Text, bool IsName)> Segments(string text)
	{
		List<(string, bool)> list = new List<(string, bool)>();
		if (string.IsNullOrEmpty(text))
		{
			return list;
		}
		List<string> source = (from n in HeroNames(othersOnly: false)
			orderby n.Length descending
			select n).ToList();
		int i = 0;
		int num = 0;
		while (i < text.Length)
		{
			string text2 = ((text[i] == '@') ? source.FirstOrDefault((string n) => string.Compare(text, i + 1, n, 0, n.Length, StringComparison.OrdinalIgnoreCase) == 0) : null);
			if (text2 == null)
			{
				i++;
				continue;
			}
			if (i > num)
			{
				string text3 = text;
				int num2 = num;
				list.Add((text3.Substring(num2, i - num2), false));
			}
			list.Add((text.Substring(i, text2.Length + 1), true));
			i += text2.Length + 1;
			num = i;
		}
		if (num < text.Length)
		{
			string text4 = text;
			int num2 = num;
			list.Add((text4.Substring(num2, text4.Length - num2), false));
		}
		return list;
	}

	protected override void OnInitialized()
	{
		Chat.OnChanged += Refresh;
	}

	private void Refresh()
	{
		InvokeAsync((Action)StateHasChanged);
	}

	public void Dispose()
	{
		Chat.OnChanged -= Refresh;
	}

	private Task Show(string tab)
	{
		if (tab == Tab)
		{
			if (!_wide)
			{
				return OnClose.InvokeAsync();
			}
			_bodyHidden = !_bodyHidden;
			Chat.SetReading(tab == "chat" && !_bodyHidden && RailVisible);
			return Task.CompletedTask;
		}
		_bodyHidden = false;
		Chat.SetReading(tab == "chat" && RailVisible);
		return TabChanged.InvokeAsync(tab);
	}

	private void SyncReading()
	{
		Chat.SetReading(Tab == "chat" && !_bodyHidden && RailVisible);
	}

	private async Task Send()
	{
		string draft = _draft;
		_draft = "";
		await Chat.SendAsync(draft);
	}

	private async Task FollowChatAsync()
	{
		if (Tab != "chat")
		{
			_seen = -1;
		}
		else if (Chat.Messages.Count != _seen)
		{
			_seen = Chat.Messages.Count;
			try
			{
				await JS.InvokeVoidAsync("mcUi.scrollToEnd", _chatList);
			}
			catch
			{
			}
		}
	}

	protected override void OnParametersSet()
	{
		TableChatService chat = Chat;
		string? myPlayerId = MyPlayerId;
		PlayerStateDto mySeat = MySeat;
		chat.SetMe(myPlayerId, (mySeat == null) ? Array.Empty<string>() : new string[2] { mySeat.HeroName, mySeat.HeroTitle });
		SyncReading();
		bool flag = Ledger?.Live ?? false;
		if (flag != _wasLive)
		{
			_wasLive = flag;
			_recallOpen = flag;
		}
		if (RailOpen != _lastRailOpen)
		{
			_lastRailOpen = RailOpen;
			if (RailOpen)
			{
				_railJustOpened = true;
			}
		}
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		await FollowChatAsync();
		try
		{
			if (firstRender)
			{
				_wide = await JSRuntimeExtensions.InvokeAsync<double>(JS, "mcUi.viewportWidth", Array.Empty<object>()) >= 1280.0;
				SyncReading();
				if (!(await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "mc-v2-feedback-seen" }) == "true"))
				{
					int.TryParse(await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "mc-v2-feedback-shown" }), out _shown);
					if (_shown >= 3)
					{
						await JS.InvokeVoidAsync("localStorage.setItem", "mc-v2-feedback-seen", "true");
					}
					else
					{
						_eligible = true;
						await Task.Delay(2500);
						await TryShow();
					}
				}
			}
			else if (_eligible && _railJustOpened)
			{
				_railJustOpened = false;
				await Task.Delay(400);
				await TryShow();
			}
		}
		catch
		{
		}
	}

	private async Task TryShow()
	{
		bool flag = !_eligible || _callout;
		if (!flag)
		{
			flag = !(await FlagOnScreen());
		}
		if (!flag)
		{
			_eligible = false;
			await JS.InvokeVoidAsync("localStorage.setItem", "mc-v2-feedback-shown", (_shown + 1).ToString());
			_callout = true;
			StateHasChanged();
		}
	}

	private async Task<bool> FlagOnScreen()
	{
		PeekRect r = await JSRuntimeExtensions.InvokeAsync<PeekRect>(JS, "mcUi.rectOf", new object[1] { _flag });
		if (r == null || r.W <= 0.0)
		{
			return false;
		}
		double num = await JSRuntimeExtensions.InvokeAsync<double>(JS, "mcUi.viewportWidth", Array.Empty<object>());
		return num <= 0.0 || (r.X >= 0.0 && r.X + r.W <= num);
	}

	private async Task Feedback()
	{
		if (_callout)
		{
			await DismissCallout();
		}
		await OnFeedback.InvokeAsync();
	}

	private async Task DismissCallout()
	{
		_callout = false;
		try
		{
			await JS.InvokeVoidAsync("localStorage.setItem", "mc-v2-feedback-seen", "true");
		}
		catch
		{
		}
	}

	internal static string Clean(string? m)
	{
		if (!string.IsNullOrEmpty(m))
		{
			return IdSuffix.Replace(m, "").TrimEnd();
		}
		return "";
	}

	private static GameLogEntryDto Rewritten(GameLogEntryDto e, string message)
	{
		return new GameLogEntryDto
		{
			Message = message,
			ActionType = e.ActionType,
			Timestamp = e.Timestamp,
			TurnNumber = e.TurnNumber,
			Phase = e.Phase,
			ActorPlayerId = e.ActorPlayerId,
			Details = e.Details,
			Cards = e.Cards
		};
	}

	private static IEnumerable<LogSegment> Segments(GameLogEntryDto e)
	{
		string msg = e.Message ?? "";
		List<GameLogCardDto> cards = e.Cards;
		if (cards == null || cards.Count <= 0)
		{
			yield return new LogSegment(msg, null);
			yield break;
		}
		List<(int, int, GameLogCardDto)> list = new List<(int, int, GameLogCardDto)>();
		foreach (GameLogCardDto item in cards.OrderByDescending((GameLogCardDto c) => c.Name.Length))
		{
			if (string.IsNullOrEmpty(item.Name) || string.IsNullOrEmpty(item.ImageUrl))
			{
				continue;
			}
			int at = 0;
			while ((at = msg.IndexOf(item.Name, at, StringComparison.Ordinal)) >= 0)
			{
				int end = at + item.Name.Length;
				if (IsWordEdge(msg, at - 1) && IsWordEdge(msg, end) && !list.Any(((int Start, int End, GameLogCardDto Card) tuple2) => at < tuple2.End && end > tuple2.Start))
				{
					list.Add((at, end, item));
				}
				at = end;
			}
		}
		if (list.Count == 0)
		{
			yield return new LogSegment(msg, null);
			yield break;
		}
		int num = 0;
		foreach (var h in list.OrderBy(((int Start, int End, GameLogCardDto Card) tuple2) => tuple2.Start))
		{
			int num2;
			if (h.Item1 > num)
			{
				num2 = num;
				yield return new LogSegment(msg.Substring(num2, h.Item1 - num2), null);
			}
			(num2, _, _) = h;
			yield return new LogSegment(msg.Substring(num2, h.Item2 - num2), h.Item3);
			num = h.Item2;
		}
		if (num < msg.Length)
		{
			string text = msg;
			int num2 = num;
			yield return new LogSegment(text.Substring(num2, text.Length - num2), null);
		}
	}

	private static string? PhaseBreak(string? message)
	{
		Match match = PhaseStart.Match(message ?? "");
		if (!match.Success)
		{
			return null;
		}
		string text = (match.Groups["phase"].Success ? match.Groups["phase"].Value.ToLowerInvariant() : "player") + " phase";
		if (!match.Groups["round"].Success)
		{
			ReadOnlySpan<char> readOnlySpan = new ReadOnlySpan<char>(char.ToUpperInvariant(text[0]));
			string text2 = text;
			return string.Concat(readOnlySpan, text2.Substring(1, text2.Length - 1));
		}
		return "Round " + match.Groups["round"].Value + " · " + text;
	}

	private static bool IsWordEdge(string s, int i)
	{
		if (i < 0 || i >= s.Length)
		{
			return true;
		}
		char c = s[i];
		if (!char.IsLetterOrDigit(c))
		{
			return c != '-';
		}
		return false;
	}

	internal static string? EffectSource(string? message)
	{
		if (string.IsNullOrEmpty(message))
		{
			return null;
		}
		Match match = SourcePrefix.Match(message);
		if (!match.Success)
		{
			return null;
		}
		return (match.Groups["card"].Success ? match.Groups["card"].Value : match.Groups["who"].Value).Trim().ToLowerInvariant();
	}

	internal static bool IsForPlayers(GameLogEntryDto e)
	{
		string message = e.Message;
		if (string.IsNullOrWhiteSpace(message))
		{
			return false;
		}
		if (message.StartsWith('['))
		{
			return false;
		}
		if (message.Contains(" shuffled to ", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		if (message.StartsWith("Added encounter card (") || message.StartsWith("Dealt encounter card ("))
		{
			return false;
		}
		return true;
	}

	private static string Kind(GameLogEntryDto e)
	{
		string text = (e.ActionType ?? "").ToLowerInvariant();
		string text2 = (e.Message ?? "").ToLowerInvariant();
		if (text.Contains("villain") || text2.Contains("villain attacks"))
		{
			return "villain";
		}
		if (text2.Contains("defend"))
		{
			return "defend";
		}
		if (text2.Contains("engage") || text2.Contains("minion"))
		{
			return "enemy";
		}
		if (text2.Contains("threat") || text2.Contains("scheme"))
		{
			return "scheme";
		}
		if (text2.Contains("stunned") || text2.Contains("confused") || text2.Contains("tough"))
		{
			return "status";
		}
		return "player";
	}
}
