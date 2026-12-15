using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components;

public class AchievementPanel : ComponentBase, IDisposable
{
	private bool isExpanded;

	private string currentTab = "all";

	private AchievementCategory? selectedCategory;

	private Achievement? nextAchievement;

	private bool showUnlockNotification;

	private Achievement? lastUnlockedAchievement;

	private Timer? notificationTimer;

	[Inject]
	private IJSRuntime JSRuntime { get; set; }

	[Inject]
	private AchievementService AchievementService { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "achievement-panel " + (isExpanded ? "expanded" : "collapsed"));
		__builder.OpenElement(2, "div");
		__builder.AddAttribute(3, "class", "achievement-header");
		__builder.AddAttribute(4, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)TogglePanel));
		__builder.AddMarkupContent(5, "<span class=\"achievement-icon\">\ud83c\udfc6</span>\n        ");
		__builder.OpenElement(6, "span");
		__builder.AddAttribute(7, "class", "achievement-stats");
		__builder.AddContent(8, AchievementService.UnlockedCount);
		__builder.AddContent(9, " / ");
		__builder.AddContent(10, AchievementService.TotalAchievements);
		__builder.AddMarkupContent(11, "\n            ");
		__builder.OpenElement(12, "span");
		__builder.AddAttribute(13, "class", "achievement-points");
		__builder.AddContent(14, "(");
		__builder.AddContent(15, AchievementService.TotalPoints);
		__builder.AddContent(16, " pts)");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(17, "\n        ");
		__builder.OpenElement(18, "span");
		__builder.AddAttribute(19, "class", "achievement-progress");
		__builder.OpenElement(20, "div");
		__builder.AddAttribute(21, "class", "progress-bar");
		__builder.OpenElement(22, "div");
		__builder.AddAttribute(23, "class", "progress-fill");
		__builder.AddAttribute(24, "style", "width: " + AchievementService.CompletionPercentage + "%");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		if (isExpanded)
		{
			__builder.OpenElement(25, "div");
			__builder.AddAttribute(26, "class", "achievement-content");
			__builder.OpenElement(27, "div");
			__builder.AddAttribute(28, "class", "achievement-tabs");
			__builder.OpenElement(29, "button");
			__builder.AddAttribute(30, "class", "tab-button " + ((currentTab == "all") ? "active" : ""));
			__builder.AddAttribute(31, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				SetTab("all");
			}));
			__builder.AddMarkupContent(32, "\n                    All\n                ");
			__builder.CloseElement();
			__builder.AddMarkupContent(33, "\n                ");
			__builder.OpenElement(34, "button");
			__builder.AddAttribute(35, "class", "tab-button " + ((currentTab == "unlocked") ? "active" : ""));
			__builder.AddAttribute(36, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				SetTab("unlocked");
			}));
			__builder.AddMarkupContent(37, "\n                    Unlocked\n                ");
			__builder.CloseElement();
			__builder.AddMarkupContent(38, "\n                ");
			__builder.OpenElement(39, "button");
			__builder.AddAttribute(40, "class", "tab-button " + ((currentTab == "locked") ? "active" : ""));
			__builder.AddAttribute(41, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				SetTab("locked");
			}));
			__builder.AddMarkupContent(42, "\n                    Locked\n                ");
			__builder.CloseElement();
			__builder.AddMarkupContent(43, "\n                ");
			__builder.OpenElement(44, "button");
			__builder.AddAttribute(45, "class", "tab-button " + ((currentTab == "recent") ? "active" : ""));
			__builder.AddAttribute(46, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				SetTab("recent");
			}));
			__builder.AddMarkupContent(47, "\n                    Recent\n                ");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(48, "\n\n            ");
			__builder.OpenElement(49, "div");
			__builder.AddAttribute(50, "class", "achievement-categories");
			AchievementCategory[] values = Enum.GetValues<AchievementCategory>();
			foreach (AchievementCategory category in values)
			{
				__builder.OpenElement(51, "button");
				__builder.AddAttribute(52, "class", "category-filter " + ((selectedCategory == category) ? "active" : ""));
				__builder.AddAttribute(53, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					SelectCategory(category);
				}));
				__builder.AddContent(54, GetCategoryIcon(category));
				__builder.AddContent(55, " ");
				__builder.AddContent(56, category);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(57, "\n\n            ");
			__builder.OpenElement(58, "div");
			__builder.AddAttribute(59, "class", "achievement-list");
			foreach (Achievement filteredAchievement in GetFilteredAchievements())
			{
				AchievementProgress progress = AchievementService.GetProgress(filteredAchievement.Id);
				bool flag = AchievementService.IsUnlocked(filteredAchievement.Id);
				__builder.OpenElement(60, "div");
				__builder.AddAttribute(61, "class", "achievement-item " + (flag ? "unlocked" : "locked") + " tier-" + filteredAchievement.Tier.ToString().ToLower());
				__builder.OpenElement(62, "div");
				__builder.AddAttribute(63, "class", "achievement-icon-container");
				__builder.OpenElement(64, "span");
				__builder.AddAttribute(65, "class", "achievement-item-icon");
				__builder.AddContent(66, filteredAchievement.Icon);
				__builder.CloseElement();
				if (filteredAchievement.IsSecret && !flag)
				{
					__builder.AddMarkupContent(67, "<span class=\"secret-badge\">?</span>");
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(68, "\n                        \n                        ");
				__builder.OpenElement(69, "div");
				__builder.AddAttribute(70, "class", "achievement-info");
				__builder.OpenElement(71, "div");
				__builder.AddAttribute(72, "class", "achievement-name");
				if (!filteredAchievement.IsSecret | flag)
				{
					__builder.AddContent(73, filteredAchievement.Name);
				}
				else
				{
					__builder.AddMarkupContent(74, "<span class=\"secret-text\">Secret Achievement</span>");
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(75, "\n                            ");
				__builder.OpenElement(76, "div");
				__builder.AddAttribute(77, "class", "achievement-description");
				if (!filteredAchievement.IsSecret | flag)
				{
					__builder.AddContent(78, filteredAchievement.Description);
				}
				else
				{
					__builder.AddMarkupContent(79, "<span class=\"secret-text\">????????????</span>");
				}
				__builder.CloseElement();
				if (filteredAchievement.ProgressMax > 0 && !flag)
				{
					__builder.OpenElement(80, "div");
					__builder.AddAttribute(81, "class", "achievement-progress-bar");
					__builder.OpenElement(82, "div");
					__builder.AddAttribute(83, "class", "progress-track");
					__builder.OpenElement(84, "div");
					__builder.AddAttribute(85, "class", "progress-current");
					__builder.AddAttribute(86, "style", "width: " + (float)progress.CurrentProgress / (float)filteredAchievement.ProgressMax * 100f + "%");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(87, "\n                                    ");
					__builder.OpenElement(88, "span");
					__builder.AddAttribute(89, "class", "progress-text");
					__builder.AddContent(90, progress.CurrentProgress);
					__builder.AddContent(91, " / ");
					__builder.AddContent(92, filteredAchievement.ProgressMax);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				if (flag && progress.UnlockedAt.HasValue)
				{
					__builder.OpenElement(93, "div");
					__builder.AddAttribute(94, "class", "unlock-date");
					__builder.AddMarkupContent(95, "\n                                    Unlocked ");
					__builder.AddContent(96, progress.UnlockedAt.Value.ToLocalTime().ToString("MMM dd, yyyy"));
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(97, "\n                        \n                        ");
				__builder.OpenElement(98, "div");
				__builder.AddAttribute(99, "class", "achievement-points");
				__builder.OpenElement(100, "span");
				__builder.AddAttribute(101, "class", "points-value");
				__builder.AddContent(102, filteredAchievement.Points);
				__builder.CloseElement();
				__builder.AddMarkupContent(103, "\n                            ");
				__builder.AddMarkupContent(104, "<span class=\"points-label\">pts</span>");
				__builder.CloseElement();
				__builder.AddMarkupContent(105, "\n                        \n                        ");
				__builder.OpenElement(106, "div");
				__builder.AddAttribute(107, "class", "achievement-tier");
				__builder.AddContent(108, GetTierIcon(filteredAchievement.Tier));
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			if (nextAchievement != null)
			{
				__builder.OpenElement(109, "div");
				__builder.AddAttribute(110, "class", "next-achievement");
				__builder.AddMarkupContent(111, "<h4>Next Achievement</h4>\n                    ");
				__builder.OpenElement(112, "div");
				__builder.AddAttribute(113, "class", "achievement-suggestion");
				__builder.OpenElement(114, "span");
				__builder.AddContent(115, nextAchievement.Icon);
				__builder.CloseElement();
				__builder.AddMarkupContent(116, "\n                        ");
				__builder.OpenElement(117, "div");
				__builder.OpenElement(118, "strong");
				__builder.AddContent(119, nextAchievement.Name);
				__builder.CloseElement();
				__builder.AddMarkupContent(120, "\n                            ");
				__builder.OpenElement(121, "p");
				__builder.AddContent(122, nextAchievement.Description);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		if (showUnlockNotification && lastUnlockedAchievement != null)
		{
			__builder.OpenElement(123, "div");
			__builder.AddAttribute(124, "class", "achievement-unlock-notification");
			__builder.OpenElement(125, "div");
			__builder.AddAttribute(126, "class", "unlock-content");
			__builder.OpenElement(127, "span");
			__builder.AddAttribute(128, "class", "unlock-icon");
			__builder.AddContent(129, lastUnlockedAchievement.Icon);
			__builder.CloseElement();
			__builder.AddMarkupContent(130, "\n            ");
			__builder.OpenElement(131, "div");
			__builder.AddAttribute(132, "class", "unlock-details");
			__builder.AddMarkupContent(133, "<div class=\"unlock-title\">Achievement Unlocked!</div>\n                ");
			__builder.OpenElement(134, "div");
			__builder.AddAttribute(135, "class", "unlock-name");
			__builder.AddContent(136, lastUnlockedAchievement.Name);
			__builder.CloseElement();
			__builder.AddMarkupContent(137, "\n                ");
			__builder.OpenElement(138, "div");
			__builder.AddAttribute(139, "class", "unlock-points");
			__builder.AddContent(140, "+");
			__builder.AddContent(141, lastUnlockedAchievement.Points);
			__builder.AddContent(142, " points");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(143, "<style>\n    .achievement-panel {\n        position: fixed;\n        left: 20px;\n        bottom: 20px;\n        background: linear-gradient(135deg, #2a2a3e 0%, #1a1a2e 100%);\n        border: 2px solid var(--marvel-gold);\n        border-radius: 12px;\n        box-shadow: 0 4px 20px rgba(0, 0, 0, 0.5);\n        z-index: 999;\n        transition: all 0.3s cubic-bezier(0.4, 0, 0.2, 1);\n        min-width: 300px;\n    }\n\n    .achievement-panel.expanded {\n        width: 450px;\n        max-height: 600px;\n    }\n\n    .achievement-panel.collapsed {\n        width: 300px;\n    }\n\n    .achievement-header {\n        padding: 12px 16px;\n        background: rgba(237, 29, 36, 0.1);\n        border-bottom: 1px solid rgba(237, 29, 36, 0.3);\n        cursor: pointer;\n        display: flex;\n        align-items: center;\n        gap: 12px;\n        user-select: none;\n    }\n\n    .achievement-header:hover {\n        background: rgba(237, 29, 36, 0.15);\n    }\n\n    .achievement-icon {\n        font-size: 1.5rem;\n    }\n\n    .achievement-stats {\n        color: #fff;\n        font-weight: 600;\n    }\n\n    .achievement-points {\n        color: var(--marvel-gold);\n        font-size: 0.85em;\n        margin-left: 5px;\n    }\n\n    .achievement-progress {\n        flex: 1;\n    }\n\n    .progress-bar {\n        height: 8px;\n        background: rgba(255, 255, 255, 0.1);\n        border-radius: 4px;\n        overflow: hidden;\n    }\n\n    .progress-fill {\n        height: 100%;\n        background: linear-gradient(90deg, var(--marvel-gold), #ffed4e);\n        transition: width 0.3s ease;\n    }\n\n    .achievement-content {\n        padding: 16px;\n        max-height: 500px;\n        overflow-y: auto;\n    }\n\n    .achievement-tabs {\n        display: flex;\n        gap: 8px;\n        margin-bottom: 12px;\n    }\n\n    .tab-button {\n        padding: 6px 12px;\n        background: rgba(255, 255, 255, 0.05);\n        border: 1px solid rgba(255, 255, 255, 0.1);\n        border-radius: 6px;\n        color: rgba(255, 255, 255, 0.7);\n        cursor: pointer;\n        transition: all 0.2s;\n    }\n\n    .tab-button:hover {\n        background: rgba(255, 255, 255, 0.1);\n        color: white;\n    }\n\n    .tab-button.active {\n        background: var(--marvel-red);\n        border-color: var(--marvel-red);\n        color: white;\n    }\n\n    .achievement-categories {\n        display: flex;\n        flex-wrap: wrap;\n        gap: 6px;\n        margin-bottom: 12px;\n    }\n\n    .category-filter {\n        padding: 4px 8px;\n        background: rgba(255, 255, 255, 0.05);\n        border: 1px solid rgba(255, 255, 255, 0.1);\n        border-radius: 4px;\n        color: rgba(255, 255, 255, 0.6);\n        cursor: pointer;\n        font-size: 0.85rem;\n        transition: all 0.2s;\n    }\n\n    .category-filter:hover {\n        background: rgba(255, 255, 255, 0.1);\n        color: white;\n    }\n\n    .category-filter.active {\n        background: rgba(255, 215, 0, 0.2);\n        border-color: var(--marvel-gold);\n        color: var(--marvel-gold);\n    }\n\n    .achievement-list {\n        display: flex;\n        flex-direction: column;\n        gap: 8px;\n    }\n\n    .achievement-item {\n        display: flex;\n        align-items: center;\n        gap: 12px;\n        padding: 12px;\n        background: rgba(255, 255, 255, 0.05);\n        border: 1px solid rgba(255, 255, 255, 0.1);\n        border-radius: 8px;\n        transition: all 0.2s;\n    }\n\n    .achievement-item:hover {\n        background: rgba(255, 255, 255, 0.08);\n        transform: translateX(5px);\n    }\n\n    .achievement-item.unlocked {\n        background: rgba(40, 167, 69, 0.1);\n        border-color: rgba(40, 167, 69, 0.3);\n    }\n\n    .achievement-item.locked {\n        opacity: 0.7;\n    }\n\n    .achievement-item.tier-bronze {\n        border-left: 3px solid #cd7f32;\n    }\n\n    .achievement-item.tier-silver {\n        border-left: 3px solid #c0c0c0;\n    }\n\n    .achievement-item.tier-gold {\n        border-left: 3px solid #ffd700;\n    }\n\n    .achievement-item.tier-legendary {\n        border-left: 3px solid #b300ff;\n        background: rgba(179, 0, 255, 0.05);\n    }\n\n    .achievement-icon-container {\n        position: relative;\n        font-size: 2rem;\n    }\n\n    .secret-badge {\n        position: absolute;\n        top: -5px;\n        right: -5px;\n        background: var(--marvel-red);\n        color: white;\n        border-radius: 50%;\n        width: 18px;\n        height: 18px;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        font-size: 0.8rem;\n        font-weight: bold;\n    }\n\n    .achievement-info {\n        flex: 1;\n    }\n\n    .achievement-name {\n        color: white;\n        font-weight: 600;\n        margin-bottom: 4px;\n    }\n\n    .achievement-description {\n        color: rgba(255, 255, 255, 0.6);\n        font-size: 0.85rem;\n        margin-bottom: 6px;\n    }\n\n    .secret-text {\n        font-style: italic;\n        color: rgba(255, 255, 255, 0.4);\n    }\n\n    .achievement-progress-bar {\n        display: flex;\n        align-items: center;\n        gap: 8px;\n    }\n\n    .progress-track {\n        flex: 1;\n        height: 6px;\n        background: rgba(255, 255, 255, 0.1);\n        border-radius: 3px;\n        overflow: hidden;\n    }\n\n    .progress-current {\n        height: 100%;\n        background: var(--marvel-gold);\n        transition: width 0.3s ease;\n    }\n\n    .progress-text {\n        color: rgba(255, 255, 255, 0.5);\n        font-size: 0.75rem;\n    }\n\n    .unlock-date {\n        color: rgba(40, 167, 69, 0.8);\n        font-size: 0.75rem;\n        font-style: italic;\n    }\n\n    .achievement-points {\n        text-align: center;\n    }\n\n    .points-value {\n        color: var(--marvel-gold);\n        font-size: 1.2rem;\n        font-weight: bold;\n    }\n\n    .points-label {\n        display: block;\n        color: rgba(255, 255, 255, 0.5);\n        font-size: 0.7rem;\n    }\n\n    .achievement-tier {\n        font-size: 1.2rem;\n    }\n\n    .next-achievement {\n        margin-top: 16px;\n        padding-top: 16px;\n        border-top: 1px solid rgba(255, 255, 255, 0.1);\n    }\n\n    .next-achievement h4 {\n        color: var(--marvel-gold);\n        font-size: 0.9rem;\n        text-transform: uppercase;\n        margin-bottom: 8px;\n    }\n\n    .achievement-suggestion {\n        display: flex;\n        gap: 12px;\n        align-items: center;\n        padding: 8px;\n        background: rgba(255, 215, 0, 0.05);\n        border: 1px solid rgba(255, 215, 0, 0.2);\n        border-radius: 6px;\n    }\n\n    /* Unlock notification */\n    .achievement-unlock-notification {\n        position: fixed;\n        top: 50%;\n        left: 50%;\n        transform: translate(-50%, -50%);\n        background: linear-gradient(135deg, #2a2a3e, #1a1a2e);\n        border: 3px solid var(--marvel-gold);\n        border-radius: 12px;\n        padding: 24px;\n        box-shadow: 0 10px 40px rgba(0, 0, 0, 0.8);\n        z-index: 10000;\n        animation: unlockPop 0.5s ease-out;\n    }\n\n    @keyframes unlockPop {\n        0% {\n            transform: translate(-50%, -50%) scale(0);\n            opacity: 0;\n        }\n        50% {\n            transform: translate(-50%, -50%) scale(1.1);\n        }\n        100% {\n            transform: translate(-50%, -50%) scale(1);\n            opacity: 1;\n        }\n    }\n\n    .unlock-content {\n        display: flex;\n        align-items: center;\n        gap: 20px;\n    }\n\n    .unlock-icon {\n        font-size: 4rem;\n        animation: bounce 1s ease-in-out infinite;\n    }\n\n    @keyframes bounce {\n        0%, 100% { transform: translateY(0); }\n        50% { transform: translateY(-10px); }\n    }\n\n    .unlock-title {\n        color: var(--marvel-gold);\n        font-size: 1.2rem;\n        font-weight: bold;\n        text-transform: uppercase;\n        margin-bottom: 4px;\n    }\n\n    .unlock-name {\n        color: white;\n        font-size: 1.5rem;\n        font-weight: 600;\n        margin-bottom: 4px;\n    }\n\n    .unlock-points {\n        color: #28a745;\n        font-size: 1rem;\n    }\n\n    /* Mobile responsive */\n    @media (max-width: 767px) {\n        .achievement-panel {\n            left: 10px;\n            bottom: 60px;\n            min-width: 250px;\n        }\n\n        .achievement-panel.expanded {\n            width: calc(100vw - 20px);\n            max-width: 450px;\n        }\n    }\n</style>");
	}

	protected override async Task OnInitializedAsync()
	{
		await AchievementService.InitializeAsync();
		AchievementService.OnAchievementUnlocked += HandleAchievementUnlocked;
		AchievementService.OnProgressUpdated += HandleProgressUpdated;
		nextAchievement = AchievementService.GetNextUnlockableAchievement();
	}

	private void HandleAchievementUnlocked()
	{
		List<Achievement> recentUnlocks = AchievementService.GetRecentUnlocks();
		if (recentUnlocks.Any())
		{
			lastUnlockedAchievement = recentUnlocks.Last();
			ShowUnlockAnimation();
		}
		nextAchievement = AchievementService.GetNextUnlockableAchievement();
		InvokeAsync((Action)StateHasChanged);
	}

	private void HandleProgressUpdated()
	{
		nextAchievement = AchievementService.GetNextUnlockableAchievement();
		InvokeAsync((Action)StateHasChanged);
	}

	private void ShowUnlockAnimation()
	{
		showUnlockNotification = true;
		StateHasChanged();
		notificationTimer?.Dispose();
		notificationTimer = new Timer((object? _) =>
		{
			showUnlockNotification = false;
			InvokeAsync((Action)StateHasChanged);
		}, null, 3000, -1);
	}

	private void TogglePanel()
	{
		isExpanded = !isExpanded;
	}

	private void SetTab(string tab)
	{
		currentTab = tab;
		selectedCategory = null;
	}

	private void SelectCategory(AchievementCategory category)
	{
		selectedCategory = ((selectedCategory == category) ? ((AchievementCategory?)null) : new AchievementCategory?(category));
	}

	private List<Achievement> GetFilteredAchievements()
	{
		List<Achievement> source = currentTab switch
		{
			"unlocked" => AchievementService.GetUnlockedAchievements(),
			"locked" => AchievementService.GetLockedAchievements(),
			"recent" => AchievementService.GetRecentUnlocks(),
			_ => AchievementService.GetAllAchievements(),
		};
		if (selectedCategory.HasValue)
		{
			source = source.Where((Achievement a) => a.Category == selectedCategory.Value).ToList();
		}
		return (from a in source
			orderby AchievementService.IsUnlocked(a.Id) descending, a.Category, a.Points descending
			select a).ToList();
	}

	private string GetCategoryIcon(AchievementCategory category)
	{
		return category switch
		{
			AchievementCategory.Victory => "\ud83c\udfc6",
			AchievementCategory.Hero => "\ud83e\uddb8",
			AchievementCategory.Villain => "⚔\ufe0f",
			AchievementCategory.Combat => "\ud83d\udca5",
			AchievementCategory.Social => "\ud83d\udc65",
			AchievementCategory.Special => "✨",
			_ => "\ud83c\udfae",
		};
	}

	private string GetTierIcon(AchievementTier tier)
	{
		return tier switch
		{
			AchievementTier.Bronze => "\ud83e\udd49",
			AchievementTier.Silver => "\ud83e\udd48",
			AchievementTier.Gold => "\ud83e\udd47",
			AchievementTier.Legendary => "\ud83d\udc8e",
			_ => "",
		};
	}

	public void Dispose()
	{
		AchievementService.OnAchievementUnlocked -= HandleAchievementUnlocked;
		AchievementService.OnProgressUpdated -= HandleProgressUpdated;
		notificationTimer?.Dispose();
	}
}
