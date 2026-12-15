using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components;

public class DebugDeckViewer : ComponentBase
{
	private enum TabType
	{
		EncounterDeck,
		EncounterDiscard,
		PlayerDeck,
		PlayerDiscard
	}

	public class DebugCommand
	{
		public string CommandType { get; set; } = "";

		public string SourceDeck { get; set; } = "";

		public int SourceIndex { get; set; }

		public int TargetPosition { get; set; }

		public string? CardName { get; set; }

		public bool Reveal { get; set; } = true;

		public Guid? CardUniqueId { get; set; }
	}

	private record FilteredCard(CardDto Card, int OriginalIndex);

	private bool isCollapsed = true;

	private CardDto? selectedCard;

	private CardDto? hoveredCard;

	private int selectedIndex = -1;

	private TabType activeTab;

	private bool showContextMenu;

	private string searchText = "";

	private string filterType = "";

	private string stoneToDiscard = "";

	[Parameter]
	public GameStateSnapshot? GameState { get; set; }

	[Parameter]
	public PlayerStateDto? PlayerState { get; set; }

	[Parameter]
	public EventCallback<DebugCommand> OnDebugCommand { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "debug-deck-viewer " + (isCollapsed ? "collapsed" : "expanded"));
		__builder.OpenElement(2, "button");
		__builder.AddAttribute(3, "class", "toggle-button");
		__builder.AddAttribute(4, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ToggleCollapse));
		__builder.AddAttribute(5, "title", "Debug Deck Viewer");
		if (isCollapsed)
		{
			__builder.AddMarkupContent(6, "<span>\ud83d\udd0d</span>");
		}
		else
		{
			__builder.AddMarkupContent(7, "<span>✖</span>");
		}
		__builder.CloseElement();
		if (!isCollapsed)
		{
			__builder.OpenElement(8, "div");
			__builder.AddAttribute(9, "class", "debug-header");
			__builder.AddMarkupContent(10, "<h3>Debug Deck Viewer</h3>\n            ");
			__builder.OpenElement(11, "button");
			__builder.AddAttribute(12, "class", "debug-btn play-btn gift-btn");
			__builder.AddAttribute(13, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)PlayNextGift));
			__builder.AddAttribute(14, "title", "Hercules: put the top card of the Gift deck into play");
			__builder.AddMarkupContent(15, "<span class=\"btn-icon\">\ud83c\udf81</span> Play Next Gift\n            ");
			__builder.CloseElement();
			__builder.AddMarkupContent(16, "\n            ");
			__builder.OpenElement(17, "button");
			__builder.AddAttribute(18, "class", "debug-btn play-btn");
			__builder.AddAttribute(19, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)AddAccelerationToken));
			__builder.AddAttribute(20, "title", "Add an acceleration token to the main scheme (as when the encounter deck empties)");
			__builder.AddMarkupContent(21, "<span class=\"btn-icon\">⏫</span> Add Acceleration\n            ");
			__builder.CloseElement();
			__builder.AddMarkupContent(22, "\n            ");
			__builder.OpenElement(23, "button");
			__builder.AddAttribute(24, "class", "debug-btn play-btn");
			__builder.AddAttribute(25, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)AddCharmCounter));
			__builder.AddAttribute(26, "title", "Enchantress: place 1 charm counter on your Enchantment card (flips Hypnotic Gaze at 5)");
			__builder.AddMarkupContent(27, "<span class=\"btn-icon\">\ud83d\udc9a</span> Add Charm\n            ");
			__builder.CloseElement();
			__builder.AddMarkupContent(28, "\n            ");
			__builder.OpenElement(29, "button");
			__builder.AddAttribute(30, "class", "debug-btn play-btn");
			__builder.AddAttribute(31, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)FlipEnchantment));
			__builder.AddAttribute(32, "title", "Enchantress: immediately flip Hypnotic Gaze to its Trance side");
			__builder.AddMarkupContent(33, "<span class=\"btn-icon\">\ud83d\udd04</span> Flip Gaze\n            ");
			__builder.CloseElement();
			__builder.AddMarkupContent(34, "\n            ");
			__builder.OpenElement(35, "button");
			__builder.AddAttribute(36, "class", "debug-btn play-btn");
			__builder.AddAttribute(37, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)AdvanceStryfesGrasp));
			__builder.AddAttribute(38, "title", "Stryfe: defeat Stryfe's Grasp — flips it to Living Bomb (threat carries over) and advances the main scheme");
			__builder.AddMarkupContent(39, "<span class=\"btn-icon\">\ud83d\udca3</span> Advance Grasp\n            ");
			__builder.CloseElement();
			__builder.AddMarkupContent(40, "\n            ");
			__builder.OpenElement(41, "button");
			__builder.AddAttribute(42, "class", "debug-btn play-btn");
			__builder.AddAttribute(43, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)AddGrowthCounter));
			__builder.AddAttribute(44, "title", "Growing Strong: place 1 growth counter on Atlas (+2 hit points each; 10 loses the game while Grow Invulnerable is out)");
			__builder.AddMarkupContent(45, "<span class=\"btn-icon\">\ud83d\udcc8</span> Add Growth\n            ");
			__builder.CloseElement();
			__builder.AddMarkupContent(46, "\n            ");
			__builder.OpenElement(47, "span");
			__builder.AddAttribute(48, "class", "stone-discard-group");
			__builder.AddAttribute(49, "title", "Thanos: discard a card from the infinity stone deck (game log shows what's left)");
			__builder.OpenElement(50, "select");
			__builder.AddAttribute(51, "class", "stone-select");
			__builder.AddAttribute(52, "value", BindConverter.FormatValue(stoneToDiscard));
			__builder.AddAttribute(53, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				stoneToDiscard = __value;
			}, stoneToDiscard));
			__builder.SetUpdatesAttributeName("value");
			__builder.OpenElement(54, "option");
			__builder.AddAttribute(55, "value");
			__builder.AddContent(56, "Top stone");
			__builder.CloseElement();
			__builder.AddMarkupContent(57, "\n                    ");
			__builder.OpenElement(58, "option");
			__builder.AddContent(59, "Mind Stone");
			__builder.CloseElement();
			__builder.AddMarkupContent(60, "\n                    ");
			__builder.OpenElement(61, "option");
			__builder.AddContent(62, "Power Stone");
			__builder.CloseElement();
			__builder.AddMarkupContent(63, "\n                    ");
			__builder.OpenElement(64, "option");
			__builder.AddContent(65, "Reality Stone");
			__builder.CloseElement();
			__builder.AddMarkupContent(66, "\n                    ");
			__builder.OpenElement(67, "option");
			__builder.AddContent(68, "Soul Stone");
			__builder.CloseElement();
			__builder.AddMarkupContent(69, "\n                    ");
			__builder.OpenElement(70, "option");
			__builder.AddContent(71, "Space Stone");
			__builder.CloseElement();
			__builder.AddMarkupContent(72, "\n                    ");
			__builder.OpenElement(73, "option");
			__builder.AddContent(74, "Time Stone");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(75, "\n                ");
			__builder.OpenElement(76, "button");
			__builder.AddAttribute(77, "class", "debug-btn play-btn");
			__builder.AddAttribute(78, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)DiscardInfinityStone));
			__builder.AddMarkupContent(79, "<span class=\"btn-icon\">\ud83d\udc8e</span> Discard Stone\n                ");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenElement(80, "div");
			__builder.AddAttribute(81, "class", "tab-navigation");
			__builder.OpenElement(82, "button");
			__builder.AddAttribute(83, "class", "tab-btn " + ((activeTab == TabType.EncounterDeck) ? "active" : ""));
			__builder.AddAttribute(84, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				SetActiveTab(TabType.EncounterDeck);
			}));
			__builder.AddMarkupContent(85, "<span class=\"tab-icon\">⚔\ufe0f</span>\n                ");
			__builder.AddMarkupContent(86, "<span class=\"tab-label\">Encounter</span>\n                ");
			__builder.OpenElement(87, "span");
			__builder.AddAttribute(88, "class", "tab-count");
			__builder.AddContent(89, (GameState?.EncounterDeck?.Count).GetValueOrDefault());
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(90, "\n            ");
			__builder.OpenElement(91, "button");
			__builder.AddAttribute(92, "class", "tab-btn " + ((activeTab == TabType.EncounterDiscard) ? "active" : ""));
			__builder.AddAttribute(93, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				SetActiveTab(TabType.EncounterDiscard);
			}));
			__builder.AddMarkupContent(94, "<span class=\"tab-icon\">\ud83d\uddd1\ufe0f</span>\n                ");
			__builder.AddMarkupContent(95, "<span class=\"tab-label\">Enc. Discard</span>\n                ");
			__builder.OpenElement(96, "span");
			__builder.AddAttribute(97, "class", "tab-count");
			__builder.AddContent(98, (GameState?.EncounterDiscard?.Count).GetValueOrDefault());
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(99, "\n            ");
			__builder.OpenElement(100, "button");
			__builder.AddAttribute(101, "class", "tab-btn " + ((activeTab == TabType.PlayerDeck) ? "active" : ""));
			__builder.AddAttribute(102, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				SetActiveTab(TabType.PlayerDeck);
			}));
			__builder.AddMarkupContent(103, "<span class=\"tab-icon\">\ud83c\udccf</span>\n                ");
			__builder.AddMarkupContent(104, "<span class=\"tab-label\">Player</span>\n                ");
			__builder.OpenElement(105, "span");
			__builder.AddAttribute(106, "class", "tab-count");
			__builder.AddContent(107, (PlayerState?.Deck?.Count).GetValueOrDefault());
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(108, "\n            ");
			__builder.OpenElement(109, "button");
			__builder.AddAttribute(110, "class", "tab-btn " + ((activeTab == TabType.PlayerDiscard) ? "active" : ""));
			__builder.AddAttribute(111, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				SetActiveTab(TabType.PlayerDiscard);
			}));
			__builder.AddMarkupContent(112, "<span class=\"tab-icon\">\ud83d\udce4</span>\n                ");
			__builder.AddMarkupContent(113, "<span class=\"tab-label\">Ply. Discard</span>\n                ");
			__builder.OpenElement(114, "span");
			__builder.AddAttribute(115, "class", "tab-count");
			__builder.AddContent(116, (PlayerState?.DiscardPile?.Count).GetValueOrDefault());
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.OpenElement(117, "div");
			__builder.AddAttribute(118, "class", "search-bar");
			__builder.OpenElement(119, "input");
			__builder.AddAttribute(120, "type", "text");
			__builder.AddAttribute(121, "placeholder", "Search cards...");
			__builder.AddAttribute(122, "class", "search-input");
			__builder.AddAttribute(123, "value", BindConverter.FormatValue(searchText));
			__builder.AddAttribute(124, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				searchText = __value;
			}, searchText));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(searchText))
			{
				__builder.OpenElement(125, "button");
				__builder.AddAttribute(126, "class", "clear-search");
				__builder.AddAttribute(127, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ClearSearch));
				__builder.AddMarkupContent(128, "✕");
				__builder.CloseElement();
			}
			__builder.OpenElement(129, "select");
			__builder.AddAttribute(130, "class", "filter-select");
			__builder.AddAttribute(131, "value", BindConverter.FormatValue(filterType));
			__builder.AddAttribute(132, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
			{
				filterType = __value;
			}, filterType));
			__builder.SetUpdatesAttributeName("value");
			__builder.OpenElement(133, "option");
			__builder.AddAttribute(134, "value");
			__builder.AddContent(135, "All Types");
			__builder.CloseElement();
			__builder.AddMarkupContent(136, "\n                ");
			__builder.OpenElement(137, "option");
			__builder.AddAttribute(138, "value", "Minion");
			__builder.AddContent(139, "Minion");
			__builder.CloseElement();
			__builder.AddMarkupContent(140, "\n                ");
			__builder.OpenElement(141, "option");
			__builder.AddAttribute(142, "value", "Treachery");
			__builder.AddContent(143, "Treachery");
			__builder.CloseElement();
			__builder.AddMarkupContent(144, "\n                ");
			__builder.OpenElement(145, "option");
			__builder.AddAttribute(146, "value", "Side Scheme");
			__builder.AddContent(147, "Side Scheme");
			__builder.CloseElement();
			__builder.AddMarkupContent(148, "\n                ");
			__builder.OpenElement(149, "option");
			__builder.AddAttribute(150, "value", "Attachment");
			__builder.AddContent(151, "Attachment");
			__builder.CloseElement();
			__builder.AddMarkupContent(152, "\n                ");
			__builder.OpenElement(153, "option");
			__builder.AddAttribute(154, "value", "Ally");
			__builder.AddContent(155, "Ally");
			__builder.CloseElement();
			__builder.AddMarkupContent(156, "\n                ");
			__builder.OpenElement(157, "option");
			__builder.AddAttribute(158, "value", "Event");
			__builder.AddContent(159, "Event");
			__builder.CloseElement();
			__builder.AddMarkupContent(160, "\n                ");
			__builder.OpenElement(161, "option");
			__builder.AddAttribute(162, "value", "Support");
			__builder.AddContent(163, "Support");
			__builder.CloseElement();
			__builder.AddMarkupContent(164, "\n                ");
			__builder.OpenElement(165, "option");
			__builder.AddAttribute(166, "value", "Upgrade");
			__builder.AddContent(167, "Upgrade");
			__builder.CloseElement();
			__builder.AddMarkupContent(168, "\n                ");
			__builder.OpenElement(169, "option");
			__builder.AddAttribute(170, "value", "Resource");
			__builder.AddContent(171, "Resource");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			if (selectedCard != null && showContextMenu)
			{
				__builder.OpenElement(172, "div");
				__builder.AddAttribute(173, "class", "debug-context-menu");
				__builder.OpenElement(174, "div");
				__builder.AddAttribute(175, "class", "context-header");
				__builder.OpenElement(176, "h5");
				__builder.AddContent(177, selectedCard.Name);
				__builder.CloseElement();
				__builder.AddMarkupContent(178, "\n                    ");
				__builder.OpenElement(179, "span");
				__builder.AddAttribute(180, "class", "card-type-badge");
				__builder.AddContent(181, selectedCard.Type);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(182, "\n                ");
				__builder.OpenElement(183, "div");
				__builder.AddAttribute(184, "class", "context-menu-buttons");
				if (activeTab == TabType.EncounterDeck)
				{
					__builder.OpenElement(185, "button");
					__builder.AddAttribute(186, "class", "debug-btn move-btn");
					__builder.AddAttribute(187, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => MoveCardToTop()));
					__builder.AddMarkupContent(188, "<span class=\"btn-icon\">⬆\ufe0f</span> Move to Top\n                        ");
					__builder.CloseElement();
					__builder.AddMarkupContent(189, "\n                        ");
					__builder.OpenElement(190, "button");
					__builder.AddAttribute(191, "class", "debug-btn move-btn");
					__builder.AddAttribute(192, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => MoveCardToPosition(1)));
					__builder.AddMarkupContent(193, "<span class=\"btn-icon\">2\ufe0f\u20e3</span> Move to 2nd\n                        ");
					__builder.CloseElement();
					__builder.AddMarkupContent(194, "\n                        ");
					__builder.OpenElement(195, "button");
					__builder.AddAttribute(196, "class", "debug-btn play-btn");
					__builder.AddAttribute(197, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => PutEncounterCardIntoPlay(reveal: true)));
					__builder.AddMarkupContent(198, "<span class=\"btn-icon\">\ud83d\udc41\ufe0f</span> Put Into Play (Reveal)\n                        ");
					__builder.CloseElement();
					__builder.AddMarkupContent(199, "\n                        ");
					__builder.OpenElement(200, "button");
					__builder.AddAttribute(201, "class", "debug-btn play-btn-hidden");
					__builder.AddAttribute(202, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => PutEncounterCardIntoPlay(reveal: false)));
					__builder.AddMarkupContent(203, "<span class=\"btn-icon\">\ud83d\ude48</span> Put Into Play (Hidden)\n                        ");
					__builder.CloseElement();
					__builder.AddMarkupContent(204, "\n                        ");
					__builder.OpenElement(205, "button");
					__builder.AddAttribute(206, "class", "debug-btn boost-btn");
					__builder.AddAttribute(207, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => AddToBoostCards(TabType.EncounterDeck)));
					__builder.AddMarkupContent(208, "<span class=\"btn-icon\">\ud83d\udca5</span> Add to Boost Cards\n                        ");
					__builder.CloseElement();
					__builder.AddMarkupContent(209, "\n                        ");
					__builder.OpenElement(210, "button");
					__builder.AddAttribute(211, "class", "debug-btn facedown-btn");
					__builder.AddAttribute(212, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => AddToFacedownEncounters(TabType.EncounterDeck)));
					__builder.AddMarkupContent(213, "<span class=\"btn-icon\">\ud83c\udca0</span> Add to Facedown Enc.\n                        ");
					__builder.CloseElement();
				}
				if (activeTab == TabType.EncounterDiscard)
				{
					__builder.OpenElement(214, "button");
					__builder.AddAttribute(215, "class", "debug-btn move-btn");
					__builder.AddAttribute(216, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => MoveFromDiscardToTop()));
					__builder.AddMarkupContent(217, "<span class=\"btn-icon\">⬆\ufe0f</span> Send to Top of Deck\n                        ");
					__builder.CloseElement();
					__builder.AddMarkupContent(218, "\n                        ");
					__builder.OpenElement(219, "button");
					__builder.AddAttribute(220, "class", "debug-btn move-btn");
					__builder.AddAttribute(221, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => MoveFromDiscardToPosition(1)));
					__builder.AddMarkupContent(222, "<span class=\"btn-icon\">2\ufe0f\u20e3</span> Send to 2nd of Deck\n                        ");
					__builder.CloseElement();
					__builder.AddMarkupContent(223, "\n                        ");
					__builder.OpenElement(224, "button");
					__builder.AddAttribute(225, "class", "debug-btn play-btn");
					__builder.AddAttribute(226, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => PutEncounterDiscardIntoPlay(reveal: true)));
					__builder.AddMarkupContent(227, "<span class=\"btn-icon\">\ud83d\udc41\ufe0f</span> Put Into Play (Reveal)\n                        ");
					__builder.CloseElement();
					__builder.AddMarkupContent(228, "\n                        ");
					__builder.OpenElement(229, "button");
					__builder.AddAttribute(230, "class", "debug-btn play-btn-hidden");
					__builder.AddAttribute(231, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => PutEncounterDiscardIntoPlay(reveal: false)));
					__builder.AddMarkupContent(232, "<span class=\"btn-icon\">\ud83d\ude48</span> Put Into Play (Hidden)\n                        ");
					__builder.CloseElement();
					__builder.AddMarkupContent(233, "\n                        ");
					__builder.OpenElement(234, "button");
					__builder.AddAttribute(235, "class", "debug-btn boost-btn");
					__builder.AddAttribute(236, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => AddToBoostCards(TabType.EncounterDiscard)));
					__builder.AddMarkupContent(237, "<span class=\"btn-icon\">\ud83d\udca5</span> Add to Boost Cards\n                        ");
					__builder.CloseElement();
					__builder.AddMarkupContent(238, "\n                        ");
					__builder.OpenElement(239, "button");
					__builder.AddAttribute(240, "class", "debug-btn facedown-btn");
					__builder.AddAttribute(241, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => AddToFacedownEncounters(TabType.EncounterDiscard)));
					__builder.AddMarkupContent(242, "<span class=\"btn-icon\">\ud83c\udca0</span> Add to Facedown Enc.\n                        ");
					__builder.CloseElement();
				}
				if (activeTab == TabType.PlayerDeck)
				{
					__builder.OpenElement(243, "button");
					__builder.AddAttribute(244, "class", "debug-btn move-btn");
					__builder.AddAttribute(245, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => MovePlayerCardToTop()));
					__builder.AddMarkupContent(246, "<span class=\"btn-icon\">⬆\ufe0f</span> Move to Top\n                        ");
					__builder.CloseElement();
					__builder.AddMarkupContent(247, "\n                        ");
					__builder.OpenElement(248, "button");
					__builder.AddAttribute(249, "class", "debug-btn draw-btn");
					__builder.AddAttribute(250, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => DrawPlayerCard()));
					__builder.AddMarkupContent(251, "<span class=\"btn-icon\">✋</span> Draw to Hand\n                        ");
					__builder.CloseElement();
					__builder.AddMarkupContent(252, "\n                        ");
					__builder.OpenElement(253, "button");
					__builder.AddAttribute(254, "class", "debug-btn play-btn");
					__builder.AddAttribute(255, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => PutPlayerCardIntoPlay(reveal: true)));
					__builder.AddMarkupContent(256, "<span class=\"btn-icon\">\ud83d\udc41\ufe0f</span> Put Into Play (Reveal)\n                        ");
					__builder.CloseElement();
					__builder.AddMarkupContent(257, "\n                        ");
					__builder.OpenElement(258, "button");
					__builder.AddAttribute(259, "class", "debug-btn play-btn-hidden");
					__builder.AddAttribute(260, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => PutPlayerCardIntoPlay(reveal: false)));
					__builder.AddMarkupContent(261, "<span class=\"btn-icon\">\ud83d\ude48</span> Put Into Play (Hidden)\n                        ");
					__builder.CloseElement();
				}
				if (activeTab == TabType.PlayerDiscard)
				{
					__builder.OpenElement(262, "button");
					__builder.AddAttribute(263, "class", "debug-btn move-btn");
					__builder.AddAttribute(264, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => MovePlayerDiscardToTop()));
					__builder.AddMarkupContent(265, "<span class=\"btn-icon\">⬆\ufe0f</span> Return to Top of Deck\n                        ");
					__builder.CloseElement();
					__builder.AddMarkupContent(266, "\n                        ");
					__builder.OpenElement(267, "button");
					__builder.AddAttribute(268, "class", "debug-btn draw-btn");
					__builder.AddAttribute(269, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => ReturnPlayerDiscardToHand()));
					__builder.AddMarkupContent(270, "<span class=\"btn-icon\">✋</span> Return to Hand\n                        ");
					__builder.CloseElement();
					__builder.AddMarkupContent(271, "\n                        ");
					__builder.OpenElement(272, "button");
					__builder.AddAttribute(273, "class", "debug-btn play-btn");
					__builder.AddAttribute(274, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => PutPlayerDiscardIntoPlay(reveal: true)));
					__builder.AddMarkupContent(275, "<span class=\"btn-icon\">\ud83d\udc41\ufe0f</span> Put Into Play (Reveal)\n                        ");
					__builder.CloseElement();
					__builder.AddMarkupContent(276, "\n                        ");
					__builder.OpenElement(277, "button");
					__builder.AddAttribute(278, "class", "debug-btn play-btn-hidden");
					__builder.AddAttribute(279, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => PutPlayerDiscardIntoPlay(reveal: false)));
					__builder.AddMarkupContent(280, "<span class=\"btn-icon\">\ud83d\ude48</span> Put Into Play (Hidden)\n                        ");
					__builder.CloseElement();
				}
				__builder.OpenElement(281, "button");
				__builder.AddAttribute(282, "class", "debug-btn cancel");
				__builder.AddAttribute(283, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)CancelSelection));
				__builder.AddMarkupContent(284, "<span class=\"btn-icon\">❌</span> Cancel\n                    ");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (hoveredCard != null && !string.IsNullOrEmpty(hoveredCard.ImageUrl))
			{
				__builder.OpenElement(285, "div");
				__builder.AddAttribute(286, "class", "card-preview-pane");
				__builder.OpenElement(287, "img");
				__builder.AddAttribute(288, "src", hoveredCard.ImageUrl);
				__builder.AddAttribute(289, "alt", hoveredCard.Name);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.OpenElement(290, "div");
			__builder.AddAttribute(291, "class", "tab-content");
			if (activeTab == TabType.EncounterDeck && GameState?.EncounterDeck != null)
			{
				__builder.OpenElement(292, "div");
				__builder.AddAttribute(293, "class", "card-list");
				List<FilteredCard> filteredCards = GetFilteredCards(GameState.EncounterDeck);
				if (filteredCards.Any())
				{
					for (int num = 0; num < filteredCards.Count; num++)
					{
						CardDto card = filteredCards[num].Card;
						int originalIndex = filteredCards[num].OriginalIndex;
						__builder.OpenElement(294, "div");
						__builder.AddAttribute(295, "class", "debug-card " + ((selectedCard == card) ? "selected" : ""));
						__builder.AddAttribute(296, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							SelectCard(card, originalIndex, TabType.EncounterDeck);
						}));
						__builder.AddAttribute(297, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							SetHoveredCard(card);
						}));
						__builder.AddAttribute(298, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							ClearHoveredCard();
						}));
						__builder.OpenElement(299, "span");
						__builder.AddAttribute(300, "class", "card-name");
						__builder.AddContent(301, card.Name);
						__builder.CloseElement();
						__builder.AddMarkupContent(302, "\n                                ");
						__builder.OpenElement(303, "span");
						__builder.AddAttribute(304, "class", "card-type");
						__builder.AddContent(305, card.Type);
						__builder.CloseElement();
						__builder.CloseElement();
					}
				}
				else
				{
					__builder.AddMarkupContent(306, "<div class=\"no-results\">No cards match your search</div>");
				}
				__builder.CloseElement();
			}
			if (activeTab == TabType.EncounterDiscard && GameState?.EncounterDiscard != null)
			{
				__builder.OpenElement(307, "div");
				__builder.AddAttribute(308, "class", "card-list");
				List<FilteredCard> filteredCards2 = GetFilteredCards(GameState.EncounterDiscard);
				if (filteredCards2.Any())
				{
					for (int num2 = 0; num2 < filteredCards2.Count; num2++)
					{
						CardDto card2 = filteredCards2[num2].Card;
						int originalIndex2 = filteredCards2[num2].OriginalIndex;
						__builder.OpenElement(309, "div");
						__builder.AddAttribute(310, "class", "debug-card " + ((selectedCard == card2) ? "selected" : ""));
						__builder.AddAttribute(311, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							SelectCard(card2, originalIndex2, TabType.EncounterDiscard);
						}));
						__builder.AddAttribute(312, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							SetHoveredCard(card2);
						}));
						__builder.AddAttribute(313, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							ClearHoveredCard();
						}));
						__builder.OpenElement(314, "span");
						__builder.AddAttribute(315, "class", "card-position");
						__builder.AddContent(316, "[");
						__builder.AddContent(317, originalIndex2 + 1);
						__builder.AddContent(318, "]");
						__builder.CloseElement();
						__builder.AddMarkupContent(319, "\n                                ");
						__builder.OpenElement(320, "span");
						__builder.AddAttribute(321, "class", "card-name");
						__builder.AddContent(322, card2.Name);
						__builder.CloseElement();
						__builder.AddMarkupContent(323, "\n                                ");
						__builder.OpenElement(324, "span");
						__builder.AddAttribute(325, "class", "card-type");
						__builder.AddContent(326, card2.Type);
						__builder.CloseElement();
						__builder.CloseElement();
					}
				}
				else
				{
					__builder.AddMarkupContent(327, "<div class=\"no-results\">No cards match your search</div>");
				}
				__builder.CloseElement();
			}
			if (activeTab == TabType.PlayerDeck && PlayerState?.Deck != null)
			{
				__builder.OpenElement(328, "div");
				__builder.AddAttribute(329, "class", "card-list");
				List<FilteredCard> filteredCards3 = GetFilteredCards(PlayerState.Deck);
				if (filteredCards3.Any())
				{
					for (int num3 = 0; num3 < filteredCards3.Count; num3++)
					{
						CardDto card3 = filteredCards3[num3].Card;
						int originalIndex3 = filteredCards3[num3].OriginalIndex;
						__builder.OpenElement(330, "div");
						__builder.AddAttribute(331, "class", "debug-card " + ((selectedCard == card3) ? "selected" : ""));
						__builder.AddAttribute(332, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							SelectCard(card3, originalIndex3, TabType.PlayerDeck);
						}));
						__builder.AddAttribute(333, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							SetHoveredCard(card3);
						}));
						__builder.AddAttribute(334, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							ClearHoveredCard();
						}));
						__builder.OpenElement(335, "span");
						__builder.AddAttribute(336, "class", "card-name");
						__builder.AddContent(337, card3.Name);
						__builder.CloseElement();
						__builder.AddMarkupContent(338, "\n                                ");
						__builder.OpenElement(339, "span");
						__builder.AddAttribute(340, "class", "card-type");
						__builder.AddContent(341, card3.Type);
						__builder.CloseElement();
						if (card3.Cost.HasValue)
						{
							__builder.OpenElement(342, "span");
							__builder.AddAttribute(343, "class", "card-cost");
							__builder.AddContent(344, card3.Cost);
							__builder.CloseElement();
						}
						__builder.CloseElement();
					}
				}
				else
				{
					__builder.AddMarkupContent(345, "<div class=\"no-results\">No cards match your search</div>");
				}
				__builder.CloseElement();
			}
			if (activeTab == TabType.PlayerDiscard && PlayerState?.DiscardPile != null)
			{
				__builder.OpenElement(346, "div");
				__builder.AddAttribute(347, "class", "card-list");
				List<FilteredCard> filteredCards4 = GetFilteredCards(PlayerState.DiscardPile);
				if (filteredCards4.Any())
				{
					for (int num4 = 0; num4 < filteredCards4.Count; num4++)
					{
						CardDto card4 = filteredCards4[num4].Card;
						int originalIndex4 = filteredCards4[num4].OriginalIndex;
						__builder.OpenElement(348, "div");
						__builder.AddAttribute(349, "class", "debug-card " + ((selectedCard == card4) ? "selected" : ""));
						__builder.AddAttribute(350, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							SelectCard(card4, originalIndex4, TabType.PlayerDiscard);
						}));
						__builder.AddAttribute(351, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							SetHoveredCard(card4);
						}));
						__builder.AddAttribute(352, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							ClearHoveredCard();
						}));
						__builder.OpenElement(353, "span");
						__builder.AddAttribute(354, "class", "card-position");
						__builder.AddContent(355, "[");
						__builder.AddContent(356, originalIndex4 + 1);
						__builder.AddContent(357, "]");
						__builder.CloseElement();
						__builder.AddMarkupContent(358, "\n                                ");
						__builder.OpenElement(359, "span");
						__builder.AddAttribute(360, "class", "card-name");
						__builder.AddContent(361, card4.Name);
						__builder.CloseElement();
						__builder.AddMarkupContent(362, "\n                                ");
						__builder.OpenElement(363, "span");
						__builder.AddAttribute(364, "class", "card-type");
						__builder.AddContent(365, card4.Type);
						__builder.CloseElement();
						if (card4.Cost.HasValue)
						{
							__builder.OpenElement(366, "span");
							__builder.AddAttribute(367, "class", "card-cost");
							__builder.AddContent(368, card4.Cost);
							__builder.CloseElement();
						}
						__builder.CloseElement();
					}
				}
				else
				{
					__builder.AddMarkupContent(369, "<div class=\"no-results\">No cards match your search</div>");
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(370, "\n\n");
		__builder.AddMarkupContent(371, "<style>\n    .debug-deck-viewer {\n        position: fixed;\n        right: 10px;\n        top: 10px;\n        background: rgba(15, 15, 20, 0.95);\n        border: 2px solid #444;\n        border-radius: 10px;\n        z-index: 10000;\n        font-size: 11px;\n        transition: all 0.3s ease;\n        box-shadow: 0 4px 20px rgba(0, 0, 0, 0.5);\n    }\n\n    .debug-deck-viewer.collapsed {\n        width: 44px;\n        height: 44px;\n        padding: 0;\n        border-radius: 22px;\n    }\n\n    .debug-deck-viewer.expanded {\n        width: 360px;\n        max-height: 85vh;\n        padding: 0;\n        display: flex;\n        flex-direction: column;\n    }\n\n    .toggle-button {\n        position: absolute;\n        top: 7px;\n        right: 7px;\n        width: 30px;\n        height: 30px;\n        background: linear-gradient(135deg, rgba(255, 60, 60, 0.3), rgba(200, 0, 0, 0.3));\n        border: 1px solid #ff4444;\n        border-radius: 50%;\n        color: #ff6666;\n        cursor: pointer;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        font-size: 14px;\n        z-index: 2;\n        transition: all 0.2s;\n    }\n\n    .toggle-button:hover {\n        background: linear-gradient(135deg, rgba(255, 60, 60, 0.5), rgba(200, 0, 0, 0.5));\n        transform: scale(1.1);\n    }\n\n    .debug-header {\n        padding: 12px 45px 8px 15px;\n        border-bottom: 1px solid #333;\n        display: flex;\n        align-items: center;\n        gap: 6px;\n        flex-wrap: wrap;\n    }\n\n    /* Compact all header buttons so the row wraps within the 360px panel */\n    .debug-header .debug-btn {\n        padding: 4px 8px;\n        font-size: 10px;\n        white-space: nowrap;\n    }\n\n    .stone-discard-group {\n        display: inline-flex;\n        gap: 4px;\n        align-items: center;\n    }\n\n    .stone-select {\n        background: rgba(255, 255, 255, 0.1);\n        border: 1px solid #444;\n        border-radius: 4px;\n        padding: 3px 4px;\n        color: #fff;\n        font-size: 10px;\n        cursor: pointer;\n        outline: none;\n        max-width: 100px;\n    }\n\n    .stone-select option {\n        background: #222;\n        color: #fff;\n    }\n\n    .debug-deck-viewer h3 {\n        color: #ff6666;\n        margin: 0;\n        font-size: 14px;\n        font-weight: 600;\n        letter-spacing: 0.5px;\n    }\n\n    /* Tab Navigation */\n    .tab-navigation {\n        display: flex;\n        padding: 8px 10px;\n        gap: 4px;\n        background: rgba(0, 0, 0, 0.3);\n        border-bottom: 1px solid #333;\n    }\n\n    .tab-btn {\n        flex: 1;\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        padding: 6px 4px;\n        background: rgba(255, 255, 255, 0.05);\n        border: 1px solid transparent;\n        border-radius: 6px;\n        color: #888;\n        cursor: pointer;\n        transition: all 0.2s;\n        min-width: 0;\n    }\n\n    .tab-btn:hover {\n        background: rgba(255, 255, 255, 0.1);\n        color: #ccc;\n    }\n\n    .tab-btn.active {\n        background: linear-gradient(135deg, rgba(100, 150, 255, 0.2), rgba(60, 100, 200, 0.2));\n        border-color: #4488ff;\n        color: #fff;\n    }\n\n    .tab-icon {\n        font-size: 14px;\n        margin-bottom: 2px;\n    }\n\n    .tab-label {\n        font-size: 9px;\n        white-space: nowrap;\n        overflow: hidden;\n        text-overflow: ellipsis;\n        max-width: 100%;\n    }\n\n    .tab-count {\n        font-size: 10px;\n        font-weight: bold;\n        color: #ffd700;\n        background: rgba(255, 215, 0, 0.15);\n        padding: 1px 5px;\n        border-radius: 8px;\n        margin-top: 2px;\n    }\n\n    /* Search Bar */\n    .search-bar {\n        display: flex;\n        padding: 8px 10px;\n        gap: 6px;\n        background: rgba(0, 0, 0, 0.2);\n        border-bottom: 1px solid #333;\n        align-items: center;\n    }\n\n    .search-input {\n        flex: 1;\n        background: rgba(255, 255, 255, 0.1);\n        border: 1px solid #444;\n        border-radius: 4px;\n        padding: 6px 10px;\n        color: #fff;\n        font-size: 11px;\n        outline: none;\n        transition: border-color 0.2s;\n    }\n\n    .search-input:focus {\n        border-color: #4488ff;\n    }\n\n    .search-input::placeholder {\n        color: #666;\n    }\n\n    .clear-search {\n        background: rgba(255, 100, 100, 0.2);\n        border: none;\n        color: #ff6666;\n        width: 20px;\n        height: 20px;\n        border-radius: 50%;\n        cursor: pointer;\n        font-size: 10px;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n    }\n\n    .clear-search:hover {\n        background: rgba(255, 100, 100, 0.4);\n    }\n\n    .filter-select {\n        background: rgba(255, 255, 255, 0.1);\n        border: 1px solid #444;\n        border-radius: 4px;\n        padding: 5px 8px;\n        color: #fff;\n        font-size: 10px;\n        cursor: pointer;\n        outline: none;\n    }\n\n    .filter-select option {\n        background: #222;\n        color: #fff;\n    }\n\n    /* Context Menu */\n    .debug-context-menu {\n        background: linear-gradient(135deg, rgba(40, 40, 50, 0.98), rgba(25, 25, 35, 0.98));\n        border: 1px solid #ffd700;\n        border-radius: 8px;\n        padding: 10px;\n        margin: 8px 10px;\n        box-shadow: 0 4px 15px rgba(255, 215, 0, 0.2);\n    }\n\n    .context-header {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        margin-bottom: 10px;\n        padding-bottom: 8px;\n        border-bottom: 1px solid rgba(255, 215, 0, 0.3);\n    }\n\n    .debug-context-menu h5 {\n        color: #ffd700;\n        margin: 0;\n        font-size: 13px;\n        font-weight: 600;\n    }\n\n    .card-type-badge {\n        background: rgba(255, 215, 0, 0.2);\n        color: #ffd700;\n        padding: 2px 8px;\n        border-radius: 10px;\n        font-size: 9px;\n        font-weight: 500;\n    }\n\n    .context-menu-buttons {\n        display: grid;\n        grid-template-columns: 1fr 1fr;\n        gap: 6px;\n    }\n\n    .debug-btn {\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        gap: 4px;\n        padding: 8px 10px;\n        border-radius: 5px;\n        font-size: 10px;\n        font-weight: 500;\n        cursor: pointer;\n        transition: all 0.2s;\n        border: 1px solid;\n    }\n\n    .debug-btn .btn-icon {\n        font-size: 12px;\n    }\n\n    .debug-btn.move-btn {\n        background: rgba(0, 100, 200, 0.25);\n        border-color: #0088ff;\n        color: #66bbff;\n    }\n\n    .debug-btn.move-btn:hover {\n        background: rgba(0, 100, 200, 0.4);\n    }\n\n    .debug-btn.draw-btn {\n        background: rgba(100, 200, 0, 0.25);\n        border-color: #88cc00;\n        color: #bbff66;\n    }\n\n    .debug-btn.draw-btn:hover {\n        background: rgba(100, 200, 0, 0.4);\n    }\n\n    .debug-btn.play-btn {\n        background: rgba(200, 100, 0, 0.25);\n        border-color: #ff8800;\n        color: #ffbb66;\n    }\n\n    .debug-btn.play-btn:hover {\n        background: rgba(200, 100, 0, 0.4);\n    }\n\n    .debug-btn.play-btn-hidden {\n        background: rgba(150, 50, 150, 0.25);\n        border-color: #cc66cc;\n        color: #ee99ee;\n    }\n\n    .debug-btn.play-btn-hidden:hover {\n        background: rgba(150, 50, 150, 0.4);\n    }\n\n    .debug-btn.boost-btn {\n        background: rgba(200, 150, 0, 0.25);\n        border-color: #ccaa00;\n        color: #ffdd66;\n    }\n\n    .debug-btn.boost-btn:hover {\n        background: rgba(200, 150, 0, 0.4);\n    }\n\n    .debug-btn.facedown-btn {\n        background: rgba(80, 80, 120, 0.25);\n        border-color: #8888bb;\n        color: #aaaadd;\n    }\n\n    .debug-btn.facedown-btn:hover {\n        background: rgba(80, 80, 120, 0.4);\n    }\n\n    .debug-btn.cancel {\n        grid-column: span 2;\n        background: rgba(100, 30, 30, 0.25);\n        border-color: #ff4444;\n        color: #ff8888;\n    }\n\n    .debug-btn.cancel:hover {\n        background: rgba(100, 30, 30, 0.4);\n    }\n\n    /* Card Preview Pane */\n    .card-preview-pane {\n        position: absolute;\n        left: -220px;\n        top: 50px;\n        width: 200px;\n        background: rgba(0, 0, 0, 0.95);\n        border: 2px solid #666;\n        border-radius: 8px;\n        padding: 5px;\n        box-shadow: 0 4px 20px rgba(0, 0, 0, 0.7);\n        z-index: 10001;\n    }\n\n    .card-preview-pane img {\n        width: 100%;\n        border-radius: 4px;\n    }\n\n    /* Tab Content */\n    .tab-content {\n        flex: 1;\n        overflow: hidden;\n        padding: 8px 10px;\n    }\n\n    .card-list {\n        max-height: calc(85vh - 280px);\n        overflow-y: auto;\n        padding-right: 5px;\n    }\n\n    .card-list::-webkit-scrollbar {\n        width: 6px;\n    }\n\n    .card-list::-webkit-scrollbar-track {\n        background: rgba(255, 255, 255, 0.05);\n        border-radius: 3px;\n    }\n\n    .card-list::-webkit-scrollbar-thumb {\n        background: rgba(255, 255, 255, 0.2);\n        border-radius: 3px;\n    }\n\n    .card-list::-webkit-scrollbar-thumb:hover {\n        background: rgba(255, 255, 255, 0.3);\n    }\n\n    .debug-card {\n        padding: 6px 8px;\n        margin: 3px 0;\n        background: rgba(255, 255, 255, 0.05);\n        border-radius: 4px;\n        display: flex;\n        gap: 6px;\n        align-items: center;\n        cursor: pointer;\n        transition: all 0.15s;\n        border: 1px solid transparent;\n    }\n\n    .debug-card:hover {\n        background: rgba(255, 255, 255, 0.12);\n        transform: translateX(2px);\n    }\n\n    .debug-card.selected {\n        background: rgba(255, 200, 0, 0.15);\n        border-color: #ffc800;\n        box-shadow: 0 0 10px rgba(255, 200, 0, 0.2);\n    }\n\n    .debug-card.top-card {\n        background: rgba(0, 255, 0, 0.1);\n        border-color: rgba(0, 255, 0, 0.4);\n    }\n\n    .debug-card.top-card::before {\n        content: \"TOP\";\n        position: absolute;\n        right: 8px;\n        font-size: 8px;\n        color: #00ff00;\n        font-weight: bold;\n        opacity: 0.7;\n    }\n\n    .card-position {\n        color: #666;\n        font-size: 9px;\n        min-width: 24px;\n        font-family: monospace;\n    }\n\n    .card-name {\n        flex: 1;\n        color: #ffffff;\n        font-size: 11px;\n        font-weight: 500;\n        white-space: nowrap;\n        overflow: hidden;\n        text-overflow: ellipsis;\n    }\n\n    .card-type {\n        color: #888;\n        font-size: 9px;\n        background: rgba(255, 255, 255, 0.1);\n        padding: 2px 6px;\n        border-radius: 8px;\n    }\n\n    .card-cost {\n        color: #ffd700;\n        font-size: 10px;\n        font-weight: bold;\n        background: rgba(255, 215, 0, 0.15);\n        padding: 2px 6px;\n        border-radius: 8px;\n        min-width: 18px;\n        text-align: center;\n    }\n\n    .no-results {\n        text-align: center;\n        color: #666;\n        padding: 20px;\n        font-style: italic;\n    }\n</style>");
	}

	private List<FilteredCard> GetFilteredCards(IList<CardDto> cards)
	{
		List<FilteredCard> list = new List<FilteredCard>();
		for (int i = 0; i < cards.Count; i++)
		{
			CardDto cardDto = cards[i];
			bool num = string.IsNullOrEmpty(searchText) || cardDto.Name.Contains(searchText, StringComparison.OrdinalIgnoreCase);
			bool flag = string.IsNullOrEmpty(filterType) || (cardDto.Type?.Equals(filterType, StringComparison.OrdinalIgnoreCase) ?? false);
			if (num & flag)
			{
				list.Add(new FilteredCard(cardDto, i));
			}
		}
		return list;
	}

	private void ToggleCollapse()
	{
		isCollapsed = !isCollapsed;
		if (isCollapsed)
		{
			CancelSelection();
			ClearSearch();
		}
	}

	private void SetActiveTab(TabType tab)
	{
		activeTab = tab;
		CancelSelection();
	}

	private void ClearSearch()
	{
		searchText = "";
		filterType = "";
	}

	private void SelectCard(CardDto card, int index, TabType deckType)
	{
		if (selectedCard == card && showContextMenu)
		{
			CancelSelection();
			return;
		}
		selectedCard = card;
		selectedIndex = index;
		showContextMenu = true;
	}

	private void SetHoveredCard(CardDto card)
	{
		hoveredCard = card;
	}

	private void ClearHoveredCard()
	{
		hoveredCard = null;
	}

	private void CancelSelection()
	{
		selectedCard = null;
		selectedIndex = -1;
		showContextMenu = false;
	}

	private async Task MoveCardToTop()
	{
		if (selectedCard != null && OnDebugCommand.HasDelegate)
		{
			await OnDebugCommand.InvokeAsync(new DebugCommand
			{
				CommandType = "MoveToTop",
				SourceDeck = "EncounterDeck",
				SourceIndex = selectedIndex,
				TargetPosition = 0,
				CardName = selectedCard.Name,
				CardUniqueId = selectedCard.UniqueId
			});
			CancelSelection();
		}
	}

	private async Task MoveCardToPosition(int position)
	{
		if (selectedCard != null && OnDebugCommand.HasDelegate)
		{
			await OnDebugCommand.InvokeAsync(new DebugCommand
			{
				CommandType = "MoveToPosition",
				SourceDeck = "EncounterDeck",
				SourceIndex = selectedIndex,
				TargetPosition = position,
				CardName = selectedCard.Name,
				CardUniqueId = selectedCard.UniqueId
			});
			CancelSelection();
		}
	}

	private async Task PutEncounterCardIntoPlay(bool reveal)
	{
		if (selectedCard != null && OnDebugCommand.HasDelegate)
		{
			await OnDebugCommand.InvokeAsync(new DebugCommand
			{
				CommandType = "PutEncounterIntoPlay",
				SourceDeck = "EncounterDeck",
				SourceIndex = selectedIndex,
				CardName = selectedCard.Name,
				CardUniqueId = selectedCard.UniqueId,
				Reveal = reveal
			});
			CancelSelection();
		}
	}

	private async Task MoveFromDiscardToTop()
	{
		if (selectedCard != null && OnDebugCommand.HasDelegate)
		{
			await OnDebugCommand.InvokeAsync(new DebugCommand
			{
				CommandType = "MoveFromDiscardToTop",
				SourceDeck = "EncounterDiscard",
				SourceIndex = selectedIndex,
				TargetPosition = 0,
				CardName = selectedCard.Name,
				CardUniqueId = selectedCard.UniqueId
			});
			CancelSelection();
		}
	}

	private async Task MoveFromDiscardToPosition(int position)
	{
		if (selectedCard != null && OnDebugCommand.HasDelegate)
		{
			await OnDebugCommand.InvokeAsync(new DebugCommand
			{
				CommandType = "MoveFromDiscardToPosition",
				SourceDeck = "EncounterDiscard",
				SourceIndex = selectedIndex,
				TargetPosition = position,
				CardName = selectedCard.Name,
				CardUniqueId = selectedCard.UniqueId
			});
			CancelSelection();
		}
	}

	private async Task PutEncounterDiscardIntoPlay(bool reveal)
	{
		if (selectedCard != null && OnDebugCommand.HasDelegate)
		{
			await OnDebugCommand.InvokeAsync(new DebugCommand
			{
				CommandType = "PutEncounterDiscardIntoPlay",
				SourceDeck = "EncounterDiscard",
				SourceIndex = selectedIndex,
				CardName = selectedCard.Name,
				CardUniqueId = selectedCard.UniqueId,
				Reveal = reveal
			});
			CancelSelection();
		}
	}

	private async Task MovePlayerCardToTop()
	{
		if (selectedCard != null && OnDebugCommand.HasDelegate)
		{
			await OnDebugCommand.InvokeAsync(new DebugCommand
			{
				CommandType = "MovePlayerCardToTop",
				SourceDeck = "PlayerDeck",
				SourceIndex = selectedIndex,
				TargetPosition = 0,
				CardName = selectedCard.Name,
				CardUniqueId = selectedCard.UniqueId
			});
			CancelSelection();
		}
	}

	private async Task DrawPlayerCard()
	{
		if (selectedCard != null && OnDebugCommand.HasDelegate)
		{
			await OnDebugCommand.InvokeAsync(new DebugCommand
			{
				CommandType = "DrawPlayerCard",
				SourceDeck = "PlayerDeck",
				SourceIndex = selectedIndex,
				CardName = selectedCard.Name,
				CardUniqueId = selectedCard.UniqueId
			});
			CancelSelection();
		}
	}

	private async Task PutPlayerCardIntoPlay(bool reveal)
	{
		if (selectedCard != null && OnDebugCommand.HasDelegate)
		{
			await OnDebugCommand.InvokeAsync(new DebugCommand
			{
				CommandType = "PutPlayerCardIntoPlay",
				SourceDeck = "PlayerDeck",
				SourceIndex = selectedIndex,
				CardName = selectedCard.Name,
				CardUniqueId = selectedCard.UniqueId,
				Reveal = reveal
			});
			CancelSelection();
		}
	}

	private async Task MovePlayerDiscardToTop()
	{
		if (selectedCard != null && OnDebugCommand.HasDelegate)
		{
			await OnDebugCommand.InvokeAsync(new DebugCommand
			{
				CommandType = "MovePlayerDiscardToTop",
				SourceDeck = "PlayerDiscard",
				SourceIndex = selectedIndex,
				TargetPosition = 0,
				CardName = selectedCard.Name,
				CardUniqueId = selectedCard.UniqueId
			});
			CancelSelection();
		}
	}

	private async Task ReturnPlayerDiscardToHand()
	{
		if (selectedCard != null && OnDebugCommand.HasDelegate)
		{
			await OnDebugCommand.InvokeAsync(new DebugCommand
			{
				CommandType = "ReturnPlayerDiscardToHand",
				SourceDeck = "PlayerDiscard",
				SourceIndex = selectedIndex,
				CardName = selectedCard.Name,
				CardUniqueId = selectedCard.UniqueId
			});
			CancelSelection();
		}
	}

	private async Task PutPlayerDiscardIntoPlay(bool reveal)
	{
		if (selectedCard != null && OnDebugCommand.HasDelegate)
		{
			await OnDebugCommand.InvokeAsync(new DebugCommand
			{
				CommandType = "PutPlayerDiscardIntoPlay",
				SourceDeck = "PlayerDiscard",
				SourceIndex = selectedIndex,
				CardName = selectedCard.Name,
				CardUniqueId = selectedCard.UniqueId,
				Reveal = reveal
			});
			CancelSelection();
		}
	}

	private async Task PlayNextGift()
	{
		if (OnDebugCommand.HasDelegate)
		{
			await OnDebugCommand.InvokeAsync(new DebugCommand
			{
				CommandType = "PlayNextGift",
				SourceDeck = "GiftDeck",
				SourceIndex = 0,
				CardName = "Top of Gift deck"
			});
		}
	}

	private async Task AddAccelerationToken()
	{
		if (OnDebugCommand.HasDelegate)
		{
			await OnDebugCommand.InvokeAsync(new DebugCommand
			{
				CommandType = "AddAccelerationToken",
				SourceDeck = "MainScheme",
				SourceIndex = 0,
				CardName = "Main scheme"
			});
		}
	}

	private async Task AddCharmCounter()
	{
		if (OnDebugCommand.HasDelegate)
		{
			await OnDebugCommand.InvokeAsync(new DebugCommand
			{
				CommandType = "AddCharmCounter",
				SourceDeck = "Identity",
				SourceIndex = 0,
				CardName = "Enchantment"
			});
		}
	}

	private async Task FlipEnchantment()
	{
		if (OnDebugCommand.HasDelegate)
		{
			await OnDebugCommand.InvokeAsync(new DebugCommand
			{
				CommandType = "FlipEnchantment",
				SourceDeck = "Identity",
				SourceIndex = 0,
				CardName = "Hypnotic Gaze"
			});
		}
	}

	private async Task DiscardInfinityStone()
	{
		if (OnDebugCommand.HasDelegate)
		{
			await OnDebugCommand.InvokeAsync(new DebugCommand
			{
				CommandType = "DiscardInfinityStone",
				SourceDeck = "InfinityStoneDeck",
				SourceIndex = 0,
				CardName = (string.IsNullOrEmpty(stoneToDiscard) ? null : stoneToDiscard)
			});
		}
	}

	private async Task AdvanceStryfesGrasp()
	{
		if (OnDebugCommand.HasDelegate)
		{
			await OnDebugCommand.InvokeAsync(new DebugCommand
			{
				CommandType = "AdvanceStryfesGrasp",
				SourceDeck = "SideSchemes",
				SourceIndex = 0,
				CardName = "Stryfe's Grasp"
			});
		}
	}

	private async Task AddGrowthCounter()
	{
		if (OnDebugCommand.HasDelegate)
		{
			await OnDebugCommand.InvokeAsync(new DebugCommand
			{
				CommandType = "AddGrowthCounter",
				SourceDeck = "EngagedEnemies",
				SourceIndex = 0,
				CardName = "Atlas"
			});
		}
	}

	private async Task AddToBoostCards(TabType source)
	{
		if (selectedCard != null && OnDebugCommand.HasDelegate)
		{
			string sourceDeck = ((source == TabType.EncounterDeck) ? "EncounterDeck" : "EncounterDiscard");
			await OnDebugCommand.InvokeAsync(new DebugCommand
			{
				CommandType = "AddToBoostCards",
				SourceDeck = sourceDeck,
				SourceIndex = selectedIndex,
				CardName = selectedCard.Name,
				CardUniqueId = selectedCard.UniqueId
			});
			CancelSelection();
		}
	}

	private async Task AddToFacedownEncounters(TabType source)
	{
		if (selectedCard != null && OnDebugCommand.HasDelegate)
		{
			string sourceDeck = ((source == TabType.EncounterDeck) ? "EncounterDeck" : "EncounterDiscard");
			await OnDebugCommand.InvokeAsync(new DebugCommand
			{
				CommandType = "AddToFacedownEncounters",
				SourceDeck = sourceDeck,
				SourceIndex = selectedIndex,
				CardName = selectedCard.Name,
				CardUniqueId = selectedCard.UniqueId
			});
			CancelSelection();
		}
	}
}
