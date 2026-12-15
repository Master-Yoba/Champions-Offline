using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.Game.V2;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Contracts;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Game;

public class ReplayViewer : ComponentBase, IDisposable
{
	private class FeedbackNoteDto
	{
		public Guid Id { get; set; }

		public int? FrameIndex { get; set; }

		public int TurnNumber { get; set; }

		public string Category { get; set; } = "";

		public string Text { get; set; } = "";

		public DateTime CreatedAt { get; set; }

		public string Status { get; set; } = "";

		public bool IsMine { get; set; }

		public bool CanWithdraw
		{
			get
			{
				if (IsMine)
				{
					if (!(Status == "New"))
					{
						return Status == "Seen";
					}
					return true;
				}
				return false;
			}
		}
	}

	private class TurnMarker
	{
		public int TurnNumber { get; set; }

		public int FrameIndex { get; set; }

		public double Position { get; set; }

		public bool IsVillainPhase { get; set; }
	}

	private class EventMarker
	{
		public string Type { get; set; } = "";

		public string Description { get; set; } = "";

		public int FrameIndex { get; set; }

		public double Position { get; set; }
	}

	private ElementReference viewerElement;

	private List<ReplayMetadata> RecentReplays = new List<ReplayMetadata>();

	private double _playbackSpeed = 1.0;

	private bool IsMinimized;

	private bool ShowKeyboardHint = true;

	private List<FeedbackNoteDto> FeedbackNotes = new List<FeedbackNoteDto>();

	private string? _feedbackLoadedForGameId;

	private bool _withdrawingNote;

	[Parameter]
	public EventCallback OnClose { get; set; }

