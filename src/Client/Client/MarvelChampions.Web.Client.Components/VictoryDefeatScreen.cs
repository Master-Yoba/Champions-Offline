using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components;

public class VictoryDefeatScreen : ComponentBase
{
	public class GameEndStats
	{
		public string Duration { get; set; } = "0:00";

		public int TotalTurns { get; set; }

		public int HealthRemaining { get; set; }

		public int TotalDamageDealt { get; set; }

		public int TotalThreatRemoved { get; set; }

		public int MinionsDefeated { get; set; }

		public int Score { get; set; }

		public string? DefeatReason { get; set; }

		public int VillainHealthPercent { get; set; }

		public string? VillainName { get; set; }
	}

	public class Achievement
	{
		public string Icon { get; set; } = "";

		public string Name { get; set; } = "";
	}

	[Parameter]
	public bool IsVisible { get; set; }

	[Parameter]
	public bool IsVictory { get; set; }

	[Parameter]
	public GameEndStats GameStats { get; set; } = new GameEndStats();

	[Parameter]
	public List<Achievement>? UnlockedAchievements { get; set; }

	[Parameter]
	public EventCallback OnPlayAgain { get; set; }

	[Parameter]
	public EventCallback OnReturnToLobby { get; set; }

	[Parameter]
	public EventCallback OnClose { get; set; }

