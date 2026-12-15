using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI;
using MarvelChampions.Web.Shared.Contracts;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Game;

public class ControlBar : ComponentBase
{
	public class FoundCard
	{
		public string Id { get; set; } = "";

		public string Name { get; set; } = "";

		public string Location { get; set; } = "";
	}

	public class CardManipulationRequest
	{
		public string CardType { get; set; } = "";

		public string SourceLocation { get; set; } = "";

		public string DestinationLocation { get; set; } = "";

		public string CardId { get; set; } = "";

		public string CardSearchTerm { get; set; } = "";

		public string Action { get; set; } = "move";
	}

	public record GameMessage(string Text, string Type);

	private bool showGameMenu;

	private bool confirmLeave;

	private const string FeedbackSeenKey = "mc_feature_feedback_seen";

	private const string FeedbackShownCountKey = "mc_feature_feedback_shown";

	private bool showFeedbackCallout;

	private bool _isUndoInProgress;

	[Parameter]
	public int TurnNumber { get; set; }

	[Parameter]
	public string CurrentPhase { get; set; } = "";

	[Parameter]
	public bool IsMyTurn { get; set; }

	[Parameter]
	public bool IsDiscardPhase { get; set; }

	[Parameter]
	public bool CanUndo { get; set; }

	[Parameter]
	public string? UndoDescription { get; set; }

	[Parameter]
	public List<GameLogEntryDto> GameLog { get; set; } = new List<GameLogEntryDto>();

	[Parameter]
	public List<AISuggestionDto> AISuggestions { get; set; } = new List<AISuggestionDto>();

	[Parameter]
	public GameMessage? Message { get; set; }

	[Parameter]
	public EventCallback OnEndTurn { get; set; }

	[Parameter]
	public EventCallback OnUndo { get; set; }

	[Parameter]
	public EventCallback OnRequestAI { get; set; }

	[Parameter]
	public EventCallback<AISuggestionDto> OnApplySuggestion { get; set; }

	[Parameter]
	public EventCallback<CardManipulationRequest> OnCardManipulation { get; set; }

	[Parameter]
	public EventCallback OnResetGame { get; set; }

	[Parameter]
	public EventCallback OnSimulateTurn { get; set; }

	[Parameter]
	public bool ShowSimulateTurn { get; set; }

	[Parameter]
	public bool IsSimulating { get; set; }

	[Parameter]
	public EventCallback OnFeedback { get; set; }

	[Parameter]
	public EventCallback OnRulesLookup { get; set; }

	[Parameter]
	public EventCallback OnShowKeyboardGuide { get; set; }

	[Parameter]
	public bool SuppressFeedbackCallout { get; set; }

	private bool ShowGameLog { get; set; }

	private bool ShowAISuggestions { get; set; }

	private bool IsLoadingAISuggestions { get; set; }

	private bool ShowDebugPanel { get; set; }

	private string SelectedCardType { get; set; } = "player";

	private string SourceLocation { get; set; } = "deck";

	private string DestinationLocation { get; set; } = "hand";

	private string CardSearchTerm { get; set; } = "";

	private string SelectedCardId { get; set; } = "";

	private List<FoundCard> FoundCards { get; set; } = new List<FoundCard>();

	private bool IsProcessing { get; set; }

	private string DebugMessage { get; set; } = "";