	[Inject]
	private UiVersionService Ui { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	[Inject]
	private IJSRuntime JSRuntime { get; set; }

	[Inject]
	private IToastService ToastService { get; set; }

	[Inject]
	private ReplayService ReplayService { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (Ui.IsV2)
		{
			if (ReplayService.HasReplay)
			{
				__builder.OpenElement(0, "div");
				__builder.AddAttribute(1, "class", "rv");
				__builder.AddAttribute(2, "onkeydown", EventCallback.Factory.Create((object)this, (Func<KeyboardEventArgs, Task>)HandleKeyDown));
				__builder.AddAttribute(3, "tabindex", "0");
				__builder.AddElementReferenceCapture(4, (ElementReference __value) =>
				{
					viewerElement = __value;
				});
				if (ReplayService.CurrentFrame != null)
				{
					__builder.OpenElement(5, "div");
					__builder.AddAttribute(6, "class", "rv__board");
					__builder.OpenComponent<BoardV2>(7);
					__builder.AddComponentParameter(8, "GameState", RuntimeHelpers.TypeCheck(ReplayService.CurrentFrame));
					__builder.AddComponentParameter(9, "MyPlayerId", RuntimeHelpers.TypeCheck(GetCurrentPlayerId()));
					__builder.AddComponentParameter(10, "IsSpectator", RuntimeHelpers.TypeCheck(value: true));
					__builder.AddComponentParameter(11, "IsReplay", RuntimeHelpers.TypeCheck(value: true));
					__builder.AddComponentParameter(12, "GameId", "");
					__builder.CloseComponent();
					__builder.CloseElement();
				}
				DisplayEvent currentDisplayEvent = GetCurrentDisplayEvent();
				if (currentDisplayEvent != null)
				{
					__builder.OpenElement(13, "div");
					__builder.AddAttribute(14, "class", "rv__event " + (currentDisplayEvent.IsMajor ? "is-major" : ""));
					__builder.OpenElement(15, "span");
					__builder.AddAttribute(16, "class", "rv__eventtext");
					__builder.AddContent(17, currentDisplayEvent.Text);
					__builder.CloseElement();
					if (!string.IsNullOrEmpty(currentDisplayEvent.Detail))
					{
						__builder.OpenElement(18, "span");
						__builder.AddAttribute(19, "class", "rv__eventdetail");
						__builder.AddContent(20, currentDisplayEvent.Detail);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				foreach (FeedbackNoteDto item in NotesAtCurrentFrame())
				{
					__builder.OpenElement(21, "div");
					__builder.AddAttribute(22, "class", "rv__note");
					__builder.AddAttribute(23, "title", $"Filed turn {item.TurnNumber}");
					__builder.OpenComponent<Glyph>(24);
					__builder.AddComponentParameter(25, "Name", "flag");
					__builder.AddComponentParameter(26, "Size", RuntimeHelpers.TypeCheck(13));
					__builder.CloseComponent();
					__builder.AddMarkupContent(27, "\n          ");
					__builder.OpenElement(28, "b");
					__builder.AddContent(29, item.Category);
					__builder.CloseElement();
					__builder.AddMarkupContent(30, "\n          ");
					__builder.OpenElement(31, "span");
					__builder.AddContent(32, item.Text);
					__builder.CloseElement();
					if (item.CanWithdraw)
					{
						FeedbackNoteDto withdrawing = item;
						__builder.OpenComponent<Button>(33);
						__builder.AddComponentParameter(34, "Size", "sm");
						__builder.AddComponentParameter(35, "Weight", "quiet");
						__builder.AddComponentParameter(36, "Disabled", RuntimeHelpers.TypeCheck(_withdrawingNote));
						__builder.AddComponentParameter(37, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => WithdrawNote(withdrawing))));
						__builder.AddAttribute(38, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
						{
							renderTreeBuilder.AddContent(39, "Withdraw report");
						}));
						__builder.CloseComponent();
					}
					__builder.CloseElement();
				}
				__builder.OpenElement(40, "div");
				__builder.AddAttribute(41, "class", "rv__deck " + (IsMinimized ? "is-min" : ""));
				__builder.OpenElement(42, "button");
				__builder.AddAttribute(43, "type", "button");
				__builder.AddAttribute(44, "class", "rv__fold");
				__builder.AddAttribute(45, "title", IsMinimized ? "Show the controls" : "Hide the controls");
				__builder.AddAttribute(46, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ToggleMinimize));
				__builder.OpenComponent<Glyph>(47);
				__builder.AddComponentParameter(48, "Name", "chevron-down");
				__builder.AddComponentParameter(49, "Size", RuntimeHelpers.TypeCheck(16));
				__builder.AddComponentParameter(50, "Class", RuntimeHelpers.TypeCheck(IsMinimized ? "rv__foldicon" : null));
				__builder.CloseComponent();
				__builder.CloseElement();
				if (!IsMinimized)
				{
					__builder.OpenElement(51, "div");
					__builder.AddAttribute(52, "class", "rv__where");
					__builder.AddMarkupContent(53, "<span class=\"t-label\">Turn</span>\n            ");
					__builder.OpenElement(54, "span");
					__builder.AddAttribute(55, "class", "t-num t-num--md");
					__builder.AddContent(56, GetCurrentTurn());
					__builder.CloseElement();
					__builder.AddMarkupContent(57, "\n            ");
					__builder.OpenElement(58, "span");
					__builder.AddAttribute(59, "class", "t-small t-ink-3");
					__builder.AddContent(60, ReplayService.CurrentFrameIndex + 1);
					__builder.AddContent(61, " of ");
					__builder.AddContent(62, ReplayService.TotalFrames);
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.OpenElement(63, "div");
					__builder.AddAttribute(64, "class", "rv__track");
					__builder.OpenElement(65, "div");
					__builder.AddAttribute(66, "class", "rv__rail");
					__builder.OpenElement(67, "div");
					__builder.AddAttribute(68, "class", "rv__fill");
					__builder.AddAttribute(69, "style", $"width:{GetProgressPercent()}%");
					__builder.CloseElement();
					foreach (TurnMarker turnMarker in GetTurnMarkers())
					{
						int frame = turnMarker.FrameIndex;
						__builder.OpenElement(70, "button");
						__builder.AddAttribute(71, "type", "button");
						__builder.AddAttribute(72, "class", "rv__turn " + (turnMarker.IsVillainPhase ? "is-villain" : "is-hero"));
						__builder.AddAttribute(73, "style", $"left:{turnMarker.Position}%");
						__builder.AddAttribute(74, "title", $"Turn {turnMarker.TurnNumber}{(turnMarker.IsVillainPhase ? ", villain phase" : "")}");
						__builder.AddAttribute(75, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, async () =>
						{
							await JumpToFrame(frame);
						}));
						__builder.AddContent(76, turnMarker.TurnNumber);
						__builder.CloseElement();
					}
					foreach (EventMarker eventMarker in GetEventMarkers())
					{
						int frame2 = eventMarker.FrameIndex;
						__builder.OpenElement(77, "button");
						__builder.AddAttribute(78, "type", "button");
						__builder.AddAttribute(79, "class", "rv__mark rv__mark--" + eventMarker.Type);
						__builder.AddAttribute(80, "style", $"left:{eventMarker.Position}%");
						__builder.AddAttribute(81, "title", eventMarker.Description);
						__builder.AddAttribute(82, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, async () =>
						{
							await JumpToFrame(frame2);
						}));
						__builder.CloseElement();
					}
					foreach (FeedbackNoteDto item2 in FeedbackNotes.Where((FeedbackNoteDto n) => n.FrameIndex.HasValue))
					{
						int frame3 = item2.FrameIndex.Value;
						__builder.OpenElement(83, "button");
						__builder.AddAttribute(84, "type", "button");
						__builder.AddAttribute(85, "class", "rv__mark rv__mark--note");
						__builder.AddAttribute(86, "style", $"left:{GetFramePercent(frame3)}%");
						__builder.AddAttribute(87, "title", "Feedback (" + item2.Category + "): " + item2.Text);
						__builder.AddAttribute(88, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, async () =>
						{
							await JumpToFrame(frame3);
						}));
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.AddMarkupContent(89, "\n            ");
					__builder.OpenElement(90, "input");
					__builder.AddAttribute(91, "type", "range");
					__builder.AddAttribute(92, "class", "rv__scrub");
					__builder.AddAttribute(93, "min", "0");
					__builder.AddAttribute(94, "max", ReplayService.TotalFrames - 1);
					__builder.AddAttribute(95, "value", ReplayService.CurrentFrameIndex);
					__builder.AddAttribute(96, "aria-label", "Scrub through the replay");
					__builder.AddAttribute(97, "oninput", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)HandleTimelineChange));
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.OpenElement(98, "div");
					__builder.AddAttribute(99, "class", "rv__transport");
					__builder.OpenComponent<Button>(100);
					__builder.AddComponentParameter(101, "Size", "sm");
					__builder.AddComponentParameter(102, "Weight", "quiet");
					__builder.AddComponentParameter(103, "Title", "Start (Home)");
					__builder.AddComponentParameter(104, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, async () =>
					{
						await ReplayService.JumpToStart();
					})));
					__builder.AddAttribute(105, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(106, "|«");
					}));
					__builder.CloseComponent();
					__builder.AddMarkupContent(107, "\n            ");
					__builder.OpenComponent<Button>(108);
					__builder.AddComponentParameter(109, "Size", "sm");
					__builder.AddComponentParameter(110, "Weight", "quiet");
					__builder.AddComponentParameter(111, "Title", "Previous turn (Shift + Left)");
					__builder.AddComponentParameter(112, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)JumpToPreviousTurn)));
					__builder.AddAttribute(113, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(114, "«");
					}));
					__builder.CloseComponent();
					__builder.AddMarkupContent(115, "\n            ");
					__builder.OpenComponent<Button>(116);
					__builder.AddComponentParameter(117, "Size", "sm");
					__builder.AddComponentParameter(118, "Weight", "quiet");
					__builder.AddComponentParameter(119, "Title", "Step back (Left)");
					__builder.AddComponentParameter(120, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, async () =>
					{
						await ReplayService.RewindFrame();
					})));
					__builder.AddAttribute(121, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(122, "‹");
					}));
					__builder.CloseComponent();
					__builder.AddMarkupContent(123, "\n            ");
					__builder.OpenComponent<Button>(124);
					__builder.AddComponentParameter(125, "Size", "sm");
					__builder.AddComponentParameter(126, "Weight", "primary");
					__builder.AddComponentParameter(127, "Title", "Play or pause (Space)");
					__builder.AddComponentParameter(128, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)ReplayService.TogglePlayPause)));
					__builder.AddAttribute(129, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(130, ReplayService.IsPlaying ? "Pause" : "Play");
					}));
					__builder.CloseComponent();
					__builder.AddMarkupContent(131, "\n            ");
					__builder.OpenComponent<Button>(132);
					__builder.AddComponentParameter(133, "Size", "sm");
					__builder.AddComponentParameter(134, "Weight", "quiet");
					__builder.AddComponentParameter(135, "Title", "Step forward (Right)");
					__builder.AddComponentParameter(136, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, async () =>
					{
						await ReplayService.AdvanceFrame();
					})));
					__builder.AddAttribute(137, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(138, "›");
					}));
					__builder.CloseComponent();
					__builder.AddMarkupContent(139, "\n            ");
					__builder.OpenComponent<Button>(140);
					__builder.AddComponentParameter(141, "Size", "sm");
					__builder.AddComponentParameter(142, "Weight", "quiet");
					__builder.AddComponentParameter(143, "Title", "Next turn (Shift + Right)");
					__builder.AddComponentParameter(144, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)JumpToNextTurn)));
					__builder.AddAttribute(145, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(146, "»");
					}));
					__builder.CloseComponent();
					__builder.AddMarkupContent(147, "\n            ");
					__builder.OpenComponent<Button>(148);
					__builder.AddComponentParameter(149, "Size", "sm");
					__builder.AddComponentParameter(150, "Weight", "quiet");
					__builder.AddComponentParameter(151, "Title", "End (End)");
					__builder.AddComponentParameter(152, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, async () =>
					{
						await ReplayService.JumpToEnd();
					})));
					__builder.AddAttribute(153, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(154, "»|");
					}));
					__builder.CloseComponent();
					__builder.CloseElement();
					__builder.OpenElement(155, "div");
					__builder.AddAttribute(156, "class", "rv__speed");
					double[] array = new double[4] { 0.5, 1.0, 2.0, 4.0 };
					foreach (double num2 in array)
					{
						double speed = num2;
						__builder.OpenElement(157, "button");
						__builder.AddAttribute(158, "type", "button");
						__builder.AddAttribute(159, "class", "rv__sp " + ((_playbackSpeed == speed) ? "is-on" : ""));
						__builder.AddAttribute(160, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							SetSpeed(speed);
						}));
						__builder.AddContent(161, speed);
						__builder.AddContent(162, "×");
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.OpenElement(163, "div");
					__builder.AddAttribute(164, "class", "rv__acts");
					__builder.OpenComponent<Button>(165);
					__builder.AddComponentParameter(166, "Size", "sm");
					__builder.AddComponentParameter(167, "Weight", "quiet");
					__builder.AddComponentParameter(168, "Title", "Download this replay");
					__builder.AddComponentParameter(169, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, async () =>
					{
						await ReplayService.SaveReplayToFile();
					})));
					__builder.AddAttribute(170, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(171, "Download");
					}));
					__builder.CloseComponent();
					__builder.AddMarkupContent(172, "\n            ");
					__builder.OpenComponent<Button>(173);
					__builder.AddComponentParameter(174, "Size", "sm");
					__builder.AddComponentParameter(175, "Weight", "quiet");
					__builder.AddComponentParameter(176, "Title", "Close the replay (Esc)");
					__builder.AddComponentParameter(177, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)CloseReplay)));
					__builder.AddAttribute(178, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
					{
						renderTreeBuilder.AddContent(179, "Close");
					}));
					__builder.CloseComponent();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(180, "div");
				__builder.AddAttribute(181, "class", "page");
				__builder.OpenElement(182, "div");
				__builder.AddAttribute(183, "class", "page__inner");
				__builder.AddMarkupContent(184, "<div class=\"page__eyebrow\">Replay</div>\n        ");
				__builder.AddMarkupContent(185, "<h1 class=\"page__title\">Nothing loaded</h1>\n        ");
				__builder.AddMarkupContent(186, "<p class=\"page__sub\">Open a replay from the library, or a link someone shared with you.</p>\n        ");
				__builder.OpenElement(187, "div");
				__builder.AddAttribute(188, "style", "margin-top:var(--s-4)");
				__builder.OpenComponent<Button>(189);
				__builder.AddComponentParameter(190, "Href", "/replays");
				__builder.AddAttribute(191, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.AddContent(192, "Replay library");
				}));
				__builder.CloseComponent();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			return;
		}
		if (ReplayService.HasReplay)
		{
			__builder.OpenElement(193, "div");
			__builder.AddAttribute(194, "class", "replay-viewer");
			__builder.AddAttribute(195, "onkeydown", EventCallback.Factory.Create((object)this, (Func<KeyboardEventArgs, Task>)HandleKeyDown));
			__builder.AddAttribute(196, "tabindex", "0");
			__builder.AddElementReferenceCapture(197, (ElementReference __value) =>
			{
				viewerElement = __value;
			});
			__builder.OpenElement(198, "div");
			__builder.AddAttribute(199, "class", "replay-bar " + (IsMinimized ? "minimized" : ""));
			if (!IsMinimized)
			{
				__builder.OpenElement(200, "div");
				__builder.AddAttribute(201, "class", "replay-status");
				__builder.OpenElement(202, "div");
				__builder.AddAttribute(203, "class", "turn-indicator");
				__builder.AddMarkupContent(204, "<span class=\"turn-label\">Turn</span>\n                        ");
				__builder.OpenElement(205, "span");
				__builder.AddAttribute(206, "class", "turn-number");
				__builder.AddContent(207, GetCurrentTurn());
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(208, "\n                    ");
				__builder.OpenElement(209, "div");
				__builder.AddAttribute(210, "class", "phase-indicator " + GetPhaseClass());
				__builder.AddContent(211, GetCurrentPhase());
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.OpenElement(212, "div");
				__builder.AddAttribute(213, "class", "playback-controls");
				__builder.OpenElement(214, "button");
				__builder.AddAttribute(215, "class", "control-btn");
				__builder.AddAttribute(216, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, async () =>
				{
					await ReplayService.JumpToStart();
				}));
				__builder.AddAttribute(217, "title", "Start [Home]");
				__builder.AddMarkupContent(218, "<span class=\"btn-icon\">⏮</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(219, "\n\n                    \n                    ");
				__builder.OpenElement(220, "button");
				__builder.AddAttribute(221, "class", "control-btn");
				__builder.AddAttribute(222, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)JumpToPreviousTurn));
				__builder.AddAttribute(223, "title", "Previous Turn [Shift+Left]");
				__builder.AddMarkupContent(224, "<span class=\"btn-icon\">⏪</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(225, "\n\n                    \n                    ");
				__builder.OpenElement(226, "button");
				__builder.AddAttribute(227, "class", "control-btn");
				__builder.AddAttribute(228, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, async () =>
				{
					await ReplayService.RewindFrame();
				}));
				__builder.AddAttribute(229, "title", "Step Back [Left Arrow]");
				__builder.AddMarkupContent(230, "<span class=\"btn-icon\">◀</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(231, "\n\n                    \n                    ");
				__builder.OpenElement(232, "button");
				__builder.AddAttribute(233, "class", "control-btn play-btn " + (ReplayService.IsPlaying ? "playing" : ""));
				__builder.AddAttribute(234, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ReplayService.TogglePlayPause));
				__builder.AddAttribute(235, "title", ReplayService.IsPlaying ? "Pause [Space]" : "Play [Space]");
				__builder.OpenElement(236, "span");
				__builder.AddAttribute(237, "class", "btn-icon");
				__builder.AddContent(238, ReplayService.IsPlaying ? "⏸" : "▶");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(239, "\n\n                    \n                    ");
				__builder.OpenElement(240, "button");
				__builder.AddAttribute(241, "class", "control-btn");
				__builder.AddAttribute(242, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, async () =>
				{
					await ReplayService.AdvanceFrame();
				}));
				__builder.AddAttribute(243, "title", "Step Forward [Right Arrow]");
				__builder.AddMarkupContent(244, "<span class=\"btn-icon\">▶</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(245, "\n\n                    \n                    ");
				__builder.OpenElement(246, "button");
				__builder.AddAttribute(247, "class", "control-btn");
				__builder.AddAttribute(248, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)JumpToNextTurn));
				__builder.AddAttribute(249, "title", "Next Turn [Shift+Right]");
				__builder.AddMarkupContent(250, "<span class=\"btn-icon\">⏩</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(251, "\n\n                    \n                    ");
				__builder.OpenElement(252, "button");
				__builder.AddAttribute(253, "class", "control-btn");
				__builder.AddAttribute(254, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, async () =>
				{
					await ReplayService.JumpToEnd();
				}));
				__builder.AddAttribute(255, "title", "End [End]");
				__builder.AddMarkupContent(256, "<span class=\"btn-icon\">⏭</span>");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.OpenElement(257, "div");
				__builder.AddAttribute(258, "class", "replay-actions");
				__builder.OpenElement(259, "div");
				__builder.AddAttribute(260, "class", "speed-controls");
				__builder.OpenElement(261, "button");
				__builder.AddAttribute(262, "class", "speed-btn " + ((_playbackSpeed == 0.5) ? "active" : ""));
				__builder.AddAttribute(263, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					SetSpeed(0.5);
				}));
				__builder.AddContent(264, "0.5x");
				__builder.CloseElement();
				__builder.AddMarkupContent(265, "\n                        ");
				__builder.OpenElement(266, "button");
				__builder.AddAttribute(267, "class", "speed-btn " + ((_playbackSpeed == 1.0) ? "active" : ""));
				__builder.AddAttribute(268, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					SetSpeed(1.0);
				}));
				__builder.AddContent(269, "1x");
				__builder.CloseElement();
				__builder.AddMarkupContent(270, "\n                        ");
				__builder.OpenElement(271, "button");
				__builder.AddAttribute(272, "class", "speed-btn " + ((_playbackSpeed == 2.0) ? "active" : ""));
				__builder.AddAttribute(273, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					SetSpeed(2.0);
				}));
				__builder.AddContent(274, "2x");
				__builder.CloseElement();
				__builder.AddMarkupContent(275, "\n                        ");
				__builder.OpenElement(276, "button");
				__builder.AddAttribute(277, "class", "speed-btn " + ((_playbackSpeed == 4.0) ? "active" : ""));
				__builder.AddAttribute(278, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					SetSpeed(4.0);
				}));
				__builder.AddContent(279, "4x");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(280, "\n\n                    \n                    ");
				__builder.OpenElement(281, "button");
				__builder.AddAttribute(282, "class", "control-btn action-btn");
				__builder.AddAttribute(283, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, async () =>
				{
					await ReplayService.SaveReplayToFile();
				}));
				__builder.AddAttribute(284, "title", "Download Replay");
				__builder.AddMarkupContent(285, "<span class=\"btn-icon\">\ud83d\udcbe</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(286, "\n\n                    \n                    ");
				__builder.OpenElement(287, "button");
				__builder.AddAttribute(288, "class", "control-btn action-btn close-btn");
				__builder.AddAttribute(289, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)CloseReplay));
				__builder.AddAttribute(290, "title", "Close Replay [Esc]");
				__builder.AddMarkupContent(291, "<span class=\"btn-icon\">✕</span>");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.OpenElement(292, "button");
			__builder.AddAttribute(293, "class", "minimize-btn");
			__builder.AddAttribute(294, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ToggleMinimize));
			__builder.AddAttribute(295, "title", IsMinimized ? "Show Controls" : "Hide Controls");
			__builder.OpenElement(296, "span");
			__builder.AddAttribute(297, "class", "btn-icon");
			__builder.AddContent(298, IsMinimized ? "▲" : "▼");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			if (!IsMinimized)
			{
				__builder.OpenElement(299, "div");
				__builder.AddAttribute(300, "class", "replay-timeline-container");
				__builder.OpenElement(301, "div");
				__builder.AddAttribute(302, "class", "timeline-wrapper");
				__builder.OpenElement(303, "div");
				__builder.AddAttribute(304, "class", "timeline-track");
				__builder.OpenElement(305, "div");
				__builder.AddAttribute(306, "class", "timeline-progress");
				__builder.AddAttribute(307, "style", "width: " + GetProgressPercent() + "%");
				__builder.CloseElement();
				foreach (TurnMarker turn in GetTurnMarkers())
				{
					__builder.OpenElement(308, "div");
					__builder.AddAttribute(309, "class", "turn-marker " + (turn.IsVillainPhase ? "villain" : "hero"));
					__builder.AddAttribute(310, "style", "left: " + turn.Position + "%");
					__builder.AddAttribute(311, "title", "Turn " + turn.TurnNumber + " " + (turn.IsVillainPhase ? "(Villain)" : "(Hero)"));
					__builder.AddAttribute(312, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, async () =>
					{
						await JumpToFrame(turn.FrameIndex);
					}));
					__builder.OpenElement(313, "span");
					__builder.AddAttribute(314, "class", "marker-label");
					__builder.AddContent(315, turn.TurnNumber);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				foreach (EventMarker evt in GetEventMarkers())
				{
					__builder.OpenElement(316, "div");
					__builder.AddAttribute(317, "class", "event-marker " + evt.Type);
					__builder.AddAttribute(318, "style", "left: " + evt.Position + "%");
					__builder.AddAttribute(319, "title", evt.Description);
					__builder.AddAttribute(320, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, async () =>
					{
						await JumpToFrame(evt.FrameIndex);
					}));
					__builder.CloseElement();
				}
				foreach (FeedbackNoteDto note in FeedbackNotes.Where((FeedbackNoteDto n) => n.FrameIndex.HasValue))
				{
					__builder.OpenElement(321, "div");
					__builder.AddAttribute(322, "class", "feedback-marker");
					__builder.AddAttribute(323, "style", "left: " + GetFramePercent(note.FrameIndex.Value) + "%");
					__builder.AddAttribute(324, "title", "Feedback (" + note.Category + "): " + note.Text);
					__builder.AddAttribute(325, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, async () =>
					{
						await JumpToFrame(note.FrameIndex.Value);
					}));
					__builder.AddMarkupContent(326, "⚑");
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(327, "\n\n                    \n                    ");
				__builder.OpenElement(328, "input");
				__builder.AddAttribute(329, "type", "range");
				__builder.AddAttribute(330, "class", "timeline-scrubber");
				__builder.AddAttribute(331, "min", "0");
				__builder.AddAttribute(332, "max", ReplayService.TotalFrames - 1);
				__builder.AddAttribute(333, "value", ReplayService.CurrentFrameIndex);
				__builder.AddAttribute(334, "oninput", EventCallback.Factory.Create((object)this, (Func<ChangeEventArgs, Task>)HandleTimelineChange));
				__builder.CloseElement();
				__builder.AddMarkupContent(335, "\n\n                    \n                    ");
				__builder.OpenElement(336, "div");
				__builder.AddAttribute(337, "class", "frame-counter");
				__builder.AddContent(338, ReplayService.CurrentFrameIndex + 1);
				__builder.AddContent(339, " / ");
				__builder.AddContent(340, ReplayService.TotalFrames);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			DisplayEvent currentDisplayEvent2 = GetCurrentDisplayEvent();
			__builder.OpenElement(341, "div");
			__builder.AddAttribute(342, "class", "event-description " + ((currentDisplayEvent2 == null) ? "hidden" : "") + " " + ((currentDisplayEvent2 != null && currentDisplayEvent2.IsMajor) ? "major" : "") + " " + currentDisplayEvent2?.Type);
			__builder.OpenElement(343, "span");
			__builder.AddAttribute(344, "class", "event-icon");
			__builder.AddContent(345, currentDisplayEvent2?.Icon ?? "▶\ufe0f");
			__builder.CloseElement();
			__builder.AddMarkupContent(346, "\n            ");
			__builder.OpenElement(347, "span");
			__builder.AddAttribute(348, "class", "event-text");
			__builder.AddContent(349, currentDisplayEvent2?.Text ?? "");
			__builder.CloseElement();
			__builder.CloseElement();
			foreach (FeedbackNoteDto item3 in NotesAtCurrentFrame())
			{
				__builder.OpenElement(350, "div");
				__builder.AddAttribute(351, "class", "feedback-note-chip");
				__builder.AddAttribute(352, "title", "Filed turn " + item3.TurnNumber + " · " + item3.CreatedAt.ToLocalTime().ToString("g"));
				__builder.AddMarkupContent(353, "<span class=\"fb-note-flag\">⚑</span>\n                ");
				__builder.OpenElement(354, "span");
				__builder.AddAttribute(355, "class", "fb-note-cat");
				__builder.AddContent(356, item3.Category);
				__builder.CloseElement();
				__builder.AddMarkupContent(357, "\n                ");
				__builder.OpenElement(358, "span");
				__builder.AddAttribute(359, "class", "fb-note-text");
				__builder.AddContent(360, item3.Text);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (ReplayService.CurrentFrame != null)
			{
				__builder.OpenElement(361, "div");
				__builder.AddAttribute(362, "class", "replay-board-container " + (IsMinimized ? "full-height" : ""));
				__builder.OpenComponent<GameBoard>(363);
				__builder.AddComponentParameter(364, "GameState", RuntimeHelpers.TypeCheck(ReplayService.CurrentFrame));
				__builder.AddComponentParameter(365, "MyPlayerId", RuntimeHelpers.TypeCheck(GetCurrentPlayerId()));
				__builder.AddComponentParameter(366, "IsReplayMode", RuntimeHelpers.TypeCheck(value: true));
				__builder.AddComponentParameter(367, "GameId", "");
				__builder.AddComponentParameter(368, "OnAction", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<PlayerAction, Task>)HandleDisabledAction)));
				__builder.AddComponentParameter(369, "OnDecision", "HandleDisabledDecision");
				__builder.AddComponentParameter(370, "OnDefenderSelected", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)HandleDisabledSelection)));
				__builder.AddComponentParameter(371, "OnInterruptSelected", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<InterruptDecision, Task>)HandleDisabledInterrupt)));
				__builder.AddComponentParameter(372, "OnCardChoiceSelected", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<string, Task>)HandleDisabledChoice)));
				__builder.AddComponentParameter(373, "OnVillainPhaseContinue", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)HandleDisabledContinue)));
				__builder.AddComponentParameter(374, "OnMulligan", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<List<string>, Task>)HandleDisabledMulligan)));
				__builder.AddComponentParameter(375, "OnAcknowledgmentContinue", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)HandleDisabledAcknowledgment)));
				__builder.AddComponentParameter(376, "OnRequestAISuggestions", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)HandleDisabledSuggestions)));
				__builder.CloseComponent();
				__builder.CloseElement();
			}
			if (ShowKeyboardHint)
			{
				__builder.AddMarkupContent(377, "<div class=\"keyboard-hint\"><div class=\"hint-content\"><span><kbd>Space</kbd> Play/Pause</span>\n                    <span><kbd>←</kbd><kbd>→</kbd> Step</span>\n                    <span><kbd>Shift</kbd>+<kbd>←</kbd><kbd>→</kbd> Turn</span>\n                    <span><kbd>Esc</kbd> Close</span></div></div>");
			}
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(378, "div");
			__builder.AddAttribute(379, "class", "no-replay");
			__builder.OpenElement(380, "div");
			__builder.AddAttribute(381, "class", "no-replay-content");
			__builder.AddMarkupContent(382, "<div class=\"no-replay-icon\"><svg viewBox=\"0 0 24 24\" fill=\"currentColor\" width=\"64\" height=\"64\"><path d=\"M18 4l2 4h-3l-2-4h-2l2 4h-3l-2-4H8l2 4H7L5 4H4c-1.1 0-1.99.9-1.99 2L2 18c0 1.1.9 2 2 2h16c1.1 0 2-.9 2-2V4h-4z\"></path></svg></div>\n            ");
			__builder.AddMarkupContent(383, "<h3>No Replay Loaded</h3>\n            ");
			__builder.AddMarkupContent(384, "<p>Load a replay file or select from recent games</p>\n\n            ");
			__builder.OpenElement(385, "div");
			__builder.AddAttribute(386, "class", "replay-load-options");
			__builder.AddMarkupContent(387, "<label for=\"replay-upload\" class=\"btn-upload\"><svg viewBox=\"0 0 24 24\" fill=\"currentColor\" width=\"20\" height=\"20\"><path d=\"M9 16h6v-6h4l-7-7-7 7h4zm-4 2h14v2H5z\"></path></svg>\n                    Load Replay File\n                </label>\n                ");
			__builder.OpenComponent<InputFile>(388);
			__builder.AddComponentParameter(389, "id", "replay-upload");
			__builder.AddComponentParameter(390, "OnChange", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<InputFileChangeEventArgs, Task>)HandleFileSelected)));
			__builder.AddComponentParameter(391, "style", "display: none");
			__builder.CloseComponent();
			if (RecentReplays.Any())
			{
				__builder.OpenElement(392, "div");
				__builder.AddAttribute(393, "class", "recent-section");
				__builder.AddMarkupContent(394, "<h4>Recent Replays</h4>\n                        ");
				__builder.OpenElement(395, "div");
				__builder.AddAttribute(396, "class", "recent-replays");
				foreach (ReplayMetadata replay in RecentReplays)
				{
					__builder.OpenElement(397, "div");
					__builder.AddAttribute(398, "class", "recent-replay-item");
					__builder.AddAttribute(399, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, async () =>
					{
						await LoadRecentReplay(replay.ServerId ?? replay.GameId);
					}));
					__builder.OpenElement(400, "div");
					__builder.AddAttribute(401, "class", "replay-item-main");
					__builder.OpenElement(402, "span");
					__builder.AddAttribute(403, "class", "replay-villain");
					__builder.AddContent(404, "vs ");
					__builder.AddContent(405, replay.Villain);
					__builder.CloseElement();
					__builder.AddMarkupContent(406, "\n                                        ");
					__builder.OpenElement(407, "span");
					string? outcome = replay.Outcome;
					__builder.AddAttribute(408, "class", "replay-outcome " + ((outcome != null && outcome.Contains("Victory")) ? "victory" : "defeat"));
					string? outcome2 = replay.Outcome;
					__builder.AddContent(409, (outcome2 != null && outcome2.Contains("Victory")) ? "Victory" : "Defeat");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(410, "\n                                    ");
					__builder.OpenElement(411, "div");
					__builder.AddAttribute(412, "class", "replay-item-meta");
					__builder.OpenElement(413, "span");
					__builder.AddContent(414, replay.TotalTurns);
					__builder.AddContent(415, " turns");
					__builder.CloseElement();
					__builder.AddMarkupContent(416, "\n                                        ");
					__builder.OpenElement(417, "span");
					__builder.AddContent(418, FormatDate(replay.RecordedAt));
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(419, "<style>\n    .replay-viewer {\n        position: relative;\n        width: 100%;\n        height: 100%;\n        outline: none;\n    }\n\n    /* ===== Floating Control Bar ===== */\n    .replay-bar {\n        position: fixed;\n        top: 10px;\n        left: 50%;\n        transform: translateX(-50%);\n        display: flex;\n        align-items: center;\n        gap: 20px;\n        background: rgba(15, 15, 25, 0.98);\n        backdrop-filter: blur(20px);\n        border: 1px solid rgba(255, 255, 255, 0.15);\n        border-radius: 16px;\n        padding: 12px 20px;\n        z-index: 9999;\n        box-shadow: 0 8px 32px rgba(0, 0, 0, 0.6);\n        transition: all 0.3s ease;\n    }\n\n    .replay-bar.minimized {\n        padding: 8px 16px;\n        gap: 0;\n    }\n\n    /* Turn/Phase Status */\n    .replay-status {\n        display: flex;\n        align-items: center;\n        gap: 12px;\n    }\n\n    .turn-indicator {\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        padding: 4px 12px;\n        background: rgba(255, 255, 255, 0.05);\n        border-radius: 8px;\n    }\n\n    .turn-label {\n        font-size: 10px;\n        text-transform: uppercase;\n        letter-spacing: 1px;\n        color: rgba(255, 255, 255, 0.5);\n    }\n\n    .turn-number {\n        font-size: 24px;\n        font-weight: 700;\n        color: var(--color-warning);\n        line-height: 1;\n    }\n\n    .phase-indicator {\n        padding: 6px 12px;\n        border-radius: 20px;\n        font-size: 12px;\n        font-weight: 600;\n        text-transform: uppercase;\n        letter-spacing: 0.5px;\n    }\n\n    .phase-indicator.hero-phase {\n        background: linear-gradient(135deg, #3b82f6, #1d4ed8);\n        color: white;\n    }\n\n    .phase-indicator.villain-phase {\n        background: linear-gradient(135deg, #dc2626, #991b1b);\n        color: white;\n    }\n\n    .phase-indicator.player-phase {\n        background: linear-gradient(135deg, #10b981, #059669);\n        color: white;\n    }\n\n    /* Playback Controls */\n    .playback-controls {\n        display: flex;\n        align-items: center;\n        gap: 4px;\n    }\n\n    .control-btn {\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        width: 36px;\n        height: 36px;\n        background: rgba(255, 255, 255, 0.05);\n        border: 1px solid rgba(255, 255, 255, 0.1);\n        border-radius: 8px;\n        color: rgba(255, 255, 255, 0.8);\n        cursor: pointer;\n        transition: all 0.15s ease;\n    }\n\n    .btn-icon {\n        font-size: 16px;\n        line-height: 1;\n    }\n\n    .control-btn:hover {\n        background: rgba(255, 255, 255, 0.15);\n        border-color: rgba(255, 255, 255, 0.3);\n        color: white;\n        transform: scale(1.05);\n    }\n\n    .control-btn.play-btn {\n        width: 48px;\n        height: 48px;\n        background: linear-gradient(135deg, #dc2626, #b91c1c);\n        border: none;\n        border-radius: 50%;\n        margin: 0 8px;\n    }\n\n    .control-btn.play-btn .btn-icon {\n        font-size: 22px;\n    }\n\n    .control-btn.play-btn:hover {\n        transform: scale(1.1);\n        box-shadow: 0 4px 20px rgba(220, 38, 38, 0.4);\n    }\n\n    .control-btn.play-btn.playing {\n        background: linear-gradient(135deg, #f59e0b, #d97706);\n    }\n\n    .control-btn.play-btn.playing:hover {\n        box-shadow: 0 4px 20px rgba(245, 158, 11, 0.4);\n    }\n\n    /* Speed Controls */\n    .replay-actions {\n        display: flex;\n        align-items: center;\n        gap: 12px;\n    }\n\n    .speed-controls {\n        display: flex;\n        background: rgba(255, 255, 255, 0.05);\n        border-radius: 8px;\n        overflow: hidden;\n    }\n\n    .speed-btn {\n        padding: 6px 10px;\n        background: transparent;\n        border: none;\n        color: rgba(255, 255, 255, 0.5);\n        font-size: 12px;\n        font-weight: 600;\n        cursor: pointer;\n        transition: all 0.15s;\n    }\n\n    .speed-btn:hover {\n        color: white;\n        background: rgba(255, 255, 255, 0.1);\n    }\n\n    .speed-btn.active {\n        background: rgba(251, 191, 36, 0.2);\n        color: var(--color-warning);\n    }\n\n    .action-btn {\n        background: rgba(255, 255, 255, 0.03);\n    }\n\n    .close-btn:hover {\n        background: rgba(220, 38, 38, 0.3);\n        border-color: rgba(220, 38, 38, 0.5);\n    }\n\n    /* Minimize Button */\n    .minimize-btn {\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        width: 28px;\n        height: 28px;\n        background: rgba(255, 255, 255, 0.05);\n        border: 1px solid rgba(255, 255, 255, 0.1);\n        border-radius: 6px;\n        color: rgba(255, 255, 255, 0.5);\n        cursor: pointer;\n        transition: all 0.15s;\n    }\n\n    .minimize-btn svg {\n        width: 16px;\n        height: 16px;\n    }\n\n    .minimize-btn:hover {\n        background: rgba(255, 255, 255, 0.1);\n        color: white;\n    }\n\n    /* ===== Timeline ===== */\n    .replay-timeline-container {\n        position: fixed;\n        top: 90px;\n        left: 50%;\n        transform: translateX(-50%);\n        width: min(800px, calc(100% - 40px));\n        z-index: 9998;\n    }\n\n    .timeline-wrapper {\n        position: relative;\n        padding: 15px 0;\n    }\n\n    .timeline-track {\n        position: relative;\n        height: 6px;\n        background: rgba(255, 255, 255, 0.1);\n        border-radius: 3px;\n        overflow: visible;\n    }\n\n    .timeline-progress {\n        position: absolute;\n        top: 0;\n        left: 0;\n        height: 100%;\n        background: linear-gradient(90deg, #dc2626, #f59e0b);\n        border-radius: 3px;\n        transition: width 0.1s linear;\n    }\n\n    .timeline-scrubber {\n        position: absolute;\n        top: 50%;\n        left: 0;\n        width: 100%;\n        height: 20px;\n        transform: translateY(-50%);\n        opacity: 0;\n        cursor: pointer;\n        -webkit-appearance: none;\n        z-index: 10;\n    }\n\n    .timeline-scrubber::-webkit-slider-thumb {\n        -webkit-appearance: none;\n        width: 16px;\n        height: 16px;\n        background: white;\n        border-radius: 50%;\n        cursor: pointer;\n        box-shadow: 0 2px 8px rgba(0,0,0,0.3);\n    }\n\n    .timeline-wrapper:hover .timeline-scrubber {\n        opacity: 1;\n    }\n\n    /* Turn Markers */\n    .turn-marker {\n        position: absolute;\n        top: -8px;\n        width: 20px;\n        height: 20px;\n        transform: translateX(-50%);\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        border-radius: 50%;\n        cursor: pointer;\n        transition: transform 0.15s;\n        z-index: 5;\n    }\n\n    .turn-marker.hero {\n        background: #3b82f6;\n        border: 2px solid #1d4ed8;\n    }\n\n    .turn-marker.villain {\n        background: #dc2626;\n        border: 2px solid #991b1b;\n    }\n\n    .turn-marker:hover {\n        transform: translateX(-50%) scale(1.2);\n    }\n\n    .marker-label {\n        font-size: 10px;\n        font-weight: 700;\n        color: white;\n    }\n\n    /* Event Markers */\n    .event-marker {\n        position: absolute;\n        top: -4px;\n        width: 8px;\n        height: 14px;\n        transform: translateX(-50%);\n        border-radius: 2px;\n        cursor: pointer;\n        transition: transform 0.15s;\n        z-index: 4;\n    }\n\n    .event-marker:hover {\n        transform: translateX(-50%) scaleY(1.3);\n    }\n\n    .event-marker.damage { background: #ef4444; }\n    .event-marker.heal { background: #10b981; }\n    .event-marker.card-played { background: #3b82f6; }\n    .event-marker.villain-attack { background: #f59e0b; }\n    .event-marker.game-end { background: var(--color-warning); width: 12px; }\n\n    .frame-counter {\n        position: absolute;\n        right: 0;\n        top: 50%;\n        transform: translateY(-50%);\n        font-size: 11px;\n        color: rgba(255, 255, 255, 0.4);\n        background: rgba(15, 15, 25, 0.8);\n        padding: 2px 8px;\n        border-radius: 4px;\n    }\n\n    /* ===== Event Description ===== */\n    .event-description {\n        position: fixed;\n        top: 140px;\n        left: 50%;\n        transform: translateX(-50%);\n        display: flex;\n        align-items: center;\n        gap: 10px;\n        background: rgba(15, 15, 25, 0.95);\n        backdrop-filter: blur(10px);\n        padding: 10px 20px;\n        border-radius: 25px;\n        border: 1px solid rgba(255, 255, 255, 0.15);\n        z-index: 9997;\n        max-width: 700px;\n        transition: all 0.25s ease;\n        animation: eventPulse 0.3s ease-out;\n    }\n\n    @keyframes eventPulse {\n        0% { transform: translateX(-50%) scale(0.95); opacity: 0.7; }\n        100% { transform: translateX(-50%) scale(1); opacity: 1; }\n    }\n\n    .event-description.hidden {\n        opacity: 0;\n        transform: translateX(-50%) translateY(-10px);\n        pointer-events: none;\n    }\n\n    /* Major events get emphasis */\n    .event-description.major {\n        border-width: 2px;\n        box-shadow: 0 4px 20px rgba(0, 0, 0, 0.4);\n    }\n\n    /* Event type-specific styling */\n    .event-description.attack {\n        border-color: rgba(239, 68, 68, 0.5);\n        background: linear-gradient(135deg, rgba(15, 15, 25, 0.95), rgba(127, 29, 29, 0.3));\n    }\n\n    .event-description.damage {\n        border-color: rgba(249, 115, 22, 0.5);\n        background: linear-gradient(135deg, rgba(15, 15, 25, 0.95), rgba(154, 52, 18, 0.3));\n    }\n\n    .event-description.heal {\n        border-color: rgba(34, 197, 94, 0.5);\n        background: linear-gradient(135deg, rgba(15, 15, 25, 0.95), rgba(22, 101, 52, 0.3));\n    }\n\n    .event-description.thwart, .event-description.scheme {\n        border-color: rgba(59, 130, 246, 0.5);\n        background: linear-gradient(135deg, rgba(15, 15, 25, 0.95), rgba(30, 64, 175, 0.3));\n    }\n\n    .event-description.cardplayed, .event-description.card {\n        border-color: rgba(168, 85, 247, 0.5);\n        background: linear-gradient(135deg, rgba(15, 15, 25, 0.95), rgba(88, 28, 135, 0.3));\n    }\n\n    .event-description.villain {\n        border-color: rgba(220, 38, 38, 0.6);\n        background: linear-gradient(135deg, rgba(15, 15, 25, 0.95), rgba(127, 29, 29, 0.4));\n    }\n\n    .event-icon {\n        font-size: 20px;\n        min-width: 24px;\n        text-align: center;\n    }\n\n    .event-text {\n        color: white;\n        font-size: 14px;\n        line-height: 1.4;\n    }\n\n    /* ===== Game Board Container ===== */\n    .replay-board-container {\n        padding-top: clamp(120px, 17vh, 180px);\n        padding-bottom: 12px;\n        pointer-events: none;\n        transition: padding-top 0.3s;\n        /* The embedded GameBoard positions its hand panel and sidebar with\n           position: fixed and sizes itself with 100vh — both assume it owns\n           the viewport. A transform makes this container the containing\n           block for those fixed panels, so they anchor here instead of the\n           viewport (where the viewer header offset pushed the player board\n           underneath the hand panel). */\n        transform: translateZ(0);\n        height: calc(100vh - 70px);\n        box-sizing: border-box;\n        overflow: hidden;\n    }\n\n    .replay-board-container.full-height {\n        padding-top: 60px;\n    }\n\n    /* Swap the board's viewport-height math for container-relative height.\n       (GameBoard's own rules use 100vh, which overflows once the container\n       sits below the viewer header.) The card-scale variables also shrink a\n       notch here — the embedded board owns less than the full viewport. */\n    .replay-board-container .game-board {\n        height: 100%;\n        --board-card-w: clamp(44px, 6.8vh, 60px);\n        /* Replay surfaces stay compact: keep minions at the same tile scale. */\n        --minion-card-w: clamp(44px, 6.8vh, 60px);\n        --hand-card-w: clamp(60px, 9.8vh, 84px);\n    }\n    .replay-board-container .board-sidebar {\n        height: calc(100% - var(--bottom-panel-height, 290px));\n    }\n\n    /* Read-only replay: hide the live-game action buttons (End Turn, Undo,\n       Debug, …) — they'd read as clickable but the board is inert here. The\n       turn/phase chips on the left stay as context. */\n    .replay-board-container .bottom-panel .control-right,\n    .replay-board-container .board-sidebar .sidebar-actions {\n        display: none;\n    }\n\n    /* ===== Keyboard Hint ===== */\n    /* ── Feedback note markers + chips ───────────────────────────────────── */\n    .feedback-marker {\n        position: absolute;\n        top: -14px;\n        transform: translateX(-50%);\n        color: var(--marvel-gold, #ffd60a);\n        font-size: 0.85rem;\n        line-height: 1;\n        cursor: pointer;\n        text-shadow: 0 1px 3px rgba(0, 0, 0, 0.8);\n        z-index: 6;\n        transition: transform 0.15s ease;\n    }\n    .feedback-marker:hover {\n        transform: translateX(-50%) scale(1.35);\n    }\n\n    .feedback-note-chip {\n        position: fixed;\n        top: 210px;\n        left: 50%;\n        transform: translateX(-50%);\n        display: flex;\n        align-items: flex-start;\n        gap: 0.5rem;\n        max-width: min(560px, 80vw);\n        padding: 0.55rem 0.9rem;\n        background: rgba(30, 26, 8, 0.95);\n        border: 1px solid rgba(255, 214, 10, 0.45);\n        border-radius: 10px;\n        box-shadow: 0 6px 20px rgba(0, 0, 0, 0.5);\n        z-index: 300;\n        font-size: 0.85rem;\n    }\n    .feedback-note-chip .fb-note-flag { color: var(--marvel-gold, #ffd60a); }\n    .feedback-note-chip .fb-note-cat {\n        flex-shrink: 0;\n        text-transform: uppercase;\n        letter-spacing: 0.06em;\n        font-size: 0.66rem;\n        font-weight: 700;\n        color: var(--marvel-gold, #ffd60a);\n        padding-top: 0.15rem;\n    }\n    .feedback-note-chip .fb-note-text {\n        color: #f0ead2;\n        line-height: 1.35;\n        white-space: pre-wrap;\n    }\n\n    .keyboard-hint {\n        position: fixed;\n        /* Sit just above the hand panel instead of on top of it. */\n        bottom: 240px;\n        left: 50%;\n        transform: translateX(-50%);\n        background: rgba(15, 15, 25, 0.95);\n        backdrop-filter: blur(10px);\n        padding: 10px 20px;\n        border-radius: 10px;\n        border: 1px solid rgba(255, 255, 255, 0.15);\n        z-index: 10000;\n        animation: fadeInOut 4s ease-in-out forwards;\n    }\n\n    .hint-content {\n        display: flex;\n        gap: 20px;\n        color: rgba(255, 255, 255, 0.6);\n        font-size: 12px;\n    }\n\n    .hint-content kbd {\n        background: rgba(255, 255, 255, 0.1);\n        padding: 2px 6px;\n        border-radius: 4px;\n        font-family: inherit;\n        margin: 0 2px;\n    }\n\n    @keyframes fadeInOut {\n        0% { opacity: 0; transform: translateX(-50%) translateY(10px); }\n        10% { opacity: 1; transform: translateX(-50%) translateY(0); }\n        80% { opacity: 1; }\n        100% { opacity: 0; }\n    }\n\n    /* ===== No Replay State ===== */\n    .no-replay {\n        display: flex;\n        justify-content: center;\n        align-items: center;\n        min-height: 70vh;\n        padding: 20px;\n    }\n\n    .no-replay-content {\n        text-align: center;\n        max-width: 500px;\n    }\n\n    .no-replay-icon {\n        color: rgba(255, 255, 255, 0.2);\n        margin-bottom: 20px;\n    }\n\n    .no-replay-content h3 {\n        color: white;\n        font-size: 1.5rem;\n        margin-bottom: 8px;\n    }\n\n    .no-replay-content p {\n        color: rgba(255, 255, 255, 0.5);\n        margin-bottom: 30px;\n    }\n\n    .btn-upload {\n        display: inline-flex;\n        align-items: center;\n        gap: 10px;\n        background: linear-gradient(135deg, #dc2626, #b91c1c);\n        color: white;\n        padding: 14px 28px;\n        border-radius: 12px;\n        font-weight: 600;\n        cursor: pointer;\n        transition: all 0.2s;\n    }\n\n    .btn-upload:hover {\n        transform: translateY(-2px);\n        box-shadow: 0 8px 25px rgba(220, 38, 38, 0.3);\n    }\n\n    .recent-section {\n        margin-top: 40px;\n    }\n\n    .recent-section h4 {\n        color: rgba(255, 255, 255, 0.5);\n        font-size: 12px;\n        text-transform: uppercase;\n        letter-spacing: 1px;\n        margin-bottom: 16px;\n    }\n\n    .recent-replays {\n        display: flex;\n        flex-direction: column;\n        gap: 8px;\n    }\n\n    .recent-replay-item {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        background: rgba(255, 255, 255, 0.03);\n        border: 1px solid rgba(255, 255, 255, 0.08);\n        border-radius: 10px;\n        padding: 12px 16px;\n        cursor: pointer;\n        transition: all 0.2s;\n    }\n\n    .recent-replay-item:hover {\n        background: rgba(255, 255, 255, 0.08);\n        border-color: rgba(255, 255, 255, 0.15);\n        transform: translateX(4px);\n    }\n\n    .replay-item-main {\n        display: flex;\n        align-items: center;\n        gap: 12px;\n    }\n\n    .replay-villain {\n        color: white;\n        font-weight: 600;\n    }\n\n    .replay-outcome {\n        padding: 3px 10px;\n        border-radius: 12px;\n        font-size: 11px;\n        font-weight: 600;\n        text-transform: uppercase;\n    }\n\n    .replay-outcome.victory {\n        background: rgba(16, 185, 129, 0.2);\n        color: #10b981;\n    }\n\n    .replay-outcome.defeat {\n        background: rgba(239, 68, 68, 0.2);\n        color: #ef4444;\n    }\n\n    .replay-item-meta {\n        display: flex;\n        gap: 16px;\n        color: rgba(255, 255, 255, 0.4);\n        font-size: 12px;\n    }\n\n    /* ===== Mobile Responsive ===== */\n    @media (max-width: 768px) {\n        .replay-bar {\n            width: calc(100% - 20px);\n            padding: 10px 12px;\n            gap: 10px;\n        }\n\n        .replay-status {\n            display: none;\n        }\n\n        .speed-controls {\n            display: none;\n        }\n\n        .control-btn {\n            width: 32px;\n            height: 32px;\n        }\n\n        .control-btn.play-btn {\n            width: 44px;\n            height: 44px;\n        }\n\n        .replay-timeline-container {\n            width: calc(100% - 20px);\n        }\n\n        .event-description {\n            width: calc(100% - 40px);\n            font-size: 13px;\n        }\n    }\n</style>");
	}

	protected override async Task OnInitializedAsync()
	{
		ReplayService.OnReplayStateChanged += HandleReplayStateChanged;
		ReplayService.OnFrameChanged += HandleFrameChanged;
		ReplayService.OnDisplayEventChanged += HandleDisplayEventChanged;
		RecentReplays = await ReplayService.GetRecentReplays();
		await LoadFeedbackNotes();
		Task.Delay(4000).ContinueWith((Task _) =>
		{
			ShowKeyboardHint = false;
			InvokeAsync((Action)StateHasChanged);
		});
	}

	private async Task WithdrawNote(FeedbackNoteDto note)
	{
		if (_withdrawingNote)
		{
			return;
		}
		_withdrawingNote = true;
		try
		{
			HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Post, $"api/feedback/{note.Id}/withdraw");
			httpRequestMessage.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
			HttpResponseMessage httpResponseMessage = await Http.SendAsync(httpRequestMessage);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				FeedbackNotes.Remove(note);
				ToastService.ShowSuccess("Report withdrawn.");
			}
			else
			{
				ToastService.ShowError((httpResponseMessage.StatusCode == HttpStatusCode.Conflict) ? "Someone has already worked on this report, so it can't be withdrawn." : "Couldn't withdraw that report.");
			}
		}
		catch
		{
			ToastService.ShowError("Couldn't withdraw that report.");
		}
		finally
		{
			_withdrawingNote = false;
		}
	}

	private async Task LoadFeedbackNotes()
	{
		string text = ReplayService.CurrentReplay?.Metadata?.GameId;
		if (string.IsNullOrEmpty(text) || text == _feedbackLoadedForGameId)
		{
			return;
		}
		_feedbackLoadedForGameId = text;
		try
		{
			HttpRequestMessage httpRequestMessage = new HttpRequestMessage(HttpMethod.Get, "api/feedback/game/" + text);
			httpRequestMessage.SetBrowserRequestCredentials(BrowserRequestCredentials.Include);
			HttpResponseMessage httpResponseMessage = await Http.SendAsync(httpRequestMessage);
			if (httpResponseMessage.IsSuccessStatusCode)
			{
				FeedbackNotes = (await httpResponseMessage.Content.ReadFromJsonAsync<List<FeedbackNoteDto>>()) ?? new List<FeedbackNoteDto>();
				StateHasChanged();
			}
		}
		catch
		{
		}
	}

	private double GetFramePercent(int frameIndex)
	{
		int num = Math.Max(1, ReplayService.TotalFrames - 1);
		return Math.Clamp((double)frameIndex * 100.0 / (double)num, 0.0, 100.0);
	}

	private IEnumerable<FeedbackNoteDto> NotesAtCurrentFrame()
	{
		int current = ReplayService.CurrentFrameIndex;
		return FeedbackNotes.Where((FeedbackNoteDto n) => n.FrameIndex.HasValue && Math.Abs(n.FrameIndex.Value - current) <= 1);
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (firstRender && ReplayService.HasReplay)
		{
			await JSRuntime.InvokeVoidAsync("eval", "document.querySelector('.replay-viewer')?.focus()");
		}
	}

	private async Task HandleKeyDown(KeyboardEventArgs e)
	{
		switch (e.Key)
		{
		case " ":
			ReplayService.TogglePlayPause();
			break;
		case "ArrowLeft":
			if (e.ShiftKey)
			{
				await JumpToPreviousTurn();
			}
			else
			{
				await ReplayService.RewindFrame();
			}
			break;
		case "ArrowRight":
			if (e.ShiftKey)
			{
				await JumpToNextTurn();
			}
			else
			{
				await ReplayService.AdvanceFrame();
			}
			break;
		case "Home":
			await ReplayService.JumpToStart();
			break;
		case "End":
			await ReplayService.JumpToEnd();
			break;
		case "Escape":
			await CloseReplay();
			break;
		}
	}

	private void SetSpeed(double speed)
	{
		_playbackSpeed = speed;
		ReplayService.SetPlaybackSpeed(speed);
	}

	private void ToggleMinimize()
	{
		IsMinimized = !IsMinimized;
	}

	private int GetCurrentTurn()
	{
		return ReplayService.CurrentFrame?.TurnNumber ?? 1;
	}

	private string GetCurrentPhase()
	{
		string text = ReplayService.CurrentFrame?.CurrentPhase ?? "";
		switch (text)
		{
		case "HeroPhase":
		case "PlayerPhase":
			return "Hero Phase";
		case "VillainPhase":
			return "Villain Phase";
		case "EncounterPhase":
			return "Encounter";
		default:
			return text;
		}
	}

	private string GetPhaseClass()
	{
		switch (ReplayService.CurrentFrame?.CurrentPhase ?? "")
		{
		case "HeroPhase":
		case "PlayerPhase":
			return "hero-phase";
		case "VillainPhase":
		case "EncounterPhase":
			return "villain-phase";
		default:
			return "player-phase";
		}
	}

	private double GetProgressPercent()
	{
		if (ReplayService.TotalFrames <= 1)
		{
			return 0.0;
		}
		return (double)ReplayService.CurrentFrameIndex * 100.0 / (double)(ReplayService.TotalFrames - 1);
	}

	private string GetFrameDescription()
	{
		return ReplayService.GetFrameDescription(ReplayService.CurrentFrameIndex);
	}

	private string GetEventIcon()
	{
		string text = GetFrameDescription().ToLower();
		if (text.Contains("attack"))
		{
			return "⚔\ufe0f";
		}
		if (text.Contains("damage"))
		{
			return "\ud83d\udca5";
		}
		if (text.Contains("heal"))
		{
			return "\ud83d\udc9a";
		}
		if (text.Contains("thwart"))
		{
			return "\ud83c\udfaf";
		}
		if (text.Contains("scheme"))
		{
			return "\ud83d\udccb";
		}
		if (text.Contains("play"))
		{
			return "\ud83c\udccf";
		}
		if (text.Contains("draw"))
		{
			return "\ud83d\udce4";
		}
		if (text.Contains("villain"))
		{
			return "\ud83d\udc7f";
		}
		return "▶\ufe0f";
	}

	private List<TurnMarker> GetTurnMarkers()
	{
		List<TurnMarker> list = new List<TurnMarker>();
		if (ReplayService.CurrentReplay?.Frames == null)
		{
			return list;
		}
		List<GameStateSnapshot> frames = ReplayService.CurrentReplay.Frames;
		int num = 0;
		for (int i = 0; i < frames.Count; i++)
		{
			GameStateSnapshot gameStateSnapshot = frames[i];
			if (gameStateSnapshot.TurnNumber > num)
			{
				list.Add(new TurnMarker
				{
					TurnNumber = gameStateSnapshot.TurnNumber,
					FrameIndex = i,
					Position = (double)i * 100.0 / (double)(frames.Count - 1),
					IsVillainPhase = (gameStateSnapshot.CurrentPhase == "VillainPhase")
				});
				num = gameStateSnapshot.TurnNumber;
			}
		}
		return list;
	}

	private List<EventMarker> GetEventMarkers()
	{
		return new List<EventMarker>();
	}

	private async Task JumpToFrame(int frameIndex)
	{
		await ReplayService.JumpToFrame(frameIndex);
	}

	private async Task JumpToPreviousTurn()
	{
		int currentTurn = GetCurrentTurn();
		if (currentTurn <= 1)
		{
			await ReplayService.JumpToStart();
			return;
		}
		List<GameStateSnapshot> list = ReplayService.CurrentReplay?.Frames;
		if (list == null)
		{
			return;
		}
		for (int num = ReplayService.CurrentFrameIndex - 1; num >= 0; num--)
		{
			if (list[num].TurnNumber < currentTurn)
			{
				while (num > 0 && list[num - 1].TurnNumber == list[num].TurnNumber)
				{
					num--;
				}
				await ReplayService.JumpToFrame(num);
				return;
			}
		}
		await ReplayService.JumpToStart();
	}

	private async Task JumpToNextTurn()
	{
		int currentTurn = GetCurrentTurn();
		List<GameStateSnapshot> list = ReplayService.CurrentReplay?.Frames;
		if (list == null)
		{
			return;
		}
		for (int i = ReplayService.CurrentFrameIndex + 1; i < list.Count; i++)
		{
			if (list[i].TurnNumber > currentTurn)
			{
				await ReplayService.JumpToFrame(i);
				return;
			}
		}
		await ReplayService.JumpToEnd();
	}

	private string GetCurrentPlayerId()
	{
		GameStateSnapshot? currentFrame = ReplayService.CurrentFrame;
		if (currentFrame != null && currentFrame.Players?.Any() == true)
		{
			if (!string.IsNullOrEmpty(ReplayService.CurrentFrame.ActivePlayerId))
			{
				return ReplayService.CurrentFrame.ActivePlayerId;
			}
			return ReplayService.CurrentFrame.Players.Keys.FirstOrDefault() ?? "";
		}
		return "";
	}

	private void HandleReplayStateChanged()
	{
		InvokeAsync(async () =>
		{
			await LoadFeedbackNotes();
			StateHasChanged();
		});
	}

	private void HandleFrameChanged(GameStateSnapshot frame)
	{
		InvokeAsync((Action)StateHasChanged);
	}

	private void HandleDisplayEventChanged(DisplayEvent? displayEvent)
	{
		InvokeAsync((Action)StateHasChanged);
	}

	private DisplayEvent? GetCurrentDisplayEvent()
	{
		if (ReplayService.CurrentDisplayEvent != null)
		{
			return ReplayService.CurrentDisplayEvent;
		}
		string frameDescription = GetFrameDescription();
		if (string.IsNullOrEmpty(frameDescription))
		{
			return null;
		}
		return new DisplayEvent
		{
			Text = frameDescription,
			Icon = GetEventIcon(),
			Type = "info"
		};
	}

	private async Task HandleFileSelected(InputFileChangeEventArgs e)
	{
		IBrowserFile file = e.File;
		if (file == null)
		{
			return;
		}
		if (file.Size > 52428800)
		{
			ToastService.ShowError("File too large. Maximum size is 50MB.");
			return;
		}
		try
		{
			using Stream stream = file.OpenReadStream(52428800L);
			await ReplayService.LoadReplayFromFile(stream);
		}
		catch (Exception ex)
		{
			ToastService.ShowError("Failed to load replay: " + ex.Message);
		}
	}

	private async Task LoadRecentReplay(string replayId)
	{
		await ReplayService.LoadReplayFromServer(replayId);
	}

	private async Task HandleTimelineChange(ChangeEventArgs e)
	{
		if (int.TryParse(e.Value?.ToString(), out var result))
		{
			await ReplayService.JumpToFrame(result);
		}
	}

	private async Task CloseReplay()
	{
		ReplayService.StopPlayback();
		await OnClose.InvokeAsync();
	}

	private string FormatDate(DateTime date)
	{
		DateTime dateTime = date.ToLocalTime();
		TimeSpan timeSpan = DateTime.Now - dateTime;
		if (timeSpan.TotalMinutes < 60.0)
		{
			return $"{(int)timeSpan.TotalMinutes}m ago";
		}
		if (timeSpan.TotalHours < 24.0)
		{
			return $"{(int)timeSpan.TotalHours}h ago";
		}
		if (timeSpan.TotalDays < 7.0)
		{
			return $"{(int)timeSpan.TotalDays}d ago";
		}
		return dateTime.ToString("MMM d");
	}

	private async Task HandleDisabledAction(PlayerAction action)
	{
		await Task.CompletedTask;
	}

	private async Task HandleDisabledDecision(DecisionResponse response)
	{
		await Task.CompletedTask;
	}

	private async Task HandleDisabledSelection(string id)
	{
		await Task.CompletedTask;
	}

	private async Task HandleDisabledInterrupt(InterruptDecision decision)
	{
		await Task.CompletedTask;
	}

	private async Task HandleDisabledChoice(string id)
	{
		await Task.CompletedTask;
	}

	private async Task HandleDisabledContinue()
	{
		await Task.CompletedTask;
	}

	private async Task HandleDisabledMulligan(List<string> cards)
	{
		await Task.CompletedTask;
	}

	private async Task HandleDisabledAcknowledgment()
	{
		await Task.CompletedTask;
	}

	private async Task HandleDisabledSuggestions()
	{
		await Task.CompletedTask;
	}

	public void Dispose()
	{
		ReplayService.OnReplayStateChanged -= HandleReplayStateChanged;
		ReplayService.OnFrameChanged -= HandleFrameChanged;
		ReplayService.OnDisplayEventChanged -= HandleDisplayEventChanged;
	}
}