	[Inject]
	private IToastService ToastService { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	[Inject]
	private AchievementService Achievements { get; set; }

	[Inject]
	private AnimationService Animations { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (IsVisible)
		{
			__builder.OpenElement(0, "div");
			__builder.AddAttribute(1, "class", "victory-defeat-overlay " + (IsVictory ? "victory" : "defeat"));
			__builder.AddAttribute(2, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)HandleClose));
			__builder.OpenElement(3, "div");
			__builder.AddAttribute(4, "class", "victory-defeat-modal " + (IsVictory ? "victory-burst" : "defeat-fade"));
			__builder.AddEventStopPropagationAttribute(5, "onclick", value: true);
			__builder.OpenElement(6, "button");
			__builder.AddAttribute(7, "class", "modal-close");
			__builder.AddAttribute(8, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)HandleClose));
			__builder.AddAttribute(9, "title", "Close");
			__builder.AddMarkupContent(10, "<span>&times;</span>");
			__builder.CloseElement();
			if (IsVictory)
			{
				__builder.OpenElement(11, "div");
				__builder.AddAttribute(12, "class", "victory-content");
				__builder.OpenElement(13, "div");
				__builder.AddAttribute(14, "class", "result-header victory");
				__builder.AddMarkupContent(15, "<div class=\"result-icon\"><span class=\"trophy-icon\">&#127942;</span></div>\n                        ");
				__builder.AddMarkupContent(16, "<h1>VICTORY</h1>\n                        ");
				__builder.OpenElement(17, "p");
				__builder.AddAttribute(18, "class", "result-subtitle");
				__builder.AddContent(19, GameStats.VillainName ?? "The villain");
				__builder.AddContent(20, " has been defeated!");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(21, "\n\n                    \n                    ");
				__builder.OpenElement(22, "div");
				__builder.AddAttribute(23, "class", "score-display");
				__builder.AddMarkupContent(24, "<span class=\"score-label\">Final Score</span>\n                        ");
				__builder.OpenElement(25, "span");
				__builder.AddAttribute(26, "class", "score-value");
				__builder.AddContent(27, GameStats.Score);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(28, "\n\n                    \n                    ");
				__builder.OpenElement(29, "div");
				__builder.AddAttribute(30, "class", "stats-grid");
				__builder.OpenElement(31, "div");
				__builder.AddAttribute(32, "class", "stat-item");
				__builder.AddMarkupContent(33, "<span class=\"stat-icon\">&#128337;</span>\n                            ");
				__builder.OpenElement(34, "span");
				__builder.AddAttribute(35, "class", "stat-value");
				__builder.AddContent(36, GameStats.Duration);
				__builder.CloseElement();
				__builder.AddMarkupContent(37, "\n                            ");
				__builder.AddMarkupContent(38, "<span class=\"stat-label\">Time</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(39, "\n                        ");
				__builder.OpenElement(40, "div");
				__builder.AddAttribute(41, "class", "stat-item");
				__builder.AddMarkupContent(42, "<span class=\"stat-icon\">&#128260;</span>\n                            ");
				__builder.OpenElement(43, "span");
				__builder.AddAttribute(44, "class", "stat-value");
				__builder.AddContent(45, GameStats.TotalTurns);
				__builder.CloseElement();
				__builder.AddMarkupContent(46, "\n                            ");
				__builder.AddMarkupContent(47, "<span class=\"stat-label\">Turns</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(48, "\n                        ");
				__builder.OpenElement(49, "div");
				__builder.AddAttribute(50, "class", "stat-item");
				__builder.AddMarkupContent(51, "<span class=\"stat-icon\">&#10084;</span>\n                            ");
				__builder.OpenElement(52, "span");
				__builder.AddAttribute(53, "class", "stat-value");
				__builder.AddContent(54, GameStats.HealthRemaining);
				__builder.CloseElement();
				__builder.AddMarkupContent(55, "\n                            ");
				__builder.AddMarkupContent(56, "<span class=\"stat-label\">Health Left</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(57, "\n                        ");
				__builder.OpenElement(58, "div");
				__builder.AddAttribute(59, "class", "stat-item");
				__builder.AddMarkupContent(60, "<span class=\"stat-icon\">&#9889;</span>\n                            ");
				__builder.OpenElement(61, "span");
				__builder.AddAttribute(62, "class", "stat-value");
				__builder.AddContent(63, GameStats.TotalDamageDealt);
				__builder.CloseElement();
				__builder.AddMarkupContent(64, "\n                            ");
				__builder.AddMarkupContent(65, "<span class=\"stat-label\">Damage</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(66, "\n                        ");
				__builder.OpenElement(67, "div");
				__builder.AddAttribute(68, "class", "stat-item");
				__builder.AddMarkupContent(69, "<span class=\"stat-icon\">&#128737;</span>\n                            ");
				__builder.OpenElement(70, "span");
				__builder.AddAttribute(71, "class", "stat-value");
				__builder.AddContent(72, GameStats.TotalThreatRemoved);
				__builder.CloseElement();
				__builder.AddMarkupContent(73, "\n                            ");
				__builder.AddMarkupContent(74, "<span class=\"stat-label\">Thwarted</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(75, "\n                        ");
				__builder.OpenElement(76, "div");
				__builder.AddAttribute(77, "class", "stat-item");
				__builder.AddMarkupContent(78, "<span class=\"stat-icon\">&#128128;</span>\n                            ");
				__builder.OpenElement(79, "span");
				__builder.AddAttribute(80, "class", "stat-value");
				__builder.AddContent(81, GameStats.MinionsDefeated);
				__builder.CloseElement();
				__builder.AddMarkupContent(82, "\n                            ");
				__builder.AddMarkupContent(83, "<span class=\"stat-label\">Minions</span>");
				__builder.CloseElement();
				__builder.CloseElement();
				List<Achievement>? unlockedAchievements = UnlockedAchievements;
				if (unlockedAchievements != null && unlockedAchievements.Any())
				{
					__builder.OpenElement(84, "div");
					__builder.AddAttribute(85, "class", "achievements-section");
					__builder.AddMarkupContent(86, "<h4>Achievements Unlocked</h4>\n                            ");
					__builder.OpenElement(87, "div");
					__builder.AddAttribute(88, "class", "achievement-list");
					foreach (Achievement unlockedAchievement in UnlockedAchievements)
					{
						__builder.OpenElement(89, "div");
						__builder.AddAttribute(90, "class", "achievement-badge");
						__builder.OpenElement(91, "span");
						__builder.AddAttribute(92, "class", "achievement-icon");
						__builder.AddContent(93, unlockedAchievement.Icon);
						__builder.CloseElement();
						__builder.AddMarkupContent(94, "\n                                        ");
						__builder.OpenElement(95, "span");
						__builder.AddAttribute(96, "class", "achievement-name");
						__builder.AddContent(97, unlockedAchievement.Name);
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.OpenElement(98, "div");
				__builder.AddAttribute(99, "class", "action-buttons");
				__builder.OpenElement(100, "button");
				__builder.AddAttribute(101, "class", "btn-action primary");
				__builder.AddAttribute(102, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)PlayAgain));
				__builder.AddMarkupContent(103, "<span class=\"btn-icon\">&#8634;</span>\n                            ");
				__builder.AddMarkupContent(104, "<span>Play Again</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(105, "\n                        ");
				__builder.OpenElement(106, "button");
				__builder.AddAttribute(107, "class", "btn-action secondary");
				__builder.AddAttribute(108, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ShareResult));
				__builder.AddMarkupContent(109, "<span class=\"btn-icon\">&#128279;</span>\n                            ");
				__builder.AddMarkupContent(110, "<span>Share</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(111, "\n                        ");
				__builder.OpenElement(112, "button");
				__builder.AddAttribute(113, "class", "btn-action tertiary");
				__builder.AddAttribute(114, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ReturnToLobby));
				__builder.AddMarkupContent(115, "<span class=\"btn-icon\">&#127968;</span>\n                            ");
				__builder.AddMarkupContent(116, "<span>Home</span>");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(117, "div");
				__builder.AddAttribute(118, "class", "defeat-content");
				__builder.OpenElement(119, "div");
				__builder.AddAttribute(120, "class", "result-header defeat");
				__builder.AddMarkupContent(121, "<div class=\"result-icon defeat\"><span class=\"defeat-icon\">&#128542;</span></div>\n                        ");
				__builder.AddMarkupContent(122, "<h1>DEFEATED</h1>\n                        ");
				__builder.OpenElement(123, "p");
				__builder.AddAttribute(124, "class", "result-subtitle");
				__builder.AddContent(125, GameStats.VillainName ?? "The villain");
				__builder.AddContent(126, " prevails... for now.");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(127, "\n\n                    \n                    ");
				__builder.OpenElement(128, "div");
				__builder.AddAttribute(129, "class", "defeat-reason");
				__builder.AddMarkupContent(130, "<span class=\"reason-label\">Cause of Defeat</span>\n                        ");
				__builder.OpenElement(131, "span");
				__builder.AddAttribute(132, "class", "reason-text");
				__builder.AddContent(133, GameStats.DefeatReason ?? "Unknown");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(134, "\n\n                    \n                    ");
				__builder.OpenElement(135, "div");
				__builder.AddAttribute(136, "class", "progress-section");
				__builder.AddMarkupContent(137, "<span class=\"progress-label\">You got the villain down to</span>\n                        ");
				__builder.OpenElement(138, "div");
				__builder.AddAttribute(139, "class", "villain-health-bar");
				__builder.OpenElement(140, "div");
				__builder.AddAttribute(141, "class", "health-fill");
				__builder.AddAttribute(142, "style", "width: " + GameStats.VillainHealthPercent + "%");
				__builder.CloseElement();
				__builder.AddMarkupContent(143, "\n                            ");
				__builder.OpenElement(144, "span");
				__builder.AddAttribute(145, "class", "health-text");
				__builder.AddContent(146, GameStats.VillainHealthPercent);
				__builder.AddContent(147, "% remaining");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(148, "\n\n                    \n                    ");
				__builder.OpenElement(149, "div");
				__builder.AddAttribute(150, "class", "stats-grid");
				__builder.OpenElement(151, "div");
				__builder.AddAttribute(152, "class", "stat-item");
				__builder.AddMarkupContent(153, "<span class=\"stat-icon\">&#128337;</span>\n                            ");
				__builder.OpenElement(154, "span");
				__builder.AddAttribute(155, "class", "stat-value");
				__builder.AddContent(156, GameStats.Duration);
				__builder.CloseElement();
				__builder.AddMarkupContent(157, "\n                            ");
				__builder.AddMarkupContent(158, "<span class=\"stat-label\">Time</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(159, "\n                        ");
				__builder.OpenElement(160, "div");
				__builder.AddAttribute(161, "class", "stat-item");
				__builder.AddMarkupContent(162, "<span class=\"stat-icon\">&#128260;</span>\n                            ");
				__builder.OpenElement(163, "span");
				__builder.AddAttribute(164, "class", "stat-value");
				__builder.AddContent(165, GameStats.TotalTurns);
				__builder.CloseElement();
				__builder.AddMarkupContent(166, "\n                            ");
				__builder.AddMarkupContent(167, "<span class=\"stat-label\">Turns</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(168, "\n                        ");
				__builder.OpenElement(169, "div");
				__builder.AddAttribute(170, "class", "stat-item");
				__builder.AddMarkupContent(171, "<span class=\"stat-icon\">&#9889;</span>\n                            ");
				__builder.OpenElement(172, "span");
				__builder.AddAttribute(173, "class", "stat-value");
				__builder.AddContent(174, GameStats.TotalDamageDealt);
				__builder.CloseElement();
				__builder.AddMarkupContent(175, "\n                            ");
				__builder.AddMarkupContent(176, "<span class=\"stat-label\">Damage</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(177, "\n                        ");
				__builder.OpenElement(178, "div");
				__builder.AddAttribute(179, "class", "stat-item");
				__builder.AddMarkupContent(180, "<span class=\"stat-icon\">&#128737;</span>\n                            ");
				__builder.OpenElement(181, "span");
				__builder.AddAttribute(182, "class", "stat-value");
				__builder.AddContent(183, GameStats.TotalThreatRemoved);
				__builder.CloseElement();
				__builder.AddMarkupContent(184, "\n                            ");
				__builder.AddMarkupContent(185, "<span class=\"stat-label\">Thwarted</span>");
				__builder.CloseElement();
				__builder.CloseElement();
				if (GetDefeatTips().Any())
				{
					__builder.OpenElement(186, "div");
					__builder.AddAttribute(187, "class", "tips-section");
					__builder.AddMarkupContent(188, "<h4>Tips for Next Time</h4>\n                            ");
					__builder.OpenElement(189, "ul");
					__builder.AddAttribute(190, "class", "tips-list");
					foreach (string defeatTip in GetDefeatTips())
					{
						__builder.OpenElement(191, "li");
						__builder.AddContent(192, defeatTip);
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.OpenElement(193, "div");
				__builder.AddAttribute(194, "class", "action-buttons");
				__builder.OpenElement(195, "button");
				__builder.AddAttribute(196, "class", "btn-action primary defeat");
				__builder.AddAttribute(197, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)TryAgain));
				__builder.AddMarkupContent(198, "<span class=\"btn-icon\">&#8634;</span>\n                            ");
				__builder.AddMarkupContent(199, "<span>Try Again</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(200, "\n                        ");
				__builder.OpenElement(201, "button");
				__builder.AddAttribute(202, "class", "btn-action secondary");
				__builder.AddAttribute(203, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ReturnToLobby));
				__builder.AddMarkupContent(204, "<span class=\"btn-icon\">&#127968;</span>\n                            ");
				__builder.AddMarkupContent(205, "<span>Change Setup</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(206, "\n                        ");
				__builder.OpenElement(207, "button");
				__builder.AddAttribute(208, "class", "btn-action tertiary");
				__builder.AddAttribute(209, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ViewReplay));
				__builder.AddMarkupContent(210, "<span class=\"btn-icon\">&#127909;</span>\n                            ");
				__builder.AddMarkupContent(211, "<span>Replays</span>");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(212, "<style>\n    .victory-defeat-overlay {\n        position: fixed;\n        top: 0;\n        left: 0;\n        right: 0;\n        bottom: 0;\n        background: rgba(0, 0, 0, 0.9);\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        z-index: 10000;\n        backdrop-filter: blur(8px);\n        animation: fadeIn 0.3s ease-out;\n    }\n\n    .victory-defeat-overlay.victory {\n        background: radial-gradient(ellipse at center, rgba(251, 191, 36, 0.15) 0%, rgba(0, 0, 0, 0.95) 70%);\n    }\n\n    .victory-defeat-overlay.defeat {\n        background: radial-gradient(ellipse at center, rgba(220, 38, 38, 0.15) 0%, rgba(0, 0, 0, 0.95) 70%);\n    }\n\n    .victory-defeat-modal {\n        background: linear-gradient(180deg, #1a1a2e 0%, #0f0f1a 100%);\n        border: 2px solid;\n        border-radius: 24px;\n        padding: 0;\n        max-width: 540px;\n        width: 90%;\n        max-height: 90vh;\n        overflow-y: auto;\n        box-shadow: 0 25px 80px rgba(0, 0, 0, 0.8);\n        position: relative;\n        animation: slideUp 0.4s ease-out;\n    }\n\n    .victory-defeat-modal.victory-burst {\n        border-color: rgba(251, 191, 36, 0.5);\n    }\n\n    .victory-defeat-modal.defeat-fade {\n        border-color: rgba(220, 38, 38, 0.5);\n    }\n\n    .modal-close {\n        position: absolute;\n        top: 16px;\n        right: 16px;\n        width: 36px;\n        height: 36px;\n        border-radius: 50%;\n        background: rgba(255, 255, 255, 0.1);\n        border: none;\n        color: rgba(255, 255, 255, 0.6);\n        font-size: 1.5rem;\n        cursor: pointer;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        transition: all 0.2s;\n        z-index: 10;\n    }\n\n    .modal-close:hover {\n        background: rgba(255, 255, 255, 0.2);\n        color: #fff;\n    }\n\n    .victory-content, .defeat-content {\n        padding: 2.5rem 2rem 2rem;\n    }\n\n    /* Result Header */\n    .result-header {\n        text-align: center;\n        margin-bottom: 1.5rem;\n    }\n\n    .result-icon {\n        width: 80px;\n        height: 80px;\n        margin: 0 auto 1rem;\n        border-radius: 50%;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        font-size: 2.5rem;\n    }\n\n    .result-header.victory .result-icon {\n        background: linear-gradient(135deg, #fbbf24, #f59e0b);\n        box-shadow: 0 0 40px rgba(251, 191, 36, 0.4);\n    }\n\n    .result-header.defeat .result-icon {\n        background: linear-gradient(135deg, #dc2626, #991b1b);\n        box-shadow: 0 0 40px rgba(220, 38, 38, 0.4);\n    }\n\n    .result-header h1 {\n        font-size: 2.5rem;\n        font-weight: 800;\n        letter-spacing: 0.1em;\n        margin: 0 0 0.5rem;\n    }\n\n    .result-header.victory h1 {\n        background: linear-gradient(135deg, #fbbf24, #f59e0b);\n        -webkit-background-clip: text;\n        -webkit-text-fill-color: transparent;\n        background-clip: text;\n    }\n\n    .result-header.defeat h1 {\n        background: linear-gradient(135deg, #f87171, #dc2626);\n        -webkit-background-clip: text;\n        -webkit-text-fill-color: transparent;\n        background-clip: text;\n    }\n\n    .result-subtitle {\n        color: rgba(255, 255, 255, 0.6);\n        margin: 0;\n        font-size: 1rem;\n    }\n\n    /* Score Display (Victory) */\n    .score-display {\n        background: rgba(251, 191, 36, 0.1);\n        border: 1px solid rgba(251, 191, 36, 0.3);\n        border-radius: 16px;\n        padding: 1rem 1.5rem;\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        margin-bottom: 1.5rem;\n    }\n\n    .score-label {\n        color: rgba(255, 255, 255, 0.6);\n        font-size: 0.9rem;\n        text-transform: uppercase;\n        letter-spacing: 0.05em;\n    }\n\n    .score-value {\n        font-size: 2rem;\n        font-weight: 700;\n        color: #fbbf24;\n    }\n\n    /* Defeat Reason */\n    .defeat-reason {\n        background: rgba(220, 38, 38, 0.1);\n        border: 1px solid rgba(220, 38, 38, 0.3);\n        border-radius: 12px;\n        padding: 1rem 1.25rem;\n        margin-bottom: 1.5rem;\n        display: flex;\n        flex-direction: column;\n        gap: 0.25rem;\n    }\n\n    .reason-label {\n        font-size: 0.75rem;\n        color: rgba(255, 255, 255, 0.5);\n        text-transform: uppercase;\n        letter-spacing: 0.05em;\n    }\n\n    .reason-text {\n        color: #f87171;\n        font-weight: 500;\n    }\n\n    /* Progress Section (Defeat) */\n    .progress-section {\n        margin-bottom: 1.5rem;\n        text-align: center;\n    }\n\n    .progress-label {\n        display: block;\n        color: rgba(255, 255, 255, 0.5);\n        font-size: 0.85rem;\n        margin-bottom: 0.5rem;\n    }\n\n    .villain-health-bar {\n        height: 32px;\n        background: rgba(255, 255, 255, 0.1);\n        border-radius: 16px;\n        overflow: hidden;\n        position: relative;\n    }\n\n    .health-fill {\n        height: 100%;\n        background: linear-gradient(90deg, #dc2626, #f87171);\n        border-radius: 16px;\n        transition: width 1s ease-out;\n    }\n\n    .health-text {\n        position: absolute;\n        top: 50%;\n        left: 50%;\n        transform: translate(-50%, -50%);\n        color: #fff;\n        font-weight: 600;\n        font-size: 0.85rem;\n        text-shadow: 0 1px 3px rgba(0, 0, 0, 0.5);\n    }\n\n    /* Stats Grid */\n    .stats-grid {\n        display: grid;\n        grid-template-columns: repeat(3, 1fr);\n        gap: 12px;\n        margin-bottom: 1.5rem;\n    }\n\n    .stat-item {\n        background: rgba(255, 255, 255, 0.03);\n        border: 1px solid rgba(255, 255, 255, 0.08);\n        border-radius: 12px;\n        padding: 1rem 0.75rem;\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        gap: 0.25rem;\n        transition: all 0.2s;\n    }\n\n    .stat-item:hover {\n        background: rgba(255, 255, 255, 0.06);\n        border-color: rgba(255, 255, 255, 0.15);\n    }\n\n    .stat-icon {\n        font-size: 1.25rem;\n        margin-bottom: 0.25rem;\n    }\n\n    .stat-value {\n        font-size: 1.5rem;\n        font-weight: 700;\n        color: #fff;\n        line-height: 1;\n    }\n\n    .stat-label {\n        font-size: 0.7rem;\n        color: rgba(255, 255, 255, 0.5);\n        text-transform: uppercase;\n        letter-spacing: 0.03em;\n    }\n\n    /* Achievements */\n    .achievements-section {\n        background: rgba(139, 92, 246, 0.1);\n        border: 1px solid rgba(139, 92, 246, 0.3);\n        border-radius: 12px;\n        padding: 1rem;\n        margin-bottom: 1.5rem;\n    }\n\n    .achievements-section h4 {\n        color: #a78bfa;\n        font-size: 0.85rem;\n        text-transform: uppercase;\n        letter-spacing: 0.05em;\n        margin: 0 0 0.75rem;\n    }\n\n    .achievement-list {\n        display: flex;\n        flex-wrap: wrap;\n        gap: 8px;\n        justify-content: center;\n    }\n\n    .achievement-badge {\n        background: rgba(139, 92, 246, 0.2);\n        border-radius: 20px;\n        padding: 0.4rem 0.75rem;\n        display: flex;\n        align-items: center;\n        gap: 6px;\n        animation: slideInFromBottom 0.5s ease-out;\n    }\n\n    .achievement-icon {\n        font-size: 1rem;\n    }\n\n    .achievement-name {\n        font-size: 0.85rem;\n        font-weight: 500;\n        color: white;\n    }\n\n    /* Tips Section */\n    .tips-section {\n        background: rgba(59, 130, 246, 0.1);\n        border: 1px solid rgba(59, 130, 246, 0.2);\n        border-radius: 12px;\n        padding: 1rem;\n        margin-bottom: 1.5rem;\n        text-align: left;\n    }\n\n    .tips-section h4 {\n        color: #60a5fa;\n        font-size: 0.85rem;\n        text-transform: uppercase;\n        letter-spacing: 0.05em;\n        margin: 0 0 0.75rem;\n    }\n\n    .tips-list {\n        margin: 0;\n        padding-left: 1.25rem;\n        color: rgba(255, 255, 255, 0.7);\n    }\n\n    .tips-list li {\n        margin: 0.5rem 0;\n        font-size: 0.9rem;\n    }\n\n    /* Action Buttons */\n    .action-buttons {\n        display: flex;\n        gap: 10px;\n    }\n\n    .btn-action {\n        flex: 1;\n        padding: 0.875rem 1rem;\n        border-radius: 12px;\n        border: none;\n        cursor: pointer;\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        gap: 0.25rem;\n        transition: all 0.2s;\n        font-family: inherit;\n    }\n\n    .btn-action.primary {\n        background: linear-gradient(135deg, #fbbf24, #f59e0b);\n        color: #1a1a2e;\n    }\n\n    .btn-action.primary:hover {\n        transform: translateY(-2px);\n        box-shadow: 0 8px 25px rgba(251, 191, 36, 0.4);\n    }\n\n    .btn-action.primary.defeat {\n        background: linear-gradient(135deg, #dc2626, #b91c1c);\n        color: #fff;\n    }\n\n    .btn-action.primary.defeat:hover {\n        box-shadow: 0 8px 25px rgba(220, 38, 38, 0.4);\n    }\n\n    .btn-action.secondary {\n        background: rgba(255, 255, 255, 0.1);\n        border: 1px solid rgba(255, 255, 255, 0.2);\n        color: #fff;\n    }\n\n    .btn-action.secondary:hover {\n        background: rgba(255, 255, 255, 0.15);\n    }\n\n    .btn-action.tertiary {\n        background: transparent;\n        border: 1px solid rgba(255, 255, 255, 0.15);\n        color: rgba(255, 255, 255, 0.7);\n    }\n\n    .btn-action.tertiary:hover {\n        border-color: rgba(255, 255, 255, 0.3);\n        color: #fff;\n    }\n\n    .btn-icon {\n        font-size: 1.25rem;\n    }\n\n    .btn-action span:last-child {\n        font-size: 0.8rem;\n        font-weight: 500;\n    }\n\n    /* Animations */\n    @keyframes fadeIn {\n        from { opacity: 0; }\n        to { opacity: 1; }\n    }\n\n    @keyframes slideUp {\n        from {\n            opacity: 0;\n            transform: translateY(30px);\n        }\n        to {\n            opacity: 1;\n            transform: translateY(0);\n        }\n    }\n\n    @keyframes slideInFromBottom {\n        from {\n            transform: translateY(10px);\n            opacity: 0;\n        }\n        to {\n            transform: translateY(0);\n            opacity: 1;\n        }\n    }\n\n    /* Responsive */\n    @media (max-width: 500px) {\n        .victory-defeat-modal {\n            border-radius: 20px;\n        }\n\n        .victory-content, .defeat-content {\n            padding: 2rem 1.25rem 1.5rem;\n        }\n\n        .result-header h1 {\n            font-size: 2rem;\n        }\n\n        .result-icon {\n            width: 64px;\n            height: 64px;\n            font-size: 2rem;\n        }\n\n        .stats-grid {\n            grid-template-columns: repeat(2, 1fr);\n        }\n\n        .stat-value {\n            font-size: 1.25rem;\n        }\n\n        .action-buttons {\n            flex-direction: column;\n        }\n\n        .btn-action {\n            flex-direction: row;\n            justify-content: center;\n        }\n    }\n</style>");
	}

	protected override async Task OnParametersSetAsync()
	{
		if (IsVisible)
		{
			await Task.Delay(100);
			if (IsVictory)
			{
				await Animations.VictoryBurstAnimation("victory-modal");
				await Animations.ShowConfettiEffect();
			}
			else
			{
				await Animations.DefeatFadeAnimation("defeat-modal");
			}
		}
	}

	private async Task PlayAgain()
	{
		await OnPlayAgain.InvokeAsync();
	}

	private async Task TryAgain()
	{
		await OnPlayAgain.InvokeAsync();
	}

	private async Task ReturnToLobby()
	{
		await OnReturnToLobby.InvokeAsync();
	}

	private async Task ShareResult()
	{
		string shareText = (IsVictory ? $"I defeated {GameStats.VillainName} in Marvel Champions! Score: {GameStats.Score}" : $"I was defeated by {GameStats.VillainName} in Marvel Champions after {GameStats.TotalTurns} turns. Time to try again!");
		try
		{
			if (await JSRuntimeExtensions.InvokeAsync<bool>(JS, "eval", new object[1] { "typeof navigator.share === 'function'" }))
			{
				await JS.InvokeVoidAsync("navigator.share", new
				{
					title = "Marvel Champions Result",
					text = shareText,
					url = Navigation.Uri
				});
			}
			else
			{
				await JS.InvokeVoidAsync("navigator.clipboard.writeText", shareText + "\n" + Navigation.Uri);
				ToastService.ShowSuccess("Result copied to clipboard!");
			}
		}
		catch
		{
			try
			{
				await JS.InvokeVoidAsync("navigator.clipboard.writeText", shareText + "\n" + Navigation.Uri);
				ToastService.ShowSuccess("Result copied to clipboard!");
			}
			catch
			{
				ToastService.ShowError("Unable to share result");
			}
		}
	}

	private void ViewReplay()
	{
		Navigation.NavigateTo("/replays");
	}

	private void HandleClose()
	{
		OnClose.InvokeAsync();
	}

	private List<string> GetDefeatTips()
	{
		List<string> list = new List<string>();
		string? defeatReason = GameStats.DefeatReason;
		if (defeatReason != null && defeatReason.Contains("threat"))
		{
			list.Add("Focus more on thwarting the main scheme");
			list.Add("Consider including more Justice cards in your deck");
			list.Add("Use allies to help remove threat");
		}
		else
		{
			string? defeatReason2 = GameStats.DefeatReason;
			if (defeatReason2 != null && defeatReason2.Contains("damage"))
			{
				list.Add("Include more defense and healing cards");
				list.Add("Consider the Protection aspect for better survivability");
				list.Add("Block attacks with allies when possible");
			}
		}
		if (GameStats.MinionsDefeated < 3)
		{
			list.Add("Deal with minions quickly to reduce incoming damage");
		}
		if (GameStats.TotalTurns < 10)
		{
			list.Add("Try to build your board state before engaging the villain");
		}
		return list.Take(3).ToList();
	}
}
