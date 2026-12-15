using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class GameSettings : ComponentBase
{
	private static readonly (string Type, string Name)[] KeyStatuses = new (string, string)[5]
	{
		("tough", "Tough"),
		("stunned", "Stunned"),
		("confused", "Confused"),
		("retaliate", "Retaliate"),
		("guard", "Guard")
	};

	private bool? _waitOverride;

	private bool _savingWait;

	private bool _waitFailed;

	private bool followActive;

	private bool _concedeArmed;

	private bool sound = true;

	private int volume = 50;

	private bool animations = true;

	private bool handOverlays = true;

	private bool autoResolve;

	private bool hoverPreview = true;

	private bool tableNotices = true;

	private bool askGameEnd = true;

	private bool plainBoard;

	private string cardSize = "standard";

	private string beatPace = "normal";

	private string cardLanguage = "en";

	private string theme = "dark";

	private bool systemReduced;

	[Parameter]
	public bool Open { get; set; }

	[Parameter]
	public EventCallback OnClose { get; set; }

	[Parameter]
	public string? GameId { get; set; }

	[Parameter]
	public bool SignedIn { get; set; }

	[Parameter]
	public string BoardTheme { get; set; } = "classic";

	[Parameter]
	public EventCallback<string> BoardThemeChanged { get; set; }

	[Parameter]
	public bool IsAdmin { get; set; }

	[Parameter]
	public EventCallback OnSimulateTurn { get; set; }

	[Parameter]
	public bool IsSimulating { get; set; }

	[Parameter]
	public bool ShowFollowActive { get; set; }

	[Parameter]
	public EventCallback<bool> FollowActiveChanged { get; set; }

	[Parameter]
	public bool IsTableHost { get; set; }

	[Parameter]
	public bool WaitForAbsent { get; set; }

	private bool Waiting => _waitOverride ?? WaitForAbsent;

	[Inject]
	private NavigationManager Nav { get; set; }

	[Inject]
	private UiVersionService Ui { get; set; }

	[Inject]
	private IGameApiService GameApi { get; set; }

	[Inject]
	private LabsService Labs { get; set; }

	[Inject]
	private ResponsePrefs Prefs { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private AnimationService AnimationService { get; set; }

	[Inject]
	private SoundService SoundService { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<Sheet>(0);
		__builder.AddComponentParameter(1, "Open", RuntimeHelpers.TypeCheck(Open));
		__builder.AddComponentParameter(2, "Title", "Settings");
		__builder.AddComponentParameter(3, "OnClose", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnClose)));
		__builder.AddAttribute(4, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			if (!string.IsNullOrEmpty(GameId))
			{
				renderTreeBuilder.OpenElement(5, "section");
				renderTreeBuilder.AddAttribute(6, "class", "set__group");
				renderTreeBuilder.AddMarkupContent(7, "<h3 class=\"t-label\">This game</h3>\n            ");
				renderTreeBuilder.OpenElement(8, "p");
				renderTreeBuilder.AddAttribute(9, "class", "t-small t-ink-2");
				if (SignedIn)
				{
					renderTreeBuilder.AddMarkupContent(10, "Leave whenever you like: the game is waiting for you on the Play page,\n                    at the turn you left it.");
				}
				else
				{
					renderTreeBuilder.AddMarkupContent(11, "Leave whenever you like, at the turn you left it. You're not signed in,\n                    so only this page's link brings you back: bookmark it, or sign in so\n                    unfinished games wait for you on the Play page.");
				}
				renderTreeBuilder.AddMarkupContent(12, "                Concede instead when the loss is certain and you\n                would rather not play it out. It counts as a defeat.\n            ");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(13, "\n            ");
				renderTreeBuilder.OpenElement(14, "div");
				renderTreeBuilder.AddAttribute(15, "class", "set__foot set__foot--acts");
				renderTreeBuilder.OpenComponent<Button>(16);
				renderTreeBuilder.AddComponentParameter(17, "Weight", "quiet");
				renderTreeBuilder.AddComponentParameter(18, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Leave)));
				renderTreeBuilder.AddAttribute(19, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(20, "Leave and come back later");
				}));
				renderTreeBuilder.CloseComponent();
				renderTreeBuilder.AddMarkupContent(21, "\n                ");
				renderTreeBuilder.OpenComponent<Button>(22);
				renderTreeBuilder.AddComponentParameter(23, "Weight", RuntimeHelpers.TypeCheck(_concedeArmed ? "primary" : "quiet"));
				renderTreeBuilder.AddComponentParameter(24, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Concede)));
				renderTreeBuilder.AddAttribute(25, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(26, _concedeArmed ? "Concede? Press again" : "Concede");
				}));
				renderTreeBuilder.CloseComponent();
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
			}
			if (IsTableHost)
			{
				renderTreeBuilder.OpenElement(27, "section");
				renderTreeBuilder.AddAttribute(28, "class", "set__group");
				renderTreeBuilder.AddMarkupContent(29, "<h3 class=\"t-label\">This table</h3>\n            ");
				renderTreeBuilder.OpenElement(30, "label");
				renderTreeBuilder.AddAttribute(31, "class", "set__row");
				renderTreeBuilder.OpenElement(32, "input");
				renderTreeBuilder.AddAttribute(33, "type", "checkbox");
				renderTreeBuilder.AddAttribute(34, "checked", Waiting);
				renderTreeBuilder.AddAttribute(35, "disabled", _savingWait);
				renderTreeBuilder.AddAttribute(36, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)WaitToggled));
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(37, "\n                ");
				renderTreeBuilder.AddMarkupContent(38, "<span class=\"set__name\">Wait for players who go offline</span>");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(39, "\n            ");
				renderTreeBuilder.AddMarkupContent(40, "<p class=\"t-small t-ink-2\">\n                Off, an offline player's turn is passed after 2 minutes. On, the table waits for them,\n                so everyone can close the page and take their turn later.\n            </p>");
				if (_waitFailed)
				{
					renderTreeBuilder.AddMarkupContent(41, "<p class=\"t-small t-danger\">That could not be changed. Try again in a moment.</p>");
				}
				renderTreeBuilder.CloseElement();
			}
			renderTreeBuilder.OpenElement(42, "section");
			renderTreeBuilder.AddAttribute(43, "class", "set__group");
			renderTreeBuilder.AddMarkupContent(44, "<h3 class=\"t-label\">Sound</h3>\n        ");
			renderTreeBuilder.OpenElement(45, "label");
			renderTreeBuilder.AddAttribute(46, "class", "set__row");
			renderTreeBuilder.OpenElement(47, "input");
			renderTreeBuilder.AddAttribute(48, "type", "checkbox");
			renderTreeBuilder.AddAttribute(49, "checked", sound);
			renderTreeBuilder.AddAttribute(50, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)SoundChanged));
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(51, "\n            ");
			renderTreeBuilder.AddMarkupContent(52, "<span class=\"set__name\">Sound effects</span>");
			renderTreeBuilder.CloseElement();
			if (sound)
			{
				renderTreeBuilder.OpenElement(53, "div");
				renderTreeBuilder.AddAttribute(54, "class", "set__row set__row--sub");
				renderTreeBuilder.AddMarkupContent(55, "<span class=\"set__name\">Volume</span>\n                ");
				renderTreeBuilder.OpenElement(56, "input");
				renderTreeBuilder.AddAttribute(57, "class", "set__range");
				renderTreeBuilder.AddAttribute(58, "type", "range");
				renderTreeBuilder.AddAttribute(59, "min", "0");
				renderTreeBuilder.AddAttribute(60, "max", "100");
				renderTreeBuilder.AddAttribute(61, "value", volume);
				renderTreeBuilder.AddAttribute(62, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)VolumeChanged));
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(63, "\n                ");
				renderTreeBuilder.OpenElement(64, "span");
				renderTreeBuilder.AddAttribute(65, "class", "t-num t-num--sm");
				renderTreeBuilder.AddContent(66, volume);
				renderTreeBuilder.AddMarkupContent(67, "<span class=\"t-num__of\">%</span>");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(68, "\n                ");
				renderTreeBuilder.OpenComponent<Button>(69);
				renderTreeBuilder.AddComponentParameter(70, "Size", "sm");
				renderTreeBuilder.AddComponentParameter(71, "Weight", "quiet");
				renderTreeBuilder.AddComponentParameter(72, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Test)));
				renderTreeBuilder.AddAttribute(73, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(74, "Test");
				}));
				renderTreeBuilder.CloseComponent();
				renderTreeBuilder.CloseElement();
			}
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(75, "\n\n    ");
			renderTreeBuilder.OpenElement(76, "section");
			renderTreeBuilder.AddAttribute(77, "class", "set__group");
			renderTreeBuilder.AddMarkupContent(78, "<h3 class=\"t-label\">Motion</h3>\n        ");
			renderTreeBuilder.OpenElement(79, "label");
			renderTreeBuilder.AddAttribute(80, "class", "set__row");
			renderTreeBuilder.OpenElement(81, "input");
			renderTreeBuilder.AddAttribute(82, "type", "checkbox");
			renderTreeBuilder.AddAttribute(83, "checked", animations);
			renderTreeBuilder.AddAttribute(84, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)AnimationsChanged));
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(85, "\n            ");
			renderTreeBuilder.AddMarkupContent(86, "<span class=\"set__name\">\n                Animation\n                <span class=\"t-tiny t-ink-3\">\n                    Everything still updates, it just doesn't move.\n                </span></span>");
			renderTreeBuilder.CloseElement();
			if (systemReduced)
			{
				renderTreeBuilder.AddMarkupContent(87, "<p class=\"t-tiny t-ink-3\">\n                Your system is set to reduce motion, so this is already off.\n            </p>");
			}
			renderTreeBuilder.OpenElement(88, "div");
			renderTreeBuilder.AddAttribute(89, "class", "set__row set__row--sub");
			renderTreeBuilder.AddAttribute(90, "style", "padding-left:0");
			renderTreeBuilder.AddMarkupContent(91, "<span class=\"set__name\">\n                Villain phase pace\n                <span class=\"t-tiny t-ink-3\">\n                    Cards are turned over and damage and threat are placed one at a time.\n                    Instant shows the result straight away. Tap the board to skip.\n                </span></span>\n            ");
			renderTreeBuilder.OpenElement(92, "select");
			renderTreeBuilder.AddAttribute(93, "class", "field__input");
			renderTreeBuilder.AddAttribute(94, "style", "max-width:9rem");
			renderTreeBuilder.AddAttribute(95, "value", beatPace);
			renderTreeBuilder.AddAttribute(96, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)BeatPaceChanged));
			renderTreeBuilder.OpenElement(97, "option");
			renderTreeBuilder.AddAttribute(98, "value", "slow");
			renderTreeBuilder.AddContent(99, "Slow");
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(100, "\n                ");
			renderTreeBuilder.OpenElement(101, "option");
			renderTreeBuilder.AddAttribute(102, "value", "normal");
			renderTreeBuilder.AddContent(103, "Normal");
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(104, "\n                ");
			renderTreeBuilder.OpenElement(105, "option");
			renderTreeBuilder.AddAttribute(106, "value", "fast");
			renderTreeBuilder.AddContent(107, "Fast");
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(108, "\n                ");
			renderTreeBuilder.OpenElement(109, "option");
			renderTreeBuilder.AddAttribute(110, "value", "instant");
			renderTreeBuilder.AddContent(111, "Instant");
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(112, "\n\n    ");
			renderTreeBuilder.OpenElement(113, "section");
			renderTreeBuilder.AddAttribute(114, "class", "set__group");
			renderTreeBuilder.AddMarkupContent(115, "<h3 class=\"t-label\">Remembered answers</h3>");
			if (Prefs.All.Count == 0)
			{
				renderTreeBuilder.AddMarkupContent(116, "<p class=\"t-tiny t-ink-3\">\n                None yet. When a response window offers a free ability, \"Next time: Always\" or\n                \"Never\" remembers it here, and you can change it back.\n            </p>");
			}
			else
			{
				renderTreeBuilder.OpenElement(117, "details");
				renderTreeBuilder.AddAttribute(118, "class", "set__more");
				renderTreeBuilder.OpenElement(119, "summary");
				renderTreeBuilder.AddAttribute(120, "class", "t-small");
				renderTreeBuilder.AddContent(121, Prefs.All.Count);
				renderTreeBuilder.AddContent(122, " ");
				renderTreeBuilder.AddContent(123, (Prefs.All.Count == 1) ? "card" : "cards");
				renderTreeBuilder.AddMarkupContent(124, " set to Always or Never\n                ");
				renderTreeBuilder.CloseElement();
				foreach (KeyValuePair<string, string> item in Prefs.All.OrderBy((KeyValuePair<string, string> k) => k.Key))
				{
					string key = item.Key;
					int num = key.IndexOf('|');
					string textContent = ((num > 0) ? key.Substring(0, num) : key);
					string text;
					if (num <= 0)
					{
						text = "";
					}
					else
					{
						string text2 = key;
						int num2 = num + 1;
						text = Regex.Replace(text2.Substring(num2, text2.Length - num2), "<[^>]+>", "");
					}
					string textContent2 = text;
					renderTreeBuilder.OpenElement(125, "div");
					renderTreeBuilder.AddAttribute(126, "class", "set__row set__row--sub");
					renderTreeBuilder.AddAttribute(127, "style", "padding-left:0");
					renderTreeBuilder.OpenElement(128, "span");
					renderTreeBuilder.AddAttribute(129, "class", "set__name");
					renderTreeBuilder.AddContent(130, textContent);
					renderTreeBuilder.AddMarkupContent(131, "\n                            ");
					renderTreeBuilder.OpenElement(132, "span");
					renderTreeBuilder.AddAttribute(133, "class", "t-tiny t-ink-3");
					renderTreeBuilder.AddContent(134, textContent2);
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.AddMarkupContent(135, "\n                        ");
					renderTreeBuilder.OpenElement(136, "select");
					renderTreeBuilder.AddAttribute(137, "class", "field__input");
					renderTreeBuilder.AddAttribute(138, "style", "max-width:9rem");
					renderTreeBuilder.AddAttribute(139, "value", item.Value);
					renderTreeBuilder.AddAttribute(140, "onchange", EventCallback.Factory.Create(this, (ChangeEventArgs e) => PrefChanged(key, e)));
					renderTreeBuilder.OpenElement(141, "option");
					renderTreeBuilder.AddAttribute(142, "value", "always");
					renderTreeBuilder.AddContent(143, "Always use");
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.AddMarkupContent(144, "\n                            ");
					renderTreeBuilder.OpenElement(145, "option");
					renderTreeBuilder.AddAttribute(146, "value", "never");
					renderTreeBuilder.AddContent(147, "Never ask");
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.AddMarkupContent(148, "\n                            ");
					renderTreeBuilder.OpenElement(149, "option");
					renderTreeBuilder.AddAttribute(150, "value", "ask");
					renderTreeBuilder.AddContent(151, "Ask (forget)");
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.CloseElement();
					renderTreeBuilder.CloseElement();
				}
				renderTreeBuilder.CloseElement();
			}
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(152, "\n\n    ");
			renderTreeBuilder.OpenElement(153, "section");
			renderTreeBuilder.AddAttribute(154, "class", "set__group");
			renderTreeBuilder.AddMarkupContent(155, "<h3 class=\"t-label\">The board</h3>\n        ");
			renderTreeBuilder.OpenElement(156, "label");
			renderTreeBuilder.AddAttribute(157, "class", "set__row");
			renderTreeBuilder.OpenElement(158, "input");
			renderTreeBuilder.AddAttribute(159, "type", "checkbox");
			renderTreeBuilder.AddAttribute(160, "checked", handOverlays);
			renderTreeBuilder.AddAttribute(161, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)HandOverlaysChanged));
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(162, "\n            ");
			renderTreeBuilder.AddMarkupContent(163, "<span class=\"set__name\">\n                Cost and resource overlays on your hand\n            </span>");
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(164, "\n        ");
			renderTreeBuilder.OpenElement(165, "label");
			renderTreeBuilder.AddAttribute(166, "class", "set__row");
			renderTreeBuilder.OpenElement(167, "input");
			renderTreeBuilder.AddAttribute(168, "type", "checkbox");
			renderTreeBuilder.AddAttribute(169, "checked", autoResolve);
			renderTreeBuilder.AddAttribute(170, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)AutoResolveChanged));
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(171, "\n            ");
			renderTreeBuilder.AddMarkupContent(172, "<span class=\"set__name\">\n                Resolve encounter cards automatically\n                <span class=\"t-tiny t-ink-3\">\n                    Skips the reveal when there's nothing to decide.\n                </span></span>");
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(173, "\n        ");
			renderTreeBuilder.OpenElement(174, "label");
			renderTreeBuilder.AddAttribute(175, "class", "set__row");
			renderTreeBuilder.OpenElement(176, "input");
			renderTreeBuilder.AddAttribute(177, "type", "checkbox");
			renderTreeBuilder.AddAttribute(178, "checked", askGameEnd);
			renderTreeBuilder.AddAttribute(179, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)AskGameEndChanged));
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(180, "\n            ");
			renderTreeBuilder.AddMarkupContent(181, "<span class=\"set__name\">\n                Ask before a move ends the game\n                <span class=\"t-tiny t-ink-3\">\n                    When your move defeats the villain or your hero and undo can still take it\n                    back, you get the choice to take it back or end the game.\n                </span></span>");
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(182, "\n        ");
			renderTreeBuilder.OpenElement(183, "label");
			renderTreeBuilder.AddAttribute(184, "class", "set__row");
			renderTreeBuilder.OpenElement(185, "input");
			renderTreeBuilder.AddAttribute(186, "type", "checkbox");
			renderTreeBuilder.AddAttribute(187, "checked", hoverPreview);
			renderTreeBuilder.AddAttribute(188, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)HoverPreviewChanged));
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(189, "\n            ");
			renderTreeBuilder.AddMarkupContent(190, "<span class=\"set__name\">\n                Enlarge a card when you point at it\n                <span class=\"t-tiny t-ink-3\">\n                    Any card, any time: hold it to see it big, or right-click it\n                    for its other side. That works whether this is on or off.\n                    Hold <kbd class=\"kbd\">Alt</kbd> to see the whole board.\n                </span></span>");
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(191, "\n        ");
			renderTreeBuilder.OpenElement(192, "div");
			renderTreeBuilder.AddAttribute(193, "class", "set__row set__row--sub");
			renderTreeBuilder.AddAttribute(194, "style", "padding-left:0");
			renderTreeBuilder.AddMarkupContent(195, "<span class=\"set__name\">\n                Theme\n                <span class=\"t-tiny t-ink-3\">\n                    Light is the same board on paper instead of felt, for anyone who finds\n                    the dark one hard to read.\n                </span></span>\n            ");
			renderTreeBuilder.OpenElement(196, "select");
			renderTreeBuilder.AddAttribute(197, "class", "field__input");
			renderTreeBuilder.AddAttribute(198, "style", "max-width:9rem");
			renderTreeBuilder.AddAttribute(199, "value", theme);
			renderTreeBuilder.AddAttribute(200, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)ThemeChanged));
			renderTreeBuilder.OpenElement(201, "option");
			renderTreeBuilder.AddAttribute(202, "value", "dark");
			renderTreeBuilder.AddContent(203, "Dark");
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(204, "\n                ");
			renderTreeBuilder.OpenElement(205, "option");
			renderTreeBuilder.AddAttribute(206, "value", "light");
			renderTreeBuilder.AddContent(207, "Light");
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.CloseElement();
			if (ShowFollowActive)
			{
				renderTreeBuilder.OpenElement(208, "label");
				renderTreeBuilder.AddAttribute(209, "class", "set__row");
				renderTreeBuilder.OpenElement(210, "input");
				renderTreeBuilder.AddAttribute(211, "type", "checkbox");
				renderTreeBuilder.AddAttribute(212, "checked", followActive);
				renderTreeBuilder.AddAttribute(213, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)FollowActiveToggled));
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(214, "\n                ");
				renderTreeBuilder.AddMarkupContent(215, "<span class=\"set__name\">\n                    Follow the active player's board\n                    <span class=\"t-tiny t-ink-3\">\n                        When the turn passes, the board shows the player taking it. It comes back\n                        to yours on your turn, or when something is yours to answer.\n                    </span></span>");
				renderTreeBuilder.CloseElement();
			}
			renderTreeBuilder.OpenElement(216, "label");
			renderTreeBuilder.AddAttribute(217, "class", "set__row");
			renderTreeBuilder.OpenElement(218, "input");
			renderTreeBuilder.AddAttribute(219, "type", "checkbox");
			renderTreeBuilder.AddAttribute(220, "checked", tableNotices);
			renderTreeBuilder.AddAttribute(221, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)TableNoticesChanged));
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(222, "\n            ");
			renderTreeBuilder.AddMarkupContent(223, "<span class=\"set__name\">\n                Show open online tables\n                <span class=\"t-tiny t-ink-3\">\n                    When someone posts a table looking for players, a card offers you a seat:\n                    in a game you are playing alone, only on your turn with nothing waiting.\n                </span></span>");
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(224, "\n        ");
			renderTreeBuilder.OpenElement(225, "label");
			renderTreeBuilder.AddAttribute(226, "class", "set__row");
			renderTreeBuilder.OpenElement(227, "input");
			renderTreeBuilder.AddAttribute(228, "type", "checkbox");
			renderTreeBuilder.AddAttribute(229, "checked", plainBoard);
			renderTreeBuilder.AddAttribute(230, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)PlainBoardChanged));
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(231, "\n            ");
			renderTreeBuilder.AddMarkupContent(232, "<span class=\"set__name\">\n                Plain board\n                <span class=\"t-tiny t-ink-3\">\n                    One flat colour under the cards instead of the felt.\n                </span></span>");
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(233, "\n        ");
			renderTreeBuilder.OpenElement(234, "div");
			renderTreeBuilder.AddAttribute(235, "class", "set__row set__row--sub");
			renderTreeBuilder.AddAttribute(236, "style", "padding-left:0");
			renderTreeBuilder.AddMarkupContent(237, "<span class=\"set__name\">\n                Card size\n                <span class=\"t-tiny t-ink-3\">\n                    Large grows every card and scrolls sooner on a short screen. Compact\n                    fits a 1080p screen at 100% zoom.\n                </span></span>\n            ");
			renderTreeBuilder.OpenElement(238, "select");
			renderTreeBuilder.AddAttribute(239, "class", "field__input");
			renderTreeBuilder.AddAttribute(240, "style", "max-width:9rem");
			renderTreeBuilder.AddAttribute(241, "value", cardSize);
			renderTreeBuilder.AddAttribute(242, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)CardSizeChanged));
			renderTreeBuilder.OpenElement(243, "option");
			renderTreeBuilder.AddAttribute(244, "value", "compact");
			renderTreeBuilder.AddContent(245, "Compact");
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(246, "\n                ");
			renderTreeBuilder.OpenElement(247, "option");
			renderTreeBuilder.AddAttribute(248, "value", "standard");
			renderTreeBuilder.AddContent(249, "Standard");
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(250, "\n                ");
			renderTreeBuilder.OpenElement(251, "option");
			renderTreeBuilder.AddAttribute(252, "value", "large");
			renderTreeBuilder.AddContent(253, "Large");
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(254, "\n        ");
			renderTreeBuilder.OpenElement(255, "div");
			renderTreeBuilder.AddAttribute(256, "class", "set__row set__row--sub");
			renderTreeBuilder.AddAttribute(257, "style", "padding-left:0");
			renderTreeBuilder.AddMarkupContent(258, "<span class=\"set__name\">\n                Card language\n                <span class=\"t-tiny t-ink-3\">\n                    Official cards in Italian, from the community scans DragnCards uses. A card\n                    without an Italian scan stays in English.\n                </span></span>\n            ");
			renderTreeBuilder.OpenElement(259, "select");
			renderTreeBuilder.AddAttribute(260, "class", "field__input");
			renderTreeBuilder.AddAttribute(261, "style", "max-width:9rem");
			renderTreeBuilder.AddAttribute(262, "value", cardLanguage);
			renderTreeBuilder.AddAttribute(263, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)CardLanguageChanged));
			renderTreeBuilder.OpenElement(264, "option");
			renderTreeBuilder.AddAttribute(265, "value", "en");
			renderTreeBuilder.AddContent(266, "English");
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(267, "\n                ");
			renderTreeBuilder.OpenElement(268, "option");
			renderTreeBuilder.AddAttribute(269, "value", "it");
			renderTreeBuilder.AddContent(270, "Italiano");
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.CloseElement();
			if (IsAdmin && OnSimulateTurn.HasDelegate)
			{
				renderTreeBuilder.OpenElement(271, "div");
				renderTreeBuilder.AddAttribute(272, "class", "set__row set__row--sub");
				renderTreeBuilder.AddAttribute(273, "style", "padding-left:0");
				renderTreeBuilder.AddMarkupContent(274, "<span class=\"set__name\">\n                    Simulate this turn (admin)\n                    <span class=\"t-tiny t-ink-3\">\n                        The AI plays this turn on a copy of the game and shows the result to apply\n                        or discard. Solo: the whole round. At a table: the acting hero's player\n                        phase, stopping before End turn. Can take up to a minute.\n                    </span></span>\n                ");
				renderTreeBuilder.OpenComponent<Button>(275);
				renderTreeBuilder.AddComponentParameter(276, "Weight", "quiet");
				renderTreeBuilder.AddComponentParameter(277, "Disabled", RuntimeHelpers.TypeCheck(IsSimulating));
				renderTreeBuilder.AddComponentParameter(278, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)SimulateClicked)));
				renderTreeBuilder.AddAttribute(279, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
				{
					renderTreeBuilder2.AddContent(280, IsSimulating ? "Simulating…" : "Simulate");
				}));
				renderTreeBuilder.CloseComponent();
				renderTreeBuilder.CloseElement();
			}
			renderTreeBuilder.OpenElement(281, "div");
			renderTreeBuilder.AddAttribute(282, "class", "set__row set__row--sub");
			renderTreeBuilder.AddAttribute(283, "style", "padding-left:0");
			renderTreeBuilder.AddMarkupContent(284, "<span class=\"set__name\">\n                Table\n                <span class=\"t-tiny t-ink-3\">\n                    Arena puts the villain centre stage over its own art, with the schemes and\n                    minions in its room and the log as a drawer. Wide screens only; smaller\n                    screens keep the classic board.\n                </span></span>\n            ");
			renderTreeBuilder.OpenElement(285, "select");
			renderTreeBuilder.AddAttribute(286, "class", "field__input");
			renderTreeBuilder.AddAttribute(287, "style", "max-width:9rem");
			renderTreeBuilder.AddAttribute(288, "value", BoardTheme);
			renderTreeBuilder.AddAttribute(289, "onchange", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)BoardThemePicked));
			renderTreeBuilder.OpenElement(290, "option");
			renderTreeBuilder.AddAttribute(291, "value", "classic");
			renderTreeBuilder.AddContent(292, "Classic");
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(293, "\n                ");
			renderTreeBuilder.OpenElement(294, "option");
			renderTreeBuilder.AddAttribute(295, "value", "arena");
			renderTreeBuilder.AddContent(296, "Arena");
			renderTreeBuilder.CloseElement();
			if (IsAdmin)
			{
				renderTreeBuilder.OpenElement(297, "option");
				renderTreeBuilder.AddAttribute(298, "value", "spotlight");
				renderTreeBuilder.AddContent(299, "Spotlight (admin)");
				renderTreeBuilder.CloseElement();
			}
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(300, "\n\n    ");
			renderTreeBuilder.OpenElement(301, "section");
			renderTreeBuilder.AddAttribute(302, "class", "set__group");
			renderTreeBuilder.AddMarkupContent(303, "<h3 class=\"t-label\">Marks on the cards</h3>\n        ");
			renderTreeBuilder.AddMarkupContent(304, "<div class=\"set__key\"><span class=\"set__key-mark\"><span class=\"zone__dot zone__dot--n\">2</span></span>\n            <span class=\"t-small t-ink-2\">You can use this card now. The number is how many things it can do, such as attack, thwart or use its ability. A dot with no number means 1. Click the card to use it.</span></div>");
			(string, string)[] keyStatuses = KeyStatuses;
			for (int num2 = 0; num2 < keyStatuses.Length; num2++)
			{
				var (text3, textContent3) = keyStatuses[num2];
				renderTreeBuilder.OpenElement(305, "div");
				renderTreeBuilder.AddAttribute(306, "class", "set__key");
				renderTreeBuilder.OpenElement(307, "span");
				renderTreeBuilder.AddAttribute(308, "class", "set__key-mark");
				renderTreeBuilder.OpenComponent<StatusMarker>(309);
				renderTreeBuilder.AddComponentParameter(310, "Type", RuntimeHelpers.TypeCheck(text3));
				renderTreeBuilder.CloseComponent();
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(311, "\n                ");
				renderTreeBuilder.OpenElement(312, "span");
				renderTreeBuilder.AddAttribute(313, "class", "t-small t-ink-2");
				renderTreeBuilder.OpenElement(314, "b");
				renderTreeBuilder.AddContent(315, textContent3);
				renderTreeBuilder.AddContent(316, ".");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddContent(317, " ");
				renderTreeBuilder.AddContent(318, StatusMarker.Explain(text3, 0));
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
			}
			renderTreeBuilder.OpenElement(319, "div");
			renderTreeBuilder.AddAttribute(320, "class", "set__key");
			renderTreeBuilder.OpenElement(321, "span");
			renderTreeBuilder.AddAttribute(322, "class", "set__key-mark");
			renderTreeBuilder.OpenComponent<StatusMarker>(323);
			renderTreeBuilder.AddComponentParameter(324, "Type", "stunned");
			renderTreeBuilder.AddComponentParameter(325, "Active", RuntimeHelpers.TypeCheck(value: false));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(326, "\n            ");
			renderTreeBuilder.AddMarkupContent(327, "<span class=\"t-small t-ink-2\">A faded stun or confuse is on a steady character and isn't in effect yet.</span>");
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(328, "\n        ");
			renderTreeBuilder.AddMarkupContent(329, "<p class=\"t-tiny t-ink-3\">On a computer, hover a mark to see what it means, or right-click a card to see everything on it.</p>");
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(330, "\n\n    ");
			renderTreeBuilder.OpenElement(331, "section");
			renderTreeBuilder.AddAttribute(332, "class", "set__group");
			renderTreeBuilder.AddMarkupContent(333, "<h3 class=\"t-label\">This design</h3>\n        ");
			renderTreeBuilder.AddMarkupContent(334, "<p class=\"t-small t-ink-2\">\n            The old design is still here if the new one is getting in your way.\n            Switching keeps this game, and you can come back whenever.\n        </p>\n        ");
			renderTreeBuilder.OpenElement(335, "div");
			renderTreeBuilder.AddAttribute(336, "class", "set__foot");
			renderTreeBuilder.OpenComponent<Button>(337);
			renderTreeBuilder.AddComponentParameter(338, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)BackToOld)));
			renderTreeBuilder.AddAttribute(339, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
			{
				renderTreeBuilder2.AddContent(340, "Use the old design");
			}));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.AddMarkupContent(341, "\n\n    ");
			renderTreeBuilder.OpenElement(342, "div");
			renderTreeBuilder.AddAttribute(343, "class", "set__foot");
			renderTreeBuilder.OpenComponent<Button>(344);
			renderTreeBuilder.AddComponentParameter(345, "Weight", "quiet");
			renderTreeBuilder.AddComponentParameter(346, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Reset)));
			renderTreeBuilder.AddAttribute(347, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
			{
				renderTreeBuilder2.AddContent(348, "Reset to defaults");
			}));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.CloseElement();
		}));
		__builder.CloseComponent();
	}

	private async Task WaitToggled(ChangeEventArgs e)
	{
		if (!string.IsNullOrEmpty(GameId))
		{
			object value = e.Value;
			bool flag = default;
			int num;
			if (value is bool)
			{
				flag = (bool)value;
				num = 1;
			}
			else
			{
				num = 0;
			}
			bool flag2 = (byte)((uint)num & (flag ? 1u : 0u)) != 0;
			_waitOverride = flag2;
			_savingWait = true;
			_waitFailed = !(await GameApi.SetWaitForAbsentAsync(GameId, flag2));
			if (_waitFailed)
			{
				_waitOverride = null;
			}
			_savingWait = false;
		}
	}

	protected override void OnParametersSet()
	{
		if (_waitOverride == WaitForAbsent)
		{
			_waitOverride = null;
		}
	}

	private async Task FollowActiveToggled(ChangeEventArgs e)
	{
		GameSettings gameSettings = this;
		object value = e.Value;
		bool flag = default;
		int num;
		if (value is bool)
		{
			flag = (bool)value;
			num = 1;
		}
		else
		{
			num = 0;
		}
		gameSettings.followActive = (byte)((uint)num & (flag ? 1u : 0u)) != 0;
		await Save("mc.followActive", followActive ? "true" : "false");
		await FollowActiveChanged.InvokeAsync(followActive);
	}

	private async Task SimulateClicked()
	{
		await OnClose.InvokeAsync();
		await OnSimulateTurn.InvokeAsync();
	}

	private async Task BoardThemePicked(ChangeEventArgs e)
	{
		string text = e.Value?.ToString();
		if (text == "spotlight" && IsAdmin)
		{
			await Save("mc-board-theme", "spotlight");
			await BoardThemeChanged.InvokeAsync("spotlight");
			return;
		}
		string theme = ((text == "arena") ? "arena" : "classic");
		await Save("mc-board-theme", "");
		await Save("mc-arena", (theme == "arena") ? "on" : "off");
		await BoardThemeChanged.InvokeAsync(theme);
	}

	private async Task Leave()
	{
		await OnClose.InvokeAsync();
		Nav.NavigateTo("/");
	}

	private async Task Concede()
	{
		if (!_concedeArmed)
		{
			_concedeArmed = true;
			return;
		}
		_concedeArmed = false;
		if (!string.IsNullOrEmpty(GameId))
		{
			await GameApi.ConcedeAsync(GameId);
			await OnClose.InvokeAsync();
		}
	}

	private async Task AskGameEndChanged(ChangeEventArgs e)
	{
		GameSettings gameSettings = this;
		object value = e.Value;
		bool flag = default;
		int num;
		if (value is bool)
		{
			flag = (bool)value;
			num = 1;
		}
		else
		{
			num = 0;
		}
		gameSettings.askGameEnd = (byte)((uint)num & (flag ? 1u : 0u)) != 0;
		await Save("askBeforeGameEnd", askGameEnd ? "true" : "false");
	}

	private async Task TableNoticesChanged(ChangeEventArgs e)
	{
		GameSettings gameSettings = this;
		object value = e.Value;
		bool flag = default;
		int num;
		if (value is bool)
		{
			flag = (bool)value;
			num = 1;
		}
		else
		{
			num = 0;
		}
		gameSettings.tableNotices = (byte)((uint)num & (flag ? 1u : 0u)) != 0;
		await Save("mc-table-notices", tableNotices ? "on" : "off");
		OpenTableNotice.NotifySettingChanged();
	}

	protected override async Task OnInitializedAsync()
	{
		sound = await Flag("soundEnabled", fallback: true);
		if (float.TryParse(await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "soundVolume" }), out var result))
		{
			volume = (int)Math.Round(result * 100f);
		}
		animations = await Flag("animationsEnabled", fallback: true);
		handOverlays = await Flag("handOverlaysEnabled", fallback: true);
		autoResolve = await Flag("autoResolveEncounterCards", fallback: false);
		askGameEnd = await Flag("askBeforeGameEnd", fallback: true);
		hoverPreview = await Flag("hoverPreviewEnabled", fallback: true);
		try
		{
			tableNotices = await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "mc-table-notices" }) != "off";
		}
		catch
		{
		}
		followActive = await Flag("mc.followActive", fallback: false);
		await ApplyHoverPreview();
		theme = await ThemeInterop.GetAsync(JS);
		try
		{
			plainBoard = await JSRuntimeExtensions.InvokeAsync<string>(JS, "mcMat.get", Array.Empty<object>()) == "plain";
		}
		catch
		{
		}
		try
		{
			cardSize = (await JSRuntimeExtensions.InvokeAsync<string>(JS, "mcCards.get", Array.Empty<object>())) ?? "standard";
		}
		catch
		{
		}
		try
		{
			beatPace = (await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { "mc-beat-pace" })) ?? "normal";
		}
		catch
		{
		}
		try
		{
			cardLanguage = (await JSRuntimeExtensions.InvokeAsync<string>(JS, "mcCardLang.get", Array.Empty<object>())) ?? "en";
		}
		catch
		{
		}
		try
		{
			systemReduced = await JSRuntimeExtensions.InvokeAsync<bool>(JS, "eval", new object[1] { "window.matchMedia('(prefers-reduced-motion: reduce)').matches" });
		}
		catch
		{
		}
	}

	private async Task<bool> Flag(string key, bool fallback)
	{
		try
		{
			string text = await JSRuntimeExtensions.InvokeAsync<string>(JS, "localStorage.getItem", new object[1] { key });
			return string.IsNullOrEmpty(text) ? fallback : (text == "true");
		}
		catch
		{
			return fallback;
		}
	}

	private Task Save(string key, string value)
	{
		return JS.InvokeVoidAsync("localStorage.setItem", key, value).AsTask();
	}

	private async Task SoundChanged(ChangeEventArgs e)
	{
		GameSettings gameSettings = this;
		object value = e.Value;
		bool flag = default;
		int num;
		if (value is bool)
		{
			flag = (bool)value;
			num = 1;
		}
		else
		{
			num = 0;
		}
		gameSettings.sound = (byte)((uint)num & (flag ? 1u : 0u)) != 0;
		SoundService.SoundEnabled = sound;
		await Save("soundEnabled", sound ? "true" : "false");
		if (sound)
		{
			await Test();
		}
	}

	private async Task VolumeChanged(ChangeEventArgs e)
	{
		if (int.TryParse(e.Value?.ToString(), out var result))
		{
			volume = Math.Clamp(result, 0, 100);
			SoundService.Volume = (float)volume / 100f;
			await Save("soundVolume", ((float)volume / 100f).ToString());
		}
	}

	private Task Test()
	{
		return SoundService.PlayCardSound();
	}

	private async Task AnimationsChanged(ChangeEventArgs e)
	{
		GameSettings gameSettings = this;
		object value = e.Value;
		bool flag = default;
		int num;
		if (value is bool)
		{
			flag = (bool)value;
			num = 1;
		}
		else
		{
			num = 0;
		}
		gameSettings.animations = (byte)((uint)num & (flag ? 1u : 0u)) != 0;
		await AnimationService.SetEnabled(animations);
		await Save("animationsEnabled", animations ? "true" : "false");
		try
		{
			await JS.InvokeVoidAsync("mcMotion.set", animations ? "on" : "off");
		}
		catch
		{
		}
	}

	private async Task HandOverlaysChanged(ChangeEventArgs e)
	{
		GameSettings gameSettings = this;
		object value = e.Value;
		bool flag = default;
		int num;
		if (value is bool)
		{
			flag = (bool)value;
			num = 1;
		}
		else
		{
			num = 0;
		}
		gameSettings.handOverlays = (byte)((uint)num & (flag ? 1u : 0u)) != 0;
		await Save("handOverlaysEnabled", handOverlays ? "true" : "false");
	}

	private Task PrefChanged(string key, ChangeEventArgs e)
	{
		return Prefs.SetAsync(key, e.Value?.ToString() ?? "ask");
	}

	private async Task BeatPaceChanged(ChangeEventArgs e)
	{
		beatPace = e.Value?.ToString() ?? "normal";
		try
		{
			await JS.InvokeVoidAsync("mcBeats.set", beatPace);
		}
		catch
		{
		}
	}

	private async Task CardSizeChanged(ChangeEventArgs e)
	{
		cardSize = e.Value?.ToString() ?? "standard";
		try
		{
			await JS.InvokeVoidAsync("mcCards.set", cardSize);
		}
		catch
		{
		}
	}

	private async Task CardLanguageChanged(ChangeEventArgs e)
	{
		cardLanguage = e.Value?.ToString() ?? "en";
		try
		{
			await JS.InvokeVoidAsync("mcCardLang.set", cardLanguage);
		}
		catch
		{
		}
	}

	private async Task ThemeChanged(ChangeEventArgs e)
	{
		theme = e.Value?.ToString() ?? "dark";
		await ThemeInterop.SetAsync(JS, theme);
	}

	private async Task PlainBoardChanged(ChangeEventArgs e)
	{
		GameSettings gameSettings = this;
		object value = e.Value;
		bool flag = default;
		int num;
		if (value is bool)
		{
			flag = (bool)value;
			num = 1;
		}
		else
		{
			num = 0;
		}
		gameSettings.plainBoard = (byte)((uint)num & (flag ? 1u : 0u)) != 0;
		try
		{
			await JS.InvokeVoidAsync("mcMat.set", plainBoard ? "plain" : "felt");
		}
		catch
		{
		}
	}

	private async Task HoverPreviewChanged(ChangeEventArgs e)
	{
		GameSettings gameSettings = this;
		object value = e.Value;
		bool flag = default;
		int num;
		if (value is bool)
		{
			flag = (bool)value;
			num = 1;
		}
		else
		{
			num = 0;
		}
		gameSettings.hoverPreview = (byte)((uint)num & (flag ? 1u : 0u)) != 0;
		await Save("hoverPreviewEnabled", hoverPreview ? "true" : "false");
		await ApplyHoverPreview();
	}

	private async Task ApplyHoverPreview()
	{
		try
		{
			await JS.InvokeVoidAsync("mcPeek.hoverPreview", hoverPreview);
		}
		catch
		{
		}
	}

	private async Task AutoResolveChanged(ChangeEventArgs e)
	{
		GameSettings gameSettings = this;
		object value = e.Value;
		bool flag = default;
		int num;
		if (value is bool)
		{
			flag = (bool)value;
			num = 1;
		}
		else
		{
			num = 0;
		}
		gameSettings.autoResolve = (byte)((uint)num & (flag ? 1u : 0u)) != 0;
		await Save("autoResolveEncounterCards", autoResolve ? "true" : "false");
		if (!string.IsNullOrEmpty(GameId))
		{
			try
			{
				await GameApi.SetAutoResolveEncountersAsync(GameId, autoResolve);
			}
			catch
			{
			}
		}
	}

	private Task BackToOld()
	{
		return Ui.SwitchToAsync("v1");
	}

	private async Task Reset()
	{
		sound = true;
		volume = 50;
		animations = true;
		handOverlays = true;
		autoResolve = false;
		hoverPreview = true;
		beatPace = "normal";
		askGameEnd = true;
		try
		{
			await JS.InvokeVoidAsync("mcBeats.set", "normal");
		}
		catch
		{
		}
		SoundService.SoundEnabled = true;
		SoundService.Volume = 0.5f;
		await AnimationService.SetEnabled(enabled: true);
		try
		{
			await JS.InvokeVoidAsync("mcMotion.set", "on");
		}
		catch
		{
		}
		await Save("soundEnabled", "true");
		await Save("soundVolume", "0.5");
		await Save("animationsEnabled", "true");
		await Save("handOverlaysEnabled", "true");
		await Save("autoResolveEncounterCards", "false");
		await Save("hoverPreviewEnabled", "true");
		await Save("askBeforeGameEnd", "true");
		if (followActive)
		{
			followActive = false;
			await Save("mc.followActive", "false");
			await FollowActiveChanged.InvokeAsync(arg: false);
		}
		await ApplyHoverPreview();
		if (!string.IsNullOrEmpty(GameId))
		{
			try
			{
				await GameApi.SetAutoResolveEncountersAsync(GameId, enabled: false);
			}
			catch
			{
			}
		}
	}
}
