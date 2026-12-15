using System.Linq;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components;

public class GameStatsDisplay : ComponentBase
{
	[Parameter]
	public GameStatsDto? Stats { get; set; }

	[Parameter]
	public EventCallback OnReturnToLobby { get; set; }

	[Parameter]
	public bool ShowGameBoard { get; set; }

	[Parameter]
	public EventCallback ToggleGameBoard { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (Stats != null)
		{
			__builder.OpenElement(0, "div");
			__builder.AddAttribute(1, "class", "game-stats-container");
			__builder.OpenElement(2, "h2");
			__builder.AddAttribute(3, "class", "stats-title");
			__builder.AddContent(4, "Game Complete - ");
			__builder.AddContent(5, Stats.Result);
			__builder.CloseElement();
			__builder.AddMarkupContent(6, "\n        ");
			__builder.OpenElement(7, "p");
			__builder.AddAttribute(8, "class", "result-message");
			__builder.AddContent(9, Stats.ResultMessage);
			__builder.CloseElement();
			__builder.AddMarkupContent(10, "\n        \n        ");
			__builder.OpenElement(11, "div");
			__builder.AddAttribute(12, "class", "stats-grid");
			__builder.OpenElement(13, "div");
			__builder.AddAttribute(14, "class", "stat-section");
			__builder.AddMarkupContent(15, "<h3>Game Overview</h3>\n                ");
			__builder.OpenElement(16, "div");
			__builder.AddAttribute(17, "class", "stat-row");
			__builder.AddMarkupContent(18, "<span>Total Turns:</span>\n                    ");
			__builder.OpenElement(19, "span");
			__builder.AddContent(20, Stats.TotalTurns);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(21, "\n                ");
			__builder.OpenElement(22, "div");
			__builder.AddAttribute(23, "class", "stat-row");
			__builder.AddMarkupContent(24, "<span>Game Duration:</span>\n                    ");
			__builder.OpenElement(25, "span");
			__builder.AddContent(26, Stats.GameDuration.ToString("mm\\:ss"));
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(27, "\n                ");
			__builder.OpenElement(28, "div");
			__builder.AddAttribute(29, "class", "stat-row");
			__builder.AddMarkupContent(30, "<span>Hero:</span>\n                    ");
			__builder.OpenElement(31, "span");
			__builder.AddContent(32, Stats.HeroName);
			__builder.AddContent(33, " (");
			__builder.AddContent(34, Stats.AspectName);
			__builder.AddContent(35, ")");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(36, "\n                ");
			__builder.OpenElement(37, "div");
			__builder.AddAttribute(38, "class", "stat-row");
			__builder.AddMarkupContent(39, "<span>Villain:</span>\n                    ");
			__builder.OpenElement(40, "span");
			__builder.AddContent(41, Stats.VillainName);
			__builder.AddContent(42, " (Stage ");
			__builder.AddContent(43, Stats.VillainStage);
			__builder.AddContent(44, ")");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(45, "\n            \n            \n            ");
			__builder.OpenElement(46, "div");
			__builder.AddAttribute(47, "class", "stat-section");
			__builder.AddMarkupContent(48, "<h3>Hero Performance</h3>\n                ");
			__builder.OpenElement(49, "div");
			__builder.AddAttribute(50, "class", "stat-row");
			__builder.AddMarkupContent(51, "<span>Final Health:</span>\n                    ");
			__builder.OpenElement(52, "span");
			__builder.AddContent(53, Stats.FinalHeroHealth);
			__builder.AddContent(54, " / ");
			__builder.AddContent(55, Stats.MaxHeroHealth);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(56, "\n                ");
			__builder.OpenElement(57, "div");
			__builder.AddAttribute(58, "class", "stat-row");
			__builder.AddMarkupContent(59, "<span>Damage Dealt:</span>\n                    ");
			__builder.OpenElement(60, "span");
			__builder.AddContent(61, Stats.DamageDealt);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(62, "\n                ");
			__builder.OpenElement(63, "div");
			__builder.AddAttribute(64, "class", "stat-row");
			__builder.AddMarkupContent(65, "<span>Threat Removed:</span>\n                    ");
			__builder.OpenElement(66, "span");
			__builder.AddContent(67, Stats.ThreatRemoved);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(68, "\n                ");
			__builder.OpenElement(69, "div");
			__builder.AddAttribute(70, "class", "stat-row");
			__builder.AddMarkupContent(71, "<span>Times Flipped:</span>\n                    ");
			__builder.OpenElement(72, "span");
			__builder.AddContent(73, Stats.TimesFlipped);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(74, "\n            \n            \n            ");
			__builder.OpenElement(75, "div");
			__builder.AddAttribute(76, "class", "stat-section");
			__builder.AddMarkupContent(77, "<h3>Villain Status</h3>\n                ");
			__builder.OpenElement(78, "div");
			__builder.AddAttribute(79, "class", "stat-row");
			__builder.AddMarkupContent(80, "<span>Villain Health:</span>\n                    ");
			__builder.OpenElement(81, "span");
			__builder.AddContent(82, Stats.VillainHealth);
			__builder.AddContent(83, " / ");
			__builder.AddContent(84, Stats.VillainMaxHealth);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(85, "\n                ");
			__builder.OpenElement(86, "div");
			__builder.AddAttribute(87, "class", "stat-row");
			__builder.AddMarkupContent(88, "<span>Main Scheme:</span>\n                    ");
			__builder.OpenElement(89, "span");
			__builder.AddContent(90, "Stage ");
			__builder.AddContent(91, Stats.MainSchemeStage);
			__builder.AddContent(92, " (");
			__builder.AddContent(93, Stats.MainSchemeThreat);
			__builder.AddContent(94, " threat)");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(95, "\n                ");
			__builder.OpenElement(96, "div");
			__builder.AddAttribute(97, "class", "stat-row");
			__builder.AddMarkupContent(98, "<span>Total Board Threat:</span>\n                    ");
			__builder.OpenElement(99, "span");
			__builder.AddContent(100, Stats.TotalThreatOnBoard);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(101, "\n                ");
			__builder.OpenElement(102, "div");
			__builder.AddAttribute(103, "class", "stat-row");
			__builder.AddMarkupContent(104, "<span>Minions Defeated:</span>\n                    ");
			__builder.OpenElement(105, "span");
			__builder.AddContent(106, Stats.MinionsDefeated);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(107, "\n            \n            \n            ");
			__builder.OpenElement(108, "div");
			__builder.AddAttribute(109, "class", "stat-section");
			__builder.AddMarkupContent(110, "<h3>Card Statistics</h3>\n                ");
			__builder.OpenElement(111, "div");
			__builder.AddAttribute(112, "class", "stat-row");
			__builder.AddMarkupContent(113, "<span>Cards Played:</span>\n                    ");
			__builder.OpenElement(114, "span");
			__builder.AddContent(115, Stats.TotalCardsPlayed);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(116, "\n                ");
			__builder.OpenElement(117, "div");
			__builder.AddAttribute(118, "class", "stat-row");
			__builder.AddMarkupContent(119, "<span>Cards Drawn:</span>\n                    ");
			__builder.OpenElement(120, "span");
			__builder.AddContent(121, Stats.TotalCardsDrawn);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(122, "\n                ");
			__builder.OpenElement(123, "div");
			__builder.AddAttribute(124, "class", "stat-row");
			__builder.AddMarkupContent(125, "<span>Allies Played:</span>\n                    ");
			__builder.OpenElement(126, "span");
			__builder.AddContent(127, Stats.AlliesPlayed);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(128, "\n                ");
			__builder.OpenElement(129, "div");
			__builder.AddAttribute(130, "class", "stat-row");
			__builder.AddMarkupContent(131, "<span>Events Played:</span>\n                    ");
			__builder.OpenElement(132, "span");
			__builder.AddContent(133, Stats.EventsPlayed);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(134, "\n                ");
			__builder.OpenElement(135, "div");
			__builder.AddAttribute(136, "class", "stat-row");
			__builder.AddMarkupContent(137, "<span>Upgrades Played:</span>\n                    ");
			__builder.OpenElement(138, "span");
			__builder.AddContent(139, Stats.UpgradesPlayed);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(140, "\n                ");
			__builder.OpenElement(141, "div");
			__builder.AddAttribute(142, "class", "stat-row");
			__builder.AddMarkupContent(143, "<span>Supports Played:</span>\n                    ");
			__builder.OpenElement(144, "span");
			__builder.AddContent(145, Stats.SupportsPlayed);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(146, "\n            \n            \n            ");
			__builder.OpenElement(147, "div");
			__builder.AddAttribute(148, "class", "stat-section");
			__builder.AddMarkupContent(149, "<h3>Defense</h3>\n                ");
			__builder.OpenElement(150, "div");
			__builder.AddAttribute(151, "class", "stat-row");
			__builder.AddMarkupContent(152, "<span>Total Attacks:</span>\n                    ");
			__builder.OpenElement(153, "span");
			__builder.AddContent(154, Stats.TotalAttacks);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(155, "\n                ");
			__builder.OpenElement(156, "div");
			__builder.AddAttribute(157, "class", "stat-row");
			__builder.AddMarkupContent(158, "<span>Times Defended:</span>\n                    ");
			__builder.OpenElement(159, "span");
			__builder.AddContent(160, Stats.TimesDefended);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(161, "\n                ");
			__builder.OpenElement(162, "div");
			__builder.AddAttribute(163, "class", "stat-row");
			__builder.AddMarkupContent(164, "<span>Undefended Attacks:</span>\n                    ");
			__builder.OpenElement(165, "span");
			__builder.AddContent(166, Stats.AttacksUndefended);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(167, "\n                ");
			__builder.OpenElement(168, "div");
			__builder.AddAttribute(169, "class", "stat-row");
			__builder.AddMarkupContent(170, "<span>Allies Defeated:</span>\n                    ");
			__builder.OpenElement(171, "span");
			__builder.AddContent(172, Stats.AlliesDefeated);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(173, "\n                ");
			__builder.OpenElement(174, "div");
			__builder.AddAttribute(175, "class", "stat-row");
			__builder.AddMarkupContent(176, "<span>Side Schemes Defeated:</span>\n                    ");
			__builder.OpenElement(177, "span");
			__builder.AddContent(178, Stats.SideSchemesDefeated);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(179, "\n            \n            \n            ");
			__builder.OpenElement(180, "div");
			__builder.AddAttribute(181, "class", "stat-section");
			__builder.AddMarkupContent(182, "<h3>Encounter Deck</h3>\n                ");
			__builder.OpenElement(183, "div");
			__builder.AddAttribute(184, "class", "stat-row");
			__builder.AddMarkupContent(185, "<span>Encounter Cards:</span>\n                    ");
			__builder.OpenElement(186, "span");
			__builder.AddContent(187, Stats.EncounterCardsDrawn);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(188, "\n                ");
			__builder.OpenElement(189, "div");
			__builder.AddAttribute(190, "class", "stat-row");
			__builder.AddMarkupContent(191, "<span>Treacheries:</span>\n                    ");
			__builder.OpenElement(192, "span");
			__builder.AddContent(193, Stats.TreacheryCardsRevealed);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(194, "\n                ");
			__builder.OpenElement(195, "div");
			__builder.AddAttribute(196, "class", "stat-row");
			__builder.AddMarkupContent(197, "<span>Boost Cards:</span>\n                    ");
			__builder.OpenElement(198, "span");
			__builder.AddContent(199, Stats.BoostCardsDrawn);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(200, "\n                ");
			__builder.OpenElement(201, "div");
			__builder.AddAttribute(202, "class", "stat-row");
			__builder.AddMarkupContent(203, "<span>Resources Generated:</span>\n                    ");
			__builder.OpenElement(204, "span");
			__builder.AddContent(205, Stats.TotalResourcesGenerated);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			if (Stats.StatusEffectsApplied > 0)
			{
				__builder.OpenElement(206, "div");
				__builder.AddAttribute(207, "class", "stat-section");
				__builder.AddMarkupContent(208, "<h3>Status Effects</h3>");
				if (Stats.TimesStunned > 0)
				{
					__builder.OpenElement(209, "div");
					__builder.AddAttribute(210, "class", "stat-row");
					__builder.AddMarkupContent(211, "<span>Times Stunned:</span>\n                            ");
					__builder.OpenElement(212, "span");
					__builder.AddContent(213, Stats.TimesStunned);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				if (Stats.TimesConfused > 0)
				{
					__builder.OpenElement(214, "div");
					__builder.AddAttribute(215, "class", "stat-row");
					__builder.AddMarkupContent(216, "<span>Times Confused:</span>\n                            ");
					__builder.OpenElement(217, "span");
					__builder.AddContent(218, Stats.TimesConfused);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				if (Stats.TimesTough > 0)
				{
					__builder.OpenElement(219, "div");
					__builder.AddAttribute(220, "class", "stat-row");
					__builder.AddMarkupContent(221, "<span>Times Tough:</span>\n                            ");
					__builder.OpenElement(222, "span");
					__builder.AddContent(223, Stats.TimesTough);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.OpenElement(224, "div");
				__builder.AddAttribute(225, "class", "stat-row");
				__builder.AddMarkupContent(226, "<span>Total Applied:</span>\n                        ");
				__builder.OpenElement(227, "span");
				__builder.AddContent(228, Stats.StatusEffectsApplied);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			if (Stats.MostPlayedCards.Any())
			{
				__builder.OpenElement(229, "div");
				__builder.AddAttribute(230, "class", "most-used-section");
				__builder.AddMarkupContent(231, "<h3>Most Played Cards</h3>\n                ");
				__builder.OpenElement(232, "div");
				__builder.AddAttribute(233, "class", "card-list");
				foreach (MostUsedCardDto mostPlayedCard in Stats.MostPlayedCards)
				{
					__builder.OpenElement(234, "div");
					__builder.AddAttribute(235, "class", "card-stat-item");
					__builder.OpenElement(236, "span");
					__builder.AddAttribute(237, "class", "card-name");
					__builder.AddContent(238, mostPlayedCard.CardName);
					__builder.CloseElement();
					__builder.AddMarkupContent(239, "\n                            ");
					__builder.OpenElement(240, "span");
					__builder.AddAttribute(241, "class", "card-type");
					__builder.AddContent(242, "(");
					__builder.AddContent(243, mostPlayedCard.CardType);
					__builder.AddContent(244, ")");
					__builder.CloseElement();
					__builder.AddMarkupContent(245, "\n                            ");
					__builder.OpenElement(246, "span");
					__builder.AddAttribute(247, "class", "card-count");
					__builder.AddContent(248, "x");
					__builder.AddContent(249, mostPlayedCard.Count);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (Stats.MostDrawnCards.Any())
			{
				__builder.OpenElement(250, "div");
				__builder.AddAttribute(251, "class", "most-used-section");
				__builder.AddMarkupContent(252, "<h3>Most Drawn Cards</h3>\n                ");
				__builder.OpenElement(253, "div");
				__builder.AddAttribute(254, "class", "card-list");
				foreach (MostUsedCardDto mostDrawnCard in Stats.MostDrawnCards)
				{
					__builder.OpenElement(255, "div");
					__builder.AddAttribute(256, "class", "card-stat-item");
					__builder.OpenElement(257, "span");
					__builder.AddAttribute(258, "class", "card-name");
					__builder.AddContent(259, mostDrawnCard.CardName);
					__builder.CloseElement();
					__builder.AddMarkupContent(260, "\n                            ");
					__builder.OpenElement(261, "span");
					__builder.AddAttribute(262, "class", "card-type");
					__builder.AddContent(263, "(");
					__builder.AddContent(264, mostDrawnCard.CardType);
					__builder.AddContent(265, ")");
					__builder.CloseElement();
					__builder.AddMarkupContent(266, "\n                            ");
					__builder.OpenElement(267, "span");
					__builder.AddAttribute(268, "class", "card-count");
					__builder.AddContent(269, "x");
					__builder.AddContent(270, mostDrawnCard.Count);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (Stats.HeroCardsPlayed.Any())
			{
				__builder.OpenElement(271, "div");
				__builder.AddAttribute(272, "class", "detailed-stats");
				__builder.AddMarkupContent(273, "<h3>Hero Cards Played (Click to expand)</h3>\n                ");
				__builder.OpenElement(274, "details");
				__builder.AddMarkupContent(275, "<summary>View Detailed Card Statistics</summary>\n                    ");
				__builder.OpenElement(276, "table");
				__builder.AddAttribute(277, "class", "stats-table");
				__builder.AddMarkupContent(278, "<thead><tr><th>Card Name</th>\n                                <th>Type</th>\n                                <th>Aspect</th>\n                                <th>Times Played</th>\n                                <th>First Turn</th>\n                                <th>Avg Turn</th></tr></thead>\n                        ");
				__builder.OpenElement(279, "tbody");
				foreach (CardStatDto item in Stats.HeroCardsPlayed.OrderByDescending((CardStatDto c) => c.TimesPlayed))
				{
					__builder.OpenElement(280, "tr");
					__builder.OpenElement(281, "td");
					__builder.AddContent(282, item.CardName);
					__builder.CloseElement();
					__builder.AddMarkupContent(283, "\n                                    ");
					__builder.OpenElement(284, "td");
					__builder.AddContent(285, item.CardType);
					__builder.CloseElement();
					__builder.AddMarkupContent(286, "\n                                    ");
					__builder.OpenElement(287, "td");
					__builder.AddContent(288, item.Aspect);
					__builder.CloseElement();
					__builder.AddMarkupContent(289, "\n                                    ");
					__builder.OpenElement(290, "td");
					__builder.AddContent(291, item.TimesPlayed);
					__builder.CloseElement();
					__builder.AddMarkupContent(292, "\n                                    ");
					__builder.OpenElement(293, "td");
					__builder.AddContent(294, item.FirstPlayedTurn);
					__builder.CloseElement();
					__builder.AddMarkupContent(295, "\n                                    ");
					__builder.OpenElement(296, "td");
					__builder.AddContent(297, item.AverageTurnPlayed.ToString("F1"));
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (Stats.VillainCardsRevealed.Any())
			{
				__builder.OpenElement(298, "div");
				__builder.AddAttribute(299, "class", "detailed-stats");
				__builder.AddMarkupContent(300, "<h3>Villain Cards Revealed (Click to expand)</h3>\n                ");
				__builder.OpenElement(301, "details");
				__builder.AddMarkupContent(302, "<summary>View Villain Card Statistics</summary>\n                    ");
				__builder.OpenElement(303, "table");
				__builder.AddAttribute(304, "class", "stats-table");
				__builder.AddMarkupContent(305, "<thead><tr><th>Card Name</th>\n                                <th>Type</th>\n                                <th>Times Revealed</th>\n                                <th>First Turn</th>\n                                <th>Avg Turn</th></tr></thead>\n                        ");
				__builder.OpenElement(306, "tbody");
				foreach (CardStatDto item2 in Stats.VillainCardsRevealed.OrderByDescending((CardStatDto c) => c.TimesPlayed))
				{
					__builder.OpenElement(307, "tr");
					__builder.OpenElement(308, "td");
					__builder.AddContent(309, item2.CardName);
					__builder.CloseElement();
					__builder.AddMarkupContent(310, "\n                                    ");
					__builder.OpenElement(311, "td");
					__builder.AddContent(312, item2.CardType);
					__builder.CloseElement();
					__builder.AddMarkupContent(313, "\n                                    ");
					__builder.OpenElement(314, "td");
					__builder.AddContent(315, item2.TimesPlayed);
					__builder.CloseElement();
					__builder.AddMarkupContent(316, "\n                                    ");
					__builder.OpenElement(317, "td");
					__builder.AddContent(318, item2.FirstPlayedTurn);
					__builder.CloseElement();
					__builder.AddMarkupContent(319, "\n                                    ");
					__builder.OpenElement(320, "td");
					__builder.AddContent(321, item2.AverageTurnPlayed.ToString("F1"));
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.OpenElement(322, "div");
			__builder.AddAttribute(323, "class", "button-section");
			__builder.OpenElement(324, "button");
			__builder.AddAttribute(325, "class", "btn-primary");
			__builder.AddAttribute(326, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, OnReturnToLobby));
			__builder.AddContent(327, "Return to Lobby");
			__builder.CloseElement();
			__builder.AddMarkupContent(328, "\n            ");
			__builder.OpenElement(329, "button");
			__builder.AddAttribute(330, "class", "btn-secondary");
			__builder.AddAttribute(331, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, ToggleGameBoard));
			__builder.AddContent(332, ShowGameBoard ? "Hide" : "Show");
			__builder.AddContent(333, " Game Board");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(334, "<style>\n    .game-stats-container {\n        padding: 20px;\n        max-width: 1200px;\n        margin: 0 auto;\n    }\n    \n    .stats-title {\n        text-align: center;\n        color: var(--primary-color);\n        margin-bottom: 10px;\n    }\n    \n    .result-message {\n        text-align: center;\n        font-size: 1.2em;\n        margin-bottom: 20px;\n        color: var(--text-secondary);\n    }\n    \n    .stats-grid {\n        display: grid;\n        grid-template-columns: repeat(auto-fit, minmax(300px, 1fr));\n        gap: 20px;\n        margin-bottom: 30px;\n    }\n    \n    .stat-section {\n        background: var(--card-bg);\n        border: 1px solid var(--border-color);\n        border-radius: 8px;\n        padding: 15px;\n    }\n    \n    .stat-section h3 {\n        margin-top: 0;\n        color: var(--primary-color);\n        border-bottom: 1px solid var(--border-color);\n        padding-bottom: 5px;\n    }\n    \n    .stat-row {\n        display: flex;\n        justify-content: space-between;\n        padding: 5px 0;\n        border-bottom: 1px solid rgba(255, 255, 255, 0.05);\n    }\n    \n    .stat-row:last-child {\n        border-bottom: none;\n    }\n    \n    .most-used-section {\n        background: var(--card-bg);\n        border: 1px solid var(--border-color);\n        border-radius: 8px;\n        padding: 15px;\n        margin-bottom: 20px;\n    }\n    \n    .card-list {\n        display: flex;\n        flex-direction: column;\n        gap: 10px;\n    }\n    \n    .card-stat-item {\n        display: flex;\n        gap: 10px;\n        padding: 5px;\n        background: rgba(0, 0, 0, 0.2);\n        border-radius: 4px;\n    }\n    \n    .card-name {\n        flex: 1;\n        font-weight: bold;\n    }\n    \n    .card-type {\n        color: var(--text-secondary);\n    }\n    \n    .card-count {\n        color: var(--primary-color);\n        font-weight: bold;\n    }\n    \n    .detailed-stats {\n        background: var(--card-bg);\n        border: 1px solid var(--border-color);\n        border-radius: 8px;\n        padding: 15px;\n        margin-bottom: 20px;\n    }\n    \n    .detailed-stats summary {\n        cursor: pointer;\n        padding: 10px;\n        background: rgba(0, 0, 0, 0.2);\n        border-radius: 4px;\n        margin-top: 10px;\n    }\n    \n    .stats-table {\n        width: 100%;\n        margin-top: 15px;\n        border-collapse: collapse;\n    }\n    \n    .stats-table th,\n    .stats-table td {\n        padding: 8px;\n        text-align: left;\n        border-bottom: 1px solid var(--border-color);\n    }\n    \n    .stats-table th {\n        background: rgba(0, 0, 0, 0.3);\n        font-weight: bold;\n    }\n    \n    .button-section {\n        display: flex;\n        gap: 15px;\n        justify-content: center;\n        margin-top: 30px;\n    }\n    \n    .btn-primary,\n    .btn-secondary {\n        padding: 10px 20px;\n        border: none;\n        border-radius: 4px;\n        cursor: pointer;\n        font-size: 1em;\n        transition: all 0.3s;\n    }\n    \n    .btn-primary {\n        background: var(--primary-color);\n        color: white;\n    }\n    \n    .btn-primary:hover {\n        opacity: 0.8;\n    }\n    \n    .btn-secondary {\n        background: var(--secondary-color, #666);\n        color: white;\n    }\n    \n    .btn-secondary:hover {\n        opacity: 0.8;\n    }\n</style>");
	}
}