	private bool DebugSuccess { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	[Inject]
	private IJSRuntime JSRuntime { get; set; }

	[Inject]
	private IWebAssemblyHostEnvironment HostEnvironment { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "control-bar");
		__builder.OpenElement(2, "div");
		__builder.AddAttribute(3, "class", "control-left");
		__builder.OpenElement(4, "span");
		__builder.AddAttribute(5, "class", "turn-badge");
		__builder.AddContent(6, "Turn ");
		__builder.AddContent(7, TurnNumber);
		__builder.CloseElement();
		__builder.AddMarkupContent(8, "\n        ");
		__builder.OpenElement(9, "span");
		__builder.AddAttribute(10, "class", "phase-badge " + GetPhaseClass());
		__builder.AddContent(11, CurrentPhase);
		__builder.CloseElement();
		if (IsMyTurn)
		{
			__builder.AddMarkupContent(12, "<span class=\"your-turn-indicator\">Your Turn</span>");
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(13, "\n\n    ");
		__builder.OpenElement(14, "div");
		__builder.AddAttribute(15, "class", "control-center");
		if (Message != null)
		{
			__builder.OpenElement(16, "div");
			__builder.AddAttribute(17, "class", "game-message " + Message.Type);
			__builder.AddContent(18, Message.Text);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(19, "\n\n    ");
		__builder.OpenElement(20, "div");
		__builder.AddAttribute(21, "class", "control-right");
		__builder.OpenElement(22, "span");
		__builder.AddAttribute(23, "class", "game-menu-wrap");
		__builder.OpenElement(24, "button");
		__builder.AddAttribute(25, "class", "control-btn game-menu-btn");
		__builder.AddAttribute(26, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ToggleGameMenu));
		__builder.AddAttribute(27, "title", "Game menu");
		__builder.OpenComponent<Icon>(28);
		__builder.AddComponentParameter(29, "Name", "more-horizontal");
		__builder.AddComponentParameter(30, "Size", RuntimeHelpers.TypeCheck(14));
		__builder.CloseComponent();
		__builder.CloseElement();
		if (showGameMenu)
		{
			__builder.OpenElement(31, "div");
			__builder.AddAttribute(32, "class", "game-menu-backdrop");
			__builder.AddAttribute(33, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CloseGameMenu));
			__builder.CloseElement();
			__builder.AddMarkupContent(34, "\n                ");
			__builder.OpenElement(35, "div");
			__builder.AddAttribute(36, "class", "game-menu-popover");
			__builder.AddEventStopPropagationAttribute(37, "onclick", value: true);
			if (!confirmLeave)
			{
				__builder.OpenElement(38, "button");
				__builder.AddAttribute(39, "class", "gm-item");
				__builder.AddAttribute(40, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ShowShortcutsFromMenu));
				__builder.AddContent(41, "Keyboard shortcuts");
				__builder.CloseElement();
				__builder.AddMarkupContent(42, "\n                        ");
				__builder.OpenElement(43, "button");
				__builder.AddAttribute(44, "class", "gm-item gm-item--danger");
				__builder.AddAttribute(45, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					confirmLeave = true;
				}));
				__builder.AddContent(46, "Leave game");
				__builder.CloseElement();
			}
			else
			{
				__builder.AddMarkupContent(47, "<div class=\"gm-confirm-text\">Leave this game and return to the home page?</div>\n                        ");
				__builder.OpenElement(48, "div");
				__builder.AddAttribute(49, "class", "gm-confirm-actions");
				__builder.OpenElement(50, "button");
				__builder.AddAttribute(51, "class", "gm-item");
				__builder.AddAttribute(52, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					confirmLeave = false;
				}));
				__builder.AddContent(53, "Cancel");
				__builder.CloseElement();
				__builder.AddMarkupContent(54, "\n                            ");
				__builder.OpenElement(55, "button");
				__builder.AddAttribute(56, "class", "gm-item gm-item--danger");
				__builder.AddAttribute(57, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)LeaveGameFromMenu));
				__builder.AddContent(58, "Leave");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(59, "\n        ");
		__builder.OpenElement(60, "button");
		__builder.AddAttribute(61, "class", "control-btn");
		__builder.AddAttribute(62, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)RulesAction));
		__builder.AddAttribute(63, "title", "Rules reference (RRG)");
		__builder.OpenComponent<Icon>(64);
		__builder.AddComponentParameter(65, "Name", "book-open");
		__builder.AddComponentParameter(66, "Size", RuntimeHelpers.TypeCheck(14));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.AddMarkupContent(67, "\n        ");
		__builder.OpenElement(68, "span");
		__builder.AddAttribute(69, "class", "feedback-btn-wrap");
		__builder.OpenElement(70, "button");
		__builder.AddAttribute(71, "class", "control-btn feedback-btn " + (showFeedbackCallout ? "callout-glow" : ""));
		__builder.AddAttribute(72, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)FeedbackAction));
		__builder.AddAttribute(73, "title", "Send feedback about this moment. Your note is filed with the current game state and marked on the replay.");
		__builder.OpenComponent<Icon>(74);
		__builder.AddComponentParameter(75, "Name", "flag");
		__builder.AddComponentParameter(76, "Size", RuntimeHelpers.TypeCheck(14));
		__builder.CloseComponent();
		__builder.CloseElement();
		if (showFeedbackCallout)
		{
			__builder.OpenElement(77, "div");
			__builder.AddAttribute(78, "class", "feedback-callout");
			__builder.AddMarkupContent(79, "<div class=\"fc-title\">✨ New: in-game feedback</div>\n                    ");
			__builder.AddMarkupContent(80, "<div class=\"fc-body\">\n                        Spot a bug or something odd? Click the flag to send a note —\n                        the game state attaches automatically, and the moment is\n                        marked on your replay.\n                    </div>\n                    ");
			__builder.OpenElement(81, "button");
			__builder.AddAttribute(82, "class", "fc-dismiss");
			__builder.AddAttribute(83, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)DismissFeedbackCallout));
			__builder.AddEventStopPropagationAttribute(84, "onclick", value: true);
			__builder.AddContent(85, "Got it");
			__builder.CloseElement();
			__builder.AddMarkupContent(86, "\n                    <div class=\"fc-arrow\"></div>");
			__builder.CloseElement();
		}
		__builder.CloseElement();
		if (CanUndo)
		{
			__builder.OpenElement(87, "button");
			__builder.AddAttribute(88, "type", "button");
			__builder.AddAttribute(89, "class", "control-btn undo-btn");
			__builder.AddAttribute(90, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)UndoAction));
			__builder.AddEventPreventDefaultAttribute(91, "onclick", value: true);
			__builder.AddEventStopPropagationAttribute(92, "onclick", value: true);
			__builder.AddAttribute(93, "title", GetUndoTooltip());
			__builder.OpenComponent<Icon>(94);
			__builder.AddComponentParameter(95, "Name", "undo-2");
			__builder.AddComponentParameter(96, "Size", RuntimeHelpers.TypeCheck(14));
			__builder.CloseComponent();
			__builder.AddMarkupContent(97, " Undo\n            ");
			__builder.CloseElement();
		}
		if (ShowSimulateTurn)
		{
			__builder.OpenElement(98, "button");
			__builder.AddAttribute(99, "type", "button");
			__builder.AddAttribute(100, "class", "control-btn simulate-btn");
			__builder.AddAttribute(101, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)SimulateTurnAction));
			__builder.AddAttribute(102, "disabled", !IsMyTurn || IsSimulating);
			__builder.AddAttribute(103, "title", "Hand this turn to the AI on a sandbox copy and preview the result before applying.");
			if (IsSimulating)
			{
				__builder.AddMarkupContent(104, "<span class=\"spinner-border spinner-border-sm\" role=\"status\"></span>\n                    ");
				__builder.AddMarkupContent(105, "<span>Simulating…</span>");
			}
			else
			{
				__builder.OpenElement(106, "span");
				__builder.OpenComponent<Icon>(107);
				__builder.AddComponentParameter(108, "Name", "flask-conical");
				__builder.AddComponentParameter(109, "Size", RuntimeHelpers.TypeCheck(14));
				__builder.CloseComponent();
				__builder.AddContent(110, " Simulate Turn");
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		if (HostEnvironment.IsDevelopment())
		{
			__builder.OpenElement(111, "button");
			__builder.AddAttribute(112, "class", "control-btn debug-btn");
			__builder.AddAttribute(113, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ToggleDebugPanel));
			__builder.AddAttribute(114, "title", "Debug Tools");
			__builder.OpenComponent<Icon>(115);
			__builder.AddComponentParameter(116, "Name", "wrench");
			__builder.AddComponentParameter(117, "Size", RuntimeHelpers.TypeCheck(14));
			__builder.CloseComponent();
			__builder.AddMarkupContent(118, " Debug\n            ");
			__builder.CloseElement();
		}
		if (!IsDiscardPhase)
		{
			__builder.OpenElement(119, "button");
			__builder.AddAttribute(120, "class", "control-btn end-turn");
			__builder.AddAttribute(121, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)EndTurn));
			__builder.AddAttribute(122, "disabled", !IsMyTurn);
			__builder.AddAttribute(123, "title", "End Turn");
			__builder.OpenComponent<Icon>(124);
			__builder.AddComponentParameter(125, "Name", "skip-forward");
			__builder.AddComponentParameter(126, "Size", RuntimeHelpers.TypeCheck(14));
			__builder.CloseComponent();
			__builder.AddMarkupContent(127, " End Turn\n            ");
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		if (ShowAISuggestions)
		{
			__builder.OpenElement(128, "div");
			__builder.AddAttribute(129, "class", "ai-suggestions-panel");
			__builder.OpenElement(130, "div");
			__builder.AddAttribute(131, "class", "suggestions-header");
			__builder.AddMarkupContent(132, "<h6>AI Suggestions</h6>\n            ");
			__builder.OpenElement(133, "button");
			__builder.AddAttribute(134, "class", "btn-close btn-close-white btn-sm");
			__builder.AddAttribute(135, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CloseAISuggestions));
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(136, "\n        ");
			__builder.OpenElement(137, "div");
			__builder.AddAttribute(138, "class", "suggestions-content");
			if (IsLoadingAISuggestions)
			{
				__builder.AddMarkupContent(139, "<div class=\"no-suggestions\"><div class=\"spinner-border spinner-border-sm text-warning\" role=\"status\"><span class=\"visually-hidden\">Loading...</span></div>\n                    <span>Analyzing game state...</span></div>");
			}
			else if (AISuggestions.Count == 0)
			{
				__builder.AddMarkupContent(140, "<div class=\"no-suggestions\">No suggestions available for current game state.</div>");
			}
			else
			{
				foreach (AISuggestionDto suggestion in AISuggestions)
				{
					__builder.OpenElement(141, "div");
					__builder.AddAttribute(142, "class", "suggestion-item");
					__builder.AddAttribute(143, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ApplySuggestion(suggestion)));
					__builder.OpenElement(144, "div");
					__builder.AddAttribute(145, "class", "suggestion-action");
					__builder.AddContent(146, suggestion.ActionType);
					__builder.CloseElement();
					__builder.AddMarkupContent(147, "\n                        ");
					__builder.OpenElement(148, "div");
					__builder.AddAttribute(149, "class", "suggestion-desc");
					__builder.AddContent(150, suggestion.Description);
					__builder.CloseElement();
					if (!string.IsNullOrEmpty(suggestion.Reasoning))
					{
						__builder.OpenElement(151, "div");
						__builder.AddAttribute(152, "class", "suggestion-reasoning");
						__builder.AddContent(153, suggestion.Reasoning);
						__builder.CloseElement();
					}
					__builder.OpenElement(154, "div");
					__builder.AddAttribute(155, "class", "suggestion-confidence");
					__builder.OpenElement(156, "div");
					__builder.AddAttribute(157, "class", "confidence-bar");
					__builder.AddAttribute(158, "style", "width: " + suggestion.ConfidenceScore * 100.0 + "%");
					__builder.CloseElement();
					__builder.AddMarkupContent(159, "\n                            ");
					__builder.OpenElement(160, "span");
					__builder.AddContent(161, (suggestion.ConfidenceScore * 100.0).ToString("F0"));
					__builder.AddContent(162, "%");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
				}
			}
			__builder.CloseElement();
			__builder.CloseElement();
		}
		if (ShowDebugPanel)
		{
			__builder.OpenElement(163, "div");
			__builder.AddAttribute(164, "class", "debug-panel");
			__builder.OpenElement(165, "div");
			__builder.AddAttribute(166, "class", "debug-header");
			__builder.AddMarkupContent(167, "<h6>Debug Tools - Card Manipulation</h6>\n            ");
			__builder.OpenElement(168, "button");
			__builder.AddAttribute(169, "class", "btn-close btn-close-white btn-sm");
			__builder.AddAttribute(170, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ToggleDebugPanel));
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(171, "\n        ");
			__builder.OpenElement(172, "div");
			__builder.AddAttribute(173, "class", "debug-content");
			__builder.OpenElement(174, "div");
			__builder.AddAttribute(175, "class", "debug-section");
			__builder.AddMarkupContent(176, "<h6>Move Cards</h6>\n                \n                \n                ");
			__builder.OpenElement(177, "div");
			__builder.AddAttribute(178, "class", "debug-row");
			__builder.AddMarkupContent(179, "<label>Card Type:</label>\n                    ");
			__builder.OpenElement(180, "select");
			__builder.AddAttribute(181, "class", "debug-select");
			__builder.AddAttribute(182, "value", BindConverter.FormatValue(SelectedCardType));
			__builder.AddAttribute(183, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				SelectedCardType = __value;
			}, SelectedCardType));
			__builder.SetUpdatesAttributeName("value");
			__builder.OpenElement(184, "option");
			__builder.AddAttribute(185, "value", "player");
			__builder.AddContent(186, "Player Card");
			__builder.CloseElement();
			__builder.AddMarkupContent(187, "\n                        ");
			__builder.OpenElement(188, "option");
			__builder.AddAttribute(189, "value", "encounter");
			__builder.AddContent(190, "Encounter Card");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(191, "\n\n                \n                ");
			__builder.OpenElement(192, "div");
			__builder.AddAttribute(193, "class", "debug-row");
			__builder.AddMarkupContent(194, "<label>From:</label>\n                    ");
			__builder.OpenElement(195, "select");
			__builder.AddAttribute(196, "class", "debug-select");
			__builder.AddAttribute(197, "value", BindConverter.FormatValue(SourceLocation));
			__builder.AddAttribute(198, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				SourceLocation = __value;
			}, SourceLocation));
			__builder.SetUpdatesAttributeName("value");
			__builder.OpenElement(199, "option");
			__builder.AddAttribute(200, "value", "deck");
			__builder.AddContent(201, "Deck");
			__builder.CloseElement();
			__builder.AddMarkupContent(202, "\n                        ");
			__builder.OpenElement(203, "option");
			__builder.AddAttribute(204, "value", "discard");
			__builder.AddContent(205, "Discard");
			__builder.CloseElement();
			if (SelectedCardType == "player")
			{
				__builder.OpenElement(206, "option");
				__builder.AddAttribute(207, "value", "hand");
				__builder.AddContent(208, "Hand");
				__builder.CloseElement();
				__builder.AddMarkupContent(209, "\n                            ");
				__builder.OpenElement(210, "option");
				__builder.AddAttribute(211, "value", "play");
				__builder.AddContent(212, "In Play");
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(213, "\n\n                \n                ");
			__builder.OpenElement(214, "div");
			__builder.AddAttribute(215, "class", "debug-row");
			__builder.AddMarkupContent(216, "<label>Card Name (partial):</label>\n                    ");
			__builder.OpenElement(217, "input");
			__builder.AddAttribute(218, "type", "text");
			__builder.AddAttribute(219, "class", "debug-input");
			__builder.AddAttribute(220, "placeholder", "e.g., 'Web' for Web-Shooter");
			__builder.AddAttribute(221, "onkeyup", EventCallback.Factory.Create(this, async (KeyboardEventArgs e) =>
			{
				if (e.Key == "Enter")
				{
					await SearchCards();
				}
			}));
			__builder.AddAttribute(222, "value", BindConverter.FormatValue(CardSearchTerm));
			__builder.AddAttribute(223, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				CardSearchTerm = __value;
			}, CardSearchTerm));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.AddMarkupContent(224, "\n                    ");
			__builder.OpenElement(225, "button");
			__builder.AddAttribute(226, "class", "debug-btn-search");
			__builder.AddAttribute(227, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)SearchCards));
			__builder.AddMarkupContent(228, "\n                        Search\n                    ");
			__builder.CloseElement();
			__builder.CloseElement();
			if (FoundCards.Count > 0)
			{
				__builder.OpenElement(229, "div");
				__builder.AddAttribute(230, "class", "debug-card-list");
				__builder.AddMarkupContent(231, "<label>Select Card:</label>\n                        ");
				__builder.OpenElement(232, "select");
				__builder.AddAttribute(233, "class", "debug-select");
				__builder.AddAttribute(234, "value", BindConverter.FormatValue(SelectedCardId));
				__builder.AddAttribute(235, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
				{
					SelectedCardId = __value;
				}, SelectedCardId));
				__builder.SetUpdatesAttributeName("value");
				__builder.OpenElement(236, "option");
				__builder.AddAttribute(237, "value");
				__builder.AddContent(238, "-- Select --");
				__builder.CloseElement();
				foreach (FoundCard foundCard in FoundCards)
				{
					__builder.OpenElement(239, "option");
					__builder.AddAttribute(240, "value", foundCard.Id);
					__builder.AddContent(241, foundCard.Name);
					__builder.AddContent(242, " (");
					__builder.AddContent(243, foundCard.Location);
					__builder.AddContent(244, ")");
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.OpenElement(245, "div");
			__builder.AddAttribute(246, "class", "debug-row");
			__builder.AddMarkupContent(247, "<label>Move To:</label>\n                    ");
			__builder.OpenElement(248, "select");
			__builder.AddAttribute(249, "class", "debug-select");
			__builder.AddAttribute(250, "value", BindConverter.FormatValue(DestinationLocation));
			__builder.AddAttribute(251, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				DestinationLocation = __value;
			}, DestinationLocation));
			__builder.SetUpdatesAttributeName("value");
			if (SelectedCardType == "player")
			{
				__builder.OpenElement(252, "option");
				__builder.AddAttribute(253, "value", "hand");
				__builder.AddContent(254, "Hand");
				__builder.CloseElement();
				__builder.AddMarkupContent(255, "\n                            ");
				__builder.OpenElement(256, "option");
				__builder.AddAttribute(257, "value", "deck-top");
				__builder.AddContent(258, "Top of Deck");
				__builder.CloseElement();
				__builder.AddMarkupContent(259, "\n                            ");
				__builder.OpenElement(260, "option");
				__builder.AddAttribute(261, "value", "deck-bottom");
				__builder.AddContent(262, "Bottom of Deck");
				__builder.CloseElement();
				__builder.AddMarkupContent(263, "\n                            ");
				__builder.OpenElement(264, "option");
				__builder.AddAttribute(265, "value", "discard");
				__builder.AddContent(266, "Discard");
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(267, "option");
				__builder.AddAttribute(268, "value", "deck-top");
				__builder.AddContent(269, "Top of Encounter Deck");
				__builder.CloseElement();
				__builder.AddMarkupContent(270, "\n                            ");
				__builder.OpenElement(271, "option");
				__builder.AddAttribute(272, "value", "deck-bottom");
				__builder.AddContent(273, "Bottom of Encounter Deck");
				__builder.CloseElement();
				__builder.AddMarkupContent(274, "\n                            ");
				__builder.OpenElement(275, "option");
				__builder.AddAttribute(276, "value", "discard");
				__builder.AddContent(277, "Encounter Discard");
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(278, "\n\n                \n                ");
			__builder.OpenElement(279, "div");
			__builder.AddAttribute(280, "class", "debug-row");
			__builder.OpenElement(281, "button");
			__builder.AddAttribute(282, "class", "debug-btn-execute");
			__builder.AddAttribute(283, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)MoveCard));
			__builder.AddAttribute(284, "disabled", IsProcessing || string.IsNullOrEmpty(SelectedCardId));
			if (IsProcessing)
			{
				__builder.AddMarkupContent(285, "<span class=\"spinner-border spinner-border-sm\" role=\"status\"></span>\n                            ");
				__builder.AddMarkupContent(286, "<span>Moving...</span>");
			}
			else
			{
				__builder.AddMarkupContent(287, "<span>Move Card</span>");
			}
			__builder.CloseElement();
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(DebugMessage))
			{
				__builder.OpenElement(288, "div");
				__builder.AddAttribute(289, "class", "debug-message " + (DebugSuccess ? "success" : "error"));
				__builder.AddContent(290, DebugMessage);
				__builder.CloseElement();
			}
			__builder.OpenElement(291, "div");
			__builder.AddAttribute(292, "class", "debug-quick-actions");
			__builder.AddMarkupContent(293, "<h6>Quick Actions</h6>\n                    ");
			__builder.OpenElement(294, "button");
			__builder.AddAttribute(295, "class", "debug-quick-btn");
			__builder.AddAttribute(296, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)DrawSpecificCard));
			__builder.AddContent(297, "Draw Specific Card");
			__builder.CloseElement();
			__builder.AddMarkupContent(298, "\n                    ");
			__builder.OpenElement(299, "button");
			__builder.AddAttribute(300, "class", "debug-quick-btn");
			__builder.AddAttribute(301, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)StackDeck));
			__builder.AddContent(302, "Stack Deck (Cheat)");
			__builder.CloseElement();
			__builder.AddMarkupContent(303, "\n                    ");
			__builder.OpenElement(304, "button");
			__builder.AddAttribute(305, "class", "debug-quick-btn");
			__builder.AddAttribute(306, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ViewAllCards));
			__builder.AddContent(307, "View All Cards");
			__builder.CloseElement();
			__builder.AddMarkupContent(308, "\n                    ");
			__builder.OpenElement(309, "button");
			__builder.AddAttribute(310, "class", "debug-quick-btn reset-btn");
			__builder.AddAttribute(311, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ResetGame));
			__builder.AddContent(312, "Reset Game");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(313, "<style>\n    .control-bar {\n        height: 44px;\n        background: var(--surface-base);\n        border-bottom: 1px solid var(--border-subtle);\n        display: flex;\n        align-items: center;\n        justify-content: space-between;\n        padding: 0 16px;\n        font-family: var(--font-system);\n        flex-shrink: 0;\n    }\n\n    .control-left, .control-right {\n        display: flex;\n        align-items: center;\n        gap: 10px;\n    }\n\n    .control-center {\n        flex: 1;\n        display: flex;\n        justify-content: center;\n    }\n\n    .turn-badge {\n        background: var(--color-success-bg);\n        color: var(--color-success);\n        padding: 4px 12px;\n        border-radius: 100px;\n        font-weight: 500;\n        font-size: 0.8rem;\n    }\n\n    .phase-badge {\n        background: var(--surface-input);\n        color: var(--text-tertiary);\n        padding: 4px 12px;\n        border-radius: 100px;\n        font-size: 0.8rem;\n        font-weight: 500;\n    }\n\n    .phase-player { background: var(--color-success-bg); color: var(--color-success); }\n    .phase-villain { background: var(--color-danger-bg); color: var(--color-danger); }\n    .phase-discard { background: var(--color-purple-bg); color: var(--color-purple); }\n\n    .your-turn-indicator {\n        color: var(--color-info);\n        font-weight: 500;\n        font-size: 0.8rem;\n    }\n\n    /* ── Feedback feature callout ──────────────────────────────────────── */\n    .feedback-btn-wrap { position: relative; display: inline-flex; }\n\n    .game-menu-wrap { position: relative; display: inline-flex; }\n\n    .game-menu-backdrop {\n        position: fixed;\n        inset: 0;\n        z-index: 949; /* just under the popover */\n        background: transparent;\n    }\n\n    /* Opens upward: the control bar sits at the bottom of the viewport. */\n    .game-menu-popover {\n        position: absolute;\n        bottom: calc(100% + 10px);\n        right: 0;\n        min-width: 210px;\n        background: var(--surface-raised);\n        border: 1px solid var(--border-subtle, rgba(255, 255, 255, 0.15));\n        border-radius: 10px;\n        padding: 6px;\n        box-shadow: var(--elev-3);\n        z-index: 950;\n        display: flex;\n        flex-direction: column;\n        gap: 2px;\n        text-align: left;\n        cursor: default;\n    }\n\n    .gm-item {\n        display: block;\n        width: 100%;\n        padding: 9px 12px;\n        background: transparent;\n        border: none;\n        border-radius: 6px;\n        color: var(--text-primary);\n        font-size: 0.88rem;\n        text-align: left;\n        cursor: pointer;\n    }\n\n    .gm-item:hover { background: rgba(255, 255, 255, 0.08); }\n\n    .gm-item--danger { color: var(--color-danger); }\n\n    .gm-confirm-text {\n        padding: 8px 12px 4px;\n        font-size: 0.85rem;\n        color: var(--text-secondary);\n    }\n\n    .gm-confirm-actions { display: flex; gap: 4px; }\n    .gm-confirm-actions .gm-item { text-align: center; }\n\n    .feedback-btn.callout-glow {\n        border-color: rgba(255, 214, 10, 0.6);\n        box-shadow: 0 0 10px rgba(255, 214, 10, 0.35);\n        animation: feedback-glow 1.8s ease-in-out infinite;\n    }\n    @keyframes feedback-glow {\n        0%, 100% { box-shadow: 0 0 6px rgba(255, 214, 10, 0.25); }\n        50%      { box-shadow: 0 0 14px rgba(255, 214, 10, 0.55); }\n    }\n\n    .feedback-callout {\n        position: absolute;\n        bottom: calc(100% + 12px);\n        left: 50%;\n        transform: translateX(-50%);\n        width: 270px;\n        background: var(--surface-raised);\n        border: 1px solid rgba(255, 214, 10, 0.5);\n        border-radius: 12px;\n        padding: 0.75rem 0.9rem;\n        box-shadow: var(--elev-3);\n        z-index: 950;\n        text-align: left;\n        cursor: default;\n    }\n    .feedback-callout .fc-title {\n        font-weight: 700;\n        color: var(--marvel-gold);\n        font-size: 0.85rem;\n        margin-bottom: 0.35rem;\n    }\n    .feedback-callout .fc-body {\n        color: var(--text-secondary);\n        font-size: 0.8rem;\n        line-height: 1.4;\n        margin-bottom: 0.6rem;\n    }\n    .feedback-callout .fc-dismiss {\n        background: rgba(255, 214, 10, 0.14);\n        border: 1px solid rgba(255, 214, 10, 0.5);\n        color: var(--marvel-gold);\n        border-radius: 8px;\n        padding: 0.32rem 0.9rem;\n        font-size: 0.8rem;\n        font-weight: 600;\n        cursor: pointer;\n    }\n    .feedback-callout .fc-dismiss:hover { background: rgba(255, 214, 10, 0.24); }\n    .feedback-callout .fc-arrow {\n        position: absolute;\n        top: 100%;\n        left: 50%;\n        transform: translateX(-50%);\n        border: 7px solid transparent;\n        border-top-color: rgba(255, 214, 10, 0.5);\n    }\n\n    .control-btn {\n        background: var(--surface-input);\n        border: 0.5px solid var(--border-default);\n        color: var(--text-secondary);\n        padding: 7px 14px;\n        border-radius: var(--radius-md);\n        cursor: pointer;\n        transition: all 0.15s ease;\n        font-size: 0.82rem;\n        font-family: var(--font-text);\n        font-weight: 500;\n    }\n\n    .control-btn:hover:not(:disabled) {\n        background: var(--surface-active);\n        color: var(--text-primary);\n    }\n\n    .control-btn:disabled {\n        opacity: 0.4;\n        cursor: not-allowed;\n    }\n\n    .control-btn.end-turn {\n        background: #f5f5f7;\n        border: none;\n        color: #161618;\n        padding: 6px 20px;\n        font-size: 0.85rem;\n        font-weight: 600;\n        min-width: 100px;\n        border-radius: var(--radius-md);\n    }\n\n    .control-btn.end-turn:hover:not(:disabled) {\n        background: #e5e5e7;\n    }\n\n    .control-btn.end-turn:disabled {\n        background: var(--surface-input);\n        border: none;\n        color: var(--text-quaternary);\n    }\n\n    .control-btn.confirm-discard {\n        background: var(--color-success-bg);\n        border-color: var(--color-success-border);\n        color: var(--color-success);\n    }\n\n    .control-btn.confirm-discard:hover {\n        background: rgba(52, 199, 89, 0.2);\n    }\n\n    .game-message {\n        padding: 6px 14px;\n        border-radius: var(--radius-md);\n        font-size: 0.82rem;\n        font-weight: 500;\n    }\n\n    .game-message.info { background: var(--color-info-bg); color: var(--color-info); }\n    .game-message.warning { background: var(--color-warning-bg); color: var(--color-warning); }\n    .game-message.error { background: var(--color-danger-bg); color: var(--color-danger); }\n\n    .game-log-panel, .ai-suggestions-panel {\n        position: fixed;\n        bottom: 290px;\n        right: 20px;\n        width: 380px;\n        max-height: 400px;\n        background: var(--surface-base);\n        backdrop-filter: blur(20px);\n        -webkit-backdrop-filter: blur(20px);\n        border: 0.5px solid var(--border-default);\n        border-radius: var(--radius-lg);\n        z-index: 999;\n        box-shadow: var(--shadow-panel);\n        animation: ctrlSlideUp 0.25s ease-out;\n    }\n\n    .log-header, .suggestions-header {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        padding: 14px 18px;\n        border-bottom: 0.5px solid var(--border-default);\n    }\n\n    .log-header h6, .suggestions-header h6 {\n        margin: 0;\n        color: var(--text-primary);\n        font-weight: 600;\n        font-size: 0.9rem;\n    }\n\n    .log-content, .suggestions-content {\n        max-height: 340px;\n        overflow-y: auto;\n        padding: 8px;\n    }\n\n    .log-entry {\n        padding: 6px 10px;\n        border-bottom: 0.5px solid var(--border-subtle);\n        font-size: 0.82rem;\n        font-family: var(--font-text);\n    }\n\n    .log-turn { color: var(--text-quaternary); }\n    .log-phase { color: var(--color-info); }\n    .log-message { color: var(--text-secondary); }\n    .log-damage .log-message { color: var(--color-danger); }\n    .log-heal .log-message { color: var(--color-success); }\n    .log-thwart .log-message { color: var(--color-warning); }\n    .log-card .log-message { color: var(--color-purple); }\n\n    .no-log, .no-suggestions {\n        padding: 20px;\n        text-align: center;\n        color: var(--text-quaternary);\n    }\n\n    .suggestion-item {\n        padding: 12px;\n        background: var(--surface-input);\n        border-radius: var(--radius-md);\n        margin-bottom: 6px;\n        cursor: pointer;\n        transition: background 0.15s;\n    }\n\n    .suggestion-item:hover {\n        background: var(--surface-active);\n    }\n\n    .suggestion-action {\n        font-weight: 600;\n        color: var(--color-info);\n        margin-bottom: 4px;\n        font-size: 0.85rem;\n    }\n\n    .suggestion-desc {\n        color: var(--text-secondary);\n        font-size: 0.82rem;\n        margin-bottom: 8px;\n    }\n\n    .suggestion-reasoning {\n        color: var(--text-tertiary);\n        font-size: 0.8rem;\n        font-style: italic;\n        margin-bottom: 8px;\n    }\n\n    .suggestion-confidence {\n        display: flex;\n        align-items: center;\n        gap: 8px;\n    }\n\n    .confidence-bar {\n        height: 3px;\n        background: var(--color-success);\n        border-radius: 2px;\n        flex: 1;\n    }\n\n    .suggestion-confidence span {\n        color: var(--text-quaternary);\n        font-size: 0.75rem;\n    }\n\n    @keyframes ctrlSlideUp {\n        from { opacity: 0; transform: translateY(12px) scale(0.98); }\n        to { opacity: 1; transform: none; }\n    }\n\n    /* Debug Panel Styles */\n    .debug-panel {\n        position: fixed;\n        bottom: 60px;\n        right: 10px;\n        width: 400px;\n        max-height: 500px;\n        background: var(--surface-base);\n        backdrop-filter: blur(20px);\n        -webkit-backdrop-filter: blur(20px);\n        border: 0.5px solid var(--border-default);\n        border-radius: var(--radius-lg);\n        box-shadow: var(--shadow-panel);\n        z-index: 1000;\n        animation: ctrlSlideUp 0.25s ease-out;\n    }\n\n    .debug-header {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        padding: 14px 18px;\n        border-bottom: 0.5px solid var(--border-default);\n    }\n\n    .debug-header h6 {\n        margin: 0;\n        color: var(--color-info);\n        font-size: 0.9rem;\n        font-weight: 600;\n    }\n\n    .debug-content {\n        padding: 16px;\n        max-height: 400px;\n        overflow-y: auto;\n    }\n\n    .debug-section {\n        margin-bottom: 16px;\n    }\n\n    .debug-section h6 {\n        color: var(--text-tertiary);\n        font-size: 0.8rem;\n        margin-bottom: 12px;\n        font-weight: 500;\n    }\n\n    .debug-input-group {\n        display: flex;\n        gap: 8px;\n        margin-bottom: 8px;\n    }\n\n    .debug-input {\n        flex: 1;\n        background: var(--surface-input);\n        border: 0.5px solid var(--border-default);\n        color: var(--text-primary);\n        padding: 8px 12px;\n        border-radius: var(--radius-md);\n        font-size: 0.85rem;\n        font-family: var(--font-text);\n        outline: none;\n    }\n\n    .debug-input:focus {\n        border-color: rgba(100, 160, 255, 0.4);\n        box-shadow: 0 0 0 3px rgba(100, 160, 255, 0.1);\n    }\n\n    .debug-btn-add {\n        background: var(--color-success-bg);\n        color: var(--color-success);\n        border: 0.5px solid var(--color-success-border);\n        padding: 8px 16px;\n        border-radius: var(--radius-md);\n        font-size: 0.85rem;\n        cursor: pointer;\n        display: flex;\n        align-items: center;\n        gap: 6px;\n        transition: background 0.15s;\n    }\n\n    .debug-btn-add:hover:not(:disabled) {\n        background: rgba(52, 199, 89, 0.2);\n    }\n\n    .debug-btn-add:disabled {\n        opacity: 0.4;\n        cursor: not-allowed;\n    }\n\n    .debug-message {\n        padding: 8px 12px;\n        border-radius: var(--radius-md);\n        font-size: 0.82rem;\n        margin-top: 8px;\n    }\n\n    .debug-message.success {\n        background: var(--color-success-bg);\n        border: 0.5px solid var(--color-success-border);\n        color: var(--color-success);\n    }\n\n    .debug-message.error {\n        background: var(--color-danger-bg);\n        border: 0.5px solid var(--color-danger-border);\n        color: var(--color-danger);\n    }\n\n    .debug-hint {\n        color: var(--text-quaternary);\n        font-size: 0.78rem;\n        margin-top: 12px;\n    }\n\n    .debug-card-id {\n        color: var(--color-info);\n        cursor: pointer;\n        text-decoration: underline;\n        margin: 0 4px;\n    }\n\n    .debug-card-id:hover {\n        color: rgba(100, 160, 255, 1);\n    }\n\n    .debug-btn {\n        background: var(--surface-input);\n        transition: background 0.15s;\n    }\n\n    .debug-btn:hover {\n        background: var(--surface-active);\n    }\n\n    .debug-row {\n        display: flex;\n        align-items: center;\n        gap: 10px;\n        margin-bottom: 12px;\n    }\n\n    .debug-row label {\n        color: var(--text-tertiary);\n        font-size: 0.82rem;\n        min-width: 120px;\n    }\n\n    .debug-select {\n        flex: 1;\n        background: var(--surface-input);\n        border: 0.5px solid var(--border-default);\n        color: var(--text-primary);\n        padding: 6px 10px;\n        border-radius: var(--radius-md);\n        font-size: 0.85rem;\n        font-family: var(--font-text);\n    }\n\n    .debug-select:focus {\n        outline: none;\n        border-color: rgba(100, 160, 255, 0.4);\n        box-shadow: 0 0 0 3px rgba(100, 160, 255, 0.1);\n    }\n\n    .debug-btn-search {\n        background: var(--surface-input);\n        color: var(--text-secondary);\n        border: 0.5px solid var(--border-default);\n        padding: 6px 12px;\n        border-radius: var(--radius-md);\n        cursor: pointer;\n        font-size: 0.82rem;\n        transition: all 0.15s;\n    }\n\n    .debug-btn-search:hover {\n        background: var(--surface-active);\n    }\n\n    .debug-card-list {\n        background: var(--surface-input);\n        border: 0.5px solid var(--border-default);\n        border-radius: var(--radius-md);\n        padding: 10px;\n        margin-bottom: 12px;\n    }\n\n    .debug-card-list label {\n        display: block;\n        margin-bottom: 6px;\n        color: var(--text-tertiary);\n        font-size: 0.82rem;\n    }\n\n    .debug-btn-execute {\n        background: var(--color-success-bg);\n        color: var(--color-success);\n        border: 0.5px solid var(--color-success-border);\n        padding: 10px 20px;\n        border-radius: var(--radius-md);\n        font-size: 0.9rem;\n        cursor: pointer;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        gap: 8px;\n        width: 100%;\n        transition: background 0.15s;\n        font-weight: 500;\n    }\n\n    .debug-btn-execute:hover:not(:disabled) {\n        background: rgba(52, 199, 89, 0.2);\n    }\n\n    .debug-btn-execute:disabled {\n        opacity: 0.4;\n        cursor: not-allowed;\n    }\n\n    .debug-quick-actions {\n        margin-top: 20px;\n        padding-top: 16px;\n        border-top: 0.5px solid var(--border-default);\n    }\n\n    .debug-quick-actions h6 {\n        color: var(--text-tertiary);\n        font-size: 0.8rem;\n        margin-bottom: 10px;\n    }\n\n    .debug-quick-btn {\n        background: var(--surface-input);\n        color: var(--text-secondary);\n        border: 0.5px solid var(--border-default);\n        padding: 7px 12px;\n        border-radius: var(--radius-md);\n        cursor: pointer;\n        font-size: 0.82rem;\n        margin-right: 6px;\n        margin-bottom: 6px;\n        transition: all 0.15s;\n    }\n\n    .debug-quick-btn:hover {\n        background: var(--surface-active);\n        color: var(--text-primary);\n    }\n\n    .debug-quick-btn.reset-btn {\n        background: var(--color-danger-bg);\n        border-color: var(--color-danger-border);\n        color: var(--color-danger);\n    }\n\n    .debug-quick-btn.reset-btn:hover {\n        background: rgba(255, 69, 58, 0.2);\n    }\n</style>");
	}

	private void ToggleGameMenu()
	{
		showGameMenu = !showGameMenu;
		confirmLeave = false;
	}

	public void CloseGameMenu()
	{
		if (showGameMenu)
		{
			showGameMenu = false;
			confirmLeave = false;
			StateHasChanged();
		}
	}

	private async Task ShowShortcutsFromMenu()
	{
		showGameMenu = false;
		await OnShowKeyboardGuide.InvokeAsync();
	}

	private void LeaveGameFromMenu()
	{
		showGameMenu = false;
		confirmLeave = false;
		Navigation.NavigateTo("/");
	}

	private async Task FeedbackAction()
	{
		if (showFeedbackCallout)
		{
			await DismissFeedbackCallout();
		}
		if (OnFeedback.HasDelegate)
		{
			await OnFeedback.InvokeAsync();
		}
	}

	private async Task RulesAction()
	{
		await JSRuntime.InvokeVoidAsync("open", "/docs/rules-reference.pdf", "_blank");
		if (OnRulesLookup.HasDelegate)
		{
			await OnRulesLookup.InvokeAsync();
		}
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		if (!firstRender || SuppressFeedbackCallout)
		{
			return;
		}
		try
		{
			if (!(await JSRuntimeExtensions.InvokeAsync<string>(JSRuntime, "localStorage.getItem", new object[1] { "mc_feature_feedback_seen" }) == "true"))
			{
				int.TryParse(await JSRuntimeExtensions.InvokeAsync<string>(JSRuntime, "localStorage.getItem", new object[1] { "mc_feature_feedback_shown" }), out var result);
				if (result >= 3)
				{
					await JSRuntime.InvokeVoidAsync("localStorage.setItem", "mc_feature_feedback_seen", "true");
					return;
				}
				await JSRuntime.InvokeVoidAsync("localStorage.setItem", "mc_feature_feedback_shown", (result + 1).ToString());
				await Task.Delay(2500);
				showFeedbackCallout = true;
				StateHasChanged();
			}
		}
		catch
		{
		}
	}

	private async Task DismissFeedbackCallout()
	{
		showFeedbackCallout = false;
		try
		{
			await JSRuntime.InvokeVoidAsync("localStorage.setItem", "mc_feature_feedback_seen", "true");
		}
		catch
		{
		}
	}

	private void ToggleGameLog()
	{
		ShowGameLog = !ShowGameLog;
		if (ShowGameLog)
		{
			ShowAISuggestions = false;
		}
	}

	private async Task RequestAISuggestions()
	{
		ShowAISuggestions = true;
		ShowGameLog = false;
		IsLoadingAISuggestions = true;
		if (OnRequestAI.HasDelegate)
		{
			await OnRequestAI.InvokeAsync();
		}
	}

	private void CloseAISuggestions()
	{
		ShowAISuggestions = false;
		IsLoadingAISuggestions = false;
	}

	public void UpdateSuggestions(List<AISuggestionDto> suggestions)
	{
		AISuggestions = suggestions ?? new List<AISuggestionDto>();
		IsLoadingAISuggestions = false;
		StateHasChanged();
	}

	private async Task EndTurn()
	{
		if (OnEndTurn.HasDelegate)
		{
			await OnEndTurn.InvokeAsync();
		}
	}

	private async Task SimulateTurnAction()
	{
		if (!IsSimulating && OnSimulateTurn.HasDelegate)
		{
			await OnSimulateTurn.InvokeAsync();
		}
	}

	private async Task UndoAction()
	{
		Console.WriteLine("[ControlBar] UndoAction called");
		if (_isUndoInProgress)
		{
			Console.WriteLine("[ControlBar] UndoAction already in progress, ignoring");
			return;
		}
		_isUndoInProgress = true;
		try
		{
			if (OnUndo.HasDelegate)
			{
				Console.WriteLine("[ControlBar] Invoking OnUndo delegate");
				await OnUndo.InvokeAsync();
				Console.WriteLine("[ControlBar] OnUndo delegate completed");
			}
		}
		catch (Exception value)
		{
			Console.WriteLine($"[ControlBar] UndoAction exception: {value}");
		}
		finally
		{
			await Task.Delay(500);
			_isUndoInProgress = false;
		}
	}

	private string GetUndoTooltip()
	{
		if (!string.IsNullOrEmpty(UndoDescription))
		{
			return "Undo: " + UndoDescription;
		}
		return "Undo last action";
	}

	private async Task ApplySuggestion(AISuggestionDto suggestion)
	{
		if (OnApplySuggestion.HasDelegate)
		{
			await OnApplySuggestion.InvokeAsync(suggestion);
		}
	}

	private string GetPhaseClass()
	{
		return CurrentPhase switch
		{
			"Player Phase" => "phase-player",
			"Villain Phase" => "phase-villain",
			"Discard Phase" => "phase-discard",
			_ => "",
		};
	}

	private string GetLogClass(string actionType)
	{
		return actionType switch
		{
			"Damage" => "log-damage",
			"Heal" => "log-heal",
			"Thwart" => "log-thwart",
			"CardPlayed" => "log-card",
			_ => "",
		};
	}

	private void ToggleDebugPanel()
	{
		ShowDebugPanel = !ShowDebugPanel;
		if (ShowDebugPanel)
		{
			ShowGameLog = false;
			ShowAISuggestions = false;
		}
		DebugMessage = "";
		FoundCards.Clear();
	}

	private async Task SearchCards()
	{
		if (string.IsNullOrWhiteSpace(CardSearchTerm))
		{
			DebugMessage = "Please enter a search term";
			DebugSuccess = false;
			return;
		}
		IsProcessing = true;
		try
		{
			CardManipulationRequest arg = new CardManipulationRequest
			{
				CardType = SelectedCardType,
				SourceLocation = SourceLocation,
				CardSearchTerm = CardSearchTerm,
				Action = "search"
			};
			if (OnCardManipulation.HasDelegate)
			{
				await OnCardManipulation.InvokeAsync(arg);
			}
		}
		finally
		{
			IsProcessing = false;
		}
	}

	private async Task MoveCard()
	{
		if (string.IsNullOrEmpty(SelectedCardId))
		{
			DebugMessage = "Please select a card to move";
			DebugSuccess = false;
			return;
		}
		IsProcessing = true;
		try
		{
			CardManipulationRequest arg = new CardManipulationRequest
			{
				CardType = SelectedCardType,
				SourceLocation = SourceLocation,
				DestinationLocation = DestinationLocation,
				CardId = SelectedCardId,
				Action = "move"
			};
			if (OnCardManipulation.HasDelegate)
			{
				await OnCardManipulation.InvokeAsync(arg);
				DebugMessage = "Card moved successfully";
				DebugSuccess = true;
				FoundCards.Clear();
				SelectedCardId = "";
			}
		}
		catch (Exception ex)
		{
			DebugMessage = "Failed to move card: " + ex.Message;
			DebugSuccess = false;
		}
		finally
		{
			IsProcessing = false;
		}
	}

	private async Task DrawSpecificCard()
	{
		CardManipulationRequest arg = new CardManipulationRequest
		{
			Action = "draw-specific"
		};
		if (OnCardManipulation.HasDelegate)
		{
			await OnCardManipulation.InvokeAsync(arg);
		}
	}

	private async Task StackDeck()
	{
		CardManipulationRequest arg = new CardManipulationRequest
		{
			Action = "stack-deck"
		};
		if (OnCardManipulation.HasDelegate)
		{
			await OnCardManipulation.InvokeAsync(arg);
		}
	}

	private async Task ViewAllCards()
	{
		CardManipulationRequest arg = new CardManipulationRequest
		{
			Action = "view-all"
		};
		if (OnCardManipulation.HasDelegate)
		{
			await OnCardManipulation.InvokeAsync(arg);
		}
	}

	private async Task ResetGame()
	{
		if (OnResetGame.HasDelegate)
		{
			await OnResetGame.InvokeAsync();
		}
		ShowDebugPanel = false;
	}

	public void UpdateFoundCards(List<FoundCard> cards)
	{
		FoundCards = cards ?? new List<FoundCard>();
		IsProcessing = false;
		StateHasChanged();
	}

	public void ShowDebugMessage(string message, bool success)
	{
		DebugMessage = message;
		DebugSuccess = success;
		IsProcessing = false;
		StateHasChanged();
	}
}
