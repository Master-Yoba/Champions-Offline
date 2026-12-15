using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Game;

public class PlayerBoardArea : ComponentBase
{
	private readonly Dictionary<string, List<Guid>> zoneOrder = new Dictionary<string, List<Guid>>();

	private Guid draggingCardId = Guid.Empty;

	private string? draggingZone;

	[Parameter]
	public PlayerStateDto Player { get; set; } = new PlayerStateDto();

	[Parameter]
	public bool IsCurrentPlayer { get; set; }

	[Parameter]
	public List<AvailableActionDto> AvailableActions { get; set; } = new List<AvailableActionDto>();

	[Parameter]
	public IReadOnlySet<string>? VictoryDisplayIds { get; set; }

	[Parameter]
	public EventCallback<(CardDto? card, double x, double y)> OnCardHover { get; set; }

	[Parameter]
	public EventCallback<(CardDto card, double x, double y, List<AvailableActionDto> actions)> OnCardClick { get; set; }

	[Parameter]
	public List<string>? TargetableIds { get; set; }

	[Parameter]
	public string? SelectedTargetId { get; set; }

	[Parameter]
	public EventCallback<string> OnDeckClick { get; set; }

	private double HealthPercentage
	{
		get
		{
			if (Player.MaxHealth <= 0)
			{
				return 0.0;
			}
			return Math.Min(100.0, Math.Max(0.0, (double)Player.Health / (double)Player.MaxHealth * 100.0));
		}
	}

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (Player != null)
		{
			__builder.OpenElement(0, "div");
			__builder.AddAttribute(1, "class", "player-board-area");
			__builder.OpenElement(2, "div");
			__builder.AddAttribute(3, "class", "identity-section");
			string text = ((!string.IsNullOrEmpty(Player.HeroName)) ? Player.HeroName : Player.PlayerName);
			string value = (Player.IsHeroForm ? Player.HeroImageUrl : Player.AlterEgoImageUrl);
			string text2 = (Player.IsHeroForm ? "hero" : "alter-ego");
			__builder.OpenElement(4, "div");
			__builder.AddAttribute(5, "id", "hero-" + Player.PlayerId);
			__builder.AddAttribute(6, "class", "featured-slot featured-slot--" + text2 + " " + ((!Player.Ready) ? "exhausted" : "") + " " + (IsIdentityTargetable() ? "targetable" : "") + " " + (IsIdentityTargeted() ? "targeted" : ""));
			__builder.AddAttribute(7, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => HoverIdentity(e)));
			__builder.AddAttribute(8, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () => ClearHover()));
			__builder.AddAttribute(9, "onclick", EventCallback.Factory.Create(this, (MouseEventArgs e) => ClickIdentity(e)));
			__builder.OpenElement(10, "div");
			__builder.AddAttribute(11, "class", "featured-slot__thumb");
			if (!string.IsNullOrEmpty(value))
			{
				__builder.OpenElement(12, "img");
				__builder.AddAttribute(13, "src", value);
				__builder.AddAttribute(14, "alt", text);
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(15, "div");
				__builder.AddAttribute(16, "class", "featured-slot__thumb-fallback");
				__builder.AddContent(17, text?.Substring(0, Math.Min(2, text.Length)).ToUpperInvariant());
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(18, "\n            ");
			__builder.OpenElement(19, "div");
			__builder.AddAttribute(20, "class", "featured-slot__state");
			__builder.OpenElement(21, "div");
			__builder.AddAttribute(22, "class", "featured-slot__head");
			__builder.OpenElement(23, "div");
			__builder.AddAttribute(24, "class", "featured-slot__name");
			__builder.AddContent(25, text);
			__builder.CloseElement();
			__builder.AddMarkupContent(26, "\n                    ");
			__builder.OpenElement(27, "span");
			__builder.AddAttribute(28, "class", "featured-slot__form-badge featured-slot__form-badge--" + text2);
			__builder.AddContent(29, Player.IsHeroForm ? "Hero" : "Alter-Ego");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(30, "\n                ");
			__builder.OpenElement(31, "div");
			__builder.AddAttribute(32, "class", "featured-slot__hp");
			__builder.OpenElement(33, "div");
			__builder.AddAttribute(34, "class", "featured-slot__hp-fill " + GetHealthFillClass());
			__builder.AddAttribute(35, "style", "width: " + HealthPercentage + "%");
			__builder.CloseElement();
			__builder.AddMarkupContent(36, "\n                    ");
			__builder.OpenElement(37, "span");
			__builder.AddAttribute(38, "class", "featured-slot__hp-text");
			RenderTreeBuilder renderTreeBuilder = __builder;
			string? textContent;
			if (Player.MaxHealth == int.MaxValue && Player.Health == int.MaxValue)
			{
				textContent = "∞";
			}
			else
			{
				textContent = ((Player.MaxHealth == int.MaxValue) ? Player.Health.ToString() : $"{Player.Health} / {Player.MaxHealth}");
			}
			renderTreeBuilder.AddContent(39, textContent);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(40, "\n                ");
			__builder.OpenElement(41, "div");
			__builder.AddAttribute(42, "class", "featured-slot__stats");
			if (Player.IsHeroForm)
			{
				__builder.OpenElement(43, "span");
				__builder.AddAttribute(44, "class", "featured-slot__stat");
				__builder.AddAttribute(45, "title", "Attack");
				__builder.OpenComponent<Icon>(46);
				__builder.AddComponentParameter(47, "Name", "swords");
				__builder.AddComponentParameter(48, "Size", RuntimeHelpers.TypeCheck(13));
				__builder.CloseComponent();
				__builder.AddMarkupContent(49, "\n                            ");
				__builder.AddMarkupContent(50, "<span class=\"featured-slot__stat-label\">ATK</span> ");
				__builder.AddContent(51, Player.Attack);
				__builder.CloseElement();
				__builder.AddMarkupContent(52, "\n                        ");
				__builder.OpenElement(53, "span");
				__builder.AddAttribute(54, "class", "featured-slot__stat");
				__builder.AddAttribute(55, "title", "Thwart");
				__builder.OpenComponent<Icon>(56);
				__builder.AddComponentParameter(57, "Name", "crosshair");
				__builder.AddComponentParameter(58, "Size", RuntimeHelpers.TypeCheck(13));
				__builder.CloseComponent();
				__builder.AddMarkupContent(59, "\n                            ");
				__builder.AddMarkupContent(60, "<span class=\"featured-slot__stat-label\">THW</span> ");
				__builder.AddContent(61, Player.Thwart);
				__builder.CloseElement();
				__builder.AddMarkupContent(62, "\n                        ");
				__builder.OpenElement(63, "span");
				__builder.AddAttribute(64, "class", "featured-slot__stat");
				__builder.AddAttribute(65, "title", "Defense");
				__builder.OpenComponent<Icon>(66);
				__builder.AddComponentParameter(67, "Name", "shield");
				__builder.AddComponentParameter(68, "Size", RuntimeHelpers.TypeCheck(13));
				__builder.CloseComponent();
				__builder.AddMarkupContent(69, "\n                            ");
				__builder.AddMarkupContent(70, "<span class=\"featured-slot__stat-label\">DEF</span> ");
				__builder.AddContent(71, Player.Defense);
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(72, "span");
				__builder.AddAttribute(73, "class", "featured-slot__stat");
				__builder.AddAttribute(74, "title", "Recovery");
				__builder.OpenComponent<Icon>(75);
				__builder.AddComponentParameter(76, "Name", "heart");
				__builder.AddComponentParameter(77, "Size", RuntimeHelpers.TypeCheck(13));
				__builder.CloseComponent();
				__builder.AddMarkupContent(78, "\n                            ");
				__builder.AddMarkupContent(79, "<span class=\"featured-slot__stat-label\">REC</span> ");
				__builder.AddContent(80, Player.Recovery);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			if (Player.StunnedCount > 0 || Player.ConfusedCount > 0 || Player.Tough || Player.Weakened || Player.Empowered || Player.Cloaked || Player.Dazed || Player.Retaliate > 0 || Player.Threat > 0)
			{
				__builder.OpenElement(81, "div");
				__builder.AddAttribute(82, "class", "featured-slot__chips");
				if (Player.Threat > 0)
				{
					__builder.OpenComponent<StatusChip>(83);
					__builder.AddComponentParameter(84, "Type", "threat");
					__builder.AddComponentParameter(85, "Count", RuntimeHelpers.TypeCheck(Player.Threat));
					__builder.CloseComponent();
				}
				if (Player.StunnedCount > 0)
				{
					__builder.OpenComponent<StatusChip>(86);
					__builder.AddComponentParameter(87, "Type", "stunned");
					__builder.AddComponentParameter(88, "Count", RuntimeHelpers.TypeCheck(Player.StunnedCount));
					__builder.AddComponentParameter(89, "Active", RuntimeHelpers.TypeCheck(Player.Stunned));
					__builder.CloseComponent();
				}
				if (Player.ConfusedCount > 0)
				{
					__builder.OpenComponent<StatusChip>(90);
					__builder.AddComponentParameter(91, "Type", "confused");
					__builder.AddComponentParameter(92, "Count", RuntimeHelpers.TypeCheck(Player.ConfusedCount));
					__builder.AddComponentParameter(93, "Active", RuntimeHelpers.TypeCheck(Player.Confused));
					__builder.CloseComponent();
				}
				if (Player.Tough)
				{
					__builder.OpenComponent<StatusChip>(94);
					__builder.AddComponentParameter(95, "Type", "tough");
					__builder.AddComponentParameter(96, "Count", RuntimeHelpers.TypeCheck(Player.ToughCount));
					__builder.CloseComponent();
				}
				if (Player.Weakened)
				{
					__builder.OpenComponent<StatusChip>(97);
					__builder.AddComponentParameter(98, "Type", "weakened");
					__builder.CloseComponent();
				}
				if (Player.Empowered)
				{
					__builder.OpenComponent<StatusChip>(99);
					__builder.AddComponentParameter(100, "Type", "empowered");
					__builder.CloseComponent();
				}
				if (Player.Cloaked)
				{
					__builder.OpenComponent<StatusChip>(101);
					__builder.AddComponentParameter(102, "Type", "cloaked");
					__builder.CloseComponent();
				}
				if (Player.Dazed)
				{
					__builder.OpenComponent<StatusChip>(103);
					__builder.AddComponentParameter(104, "Type", "dazed");
					__builder.CloseComponent();
				}
				if (Player.Retaliate > 0)
				{
					__builder.OpenComponent<StatusChip>(105);
					__builder.AddComponentParameter(106, "Type", "retaliate");
					__builder.AddComponentParameter(107, "Count", RuntimeHelpers.TypeCheck(Player.Retaliate));
					__builder.CloseComponent();
				}
				__builder.CloseElement();
			}
			List<CardDto> list = Player.Upgrades?.Where((CardDto u) =>
			{
				if (u.Type == "Upgrade")
				{
					List<string> keywords = u.Keywords;
					if (keywords == null || !keywords.Contains("Armor"))
					{
						List<string> keywords2 = u.Keywords;
						if (keywords2 == null || !keywords2.Contains("Weapon"))
						{
							return u.Keywords?.Contains("Tech") ?? false;
						}
					}
					return true;
				}
				return false;
			}).ToList() ?? new List<CardDto>();
			List<TokenDto> list2 = Player.Tokens?.Where((TokenDto t) => t.Count > 0).ToList() ?? new List<TokenDto>();
			if (list2.Count > 0 || list.Count > 0)
			{
				__builder.OpenElement(108, "div");
				__builder.AddAttribute(109, "class", "featured-slot__chips");
				foreach (TokenDto item in list2)
				{
					__builder.OpenComponent<TokenBadge>(110);
					__builder.AddComponentParameter(111, "Count", RuntimeHelpers.TypeCheck((int?)item.Count));
					__builder.AddComponentParameter(112, "Label", RuntimeHelpers.TypeCheck(item.Type));
					__builder.AddComponentParameter(113, "Variant", "acceleration");
					__builder.AddComponentParameter(114, "Tooltip", RuntimeHelpers.TypeCheck(item.Type));
					__builder.CloseComponent();
				}
				if (list.Count > 0)
				{
					__builder.OpenComponent<TokenBadge>(115);
					__builder.AddComponentParameter(116, "Icon", "shield");
					__builder.AddComponentParameter(117, "Count", RuntimeHelpers.TypeCheck((int?)list.Count));
					__builder.AddComponentParameter(118, "Variant", "info");
					__builder.AddComponentParameter(119, "Label", "gear");
					__builder.AddComponentParameter(120, "Tooltip", RuntimeHelpers.TypeCheck(string.Join(", ", list.Select((CardDto u) => u.Name))));
					__builder.CloseComponent();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			List<CardDto> list3 = (from a in (Player.IdentityAttachments ?? new List<CardDto>()).Concat(Player.Obligations ?? new List<CardDto>())
				orderby (!(a.Type == "Upgrade")) ? ((a.Type == "Tucked") ? 1 : 2) : 0
				select a).ToList();
			if (list3.Any())
			{
				__builder.OpenElement(121, "div");
				__builder.AddAttribute(122, "class", "identity-attach-strip");
				foreach (CardDto attachment in list3)
				{
					string text3;
					if (attachment.Type == "Upgrade")
					{
						text3 = "upgrade";
					}
					else
					{
						text3 = ((attachment.Type == "Tucked") ? "tucked" : "attached");
					}
					int num = attachment.Tokens?.Where((TokenDto t) => t.Count > 0).Sum((TokenDto t) => t.Count) ?? 0;
					string value2 = ((text3 == "tucked") ? (attachment.Name + " (tucked)") : attachment.Name);
					__builder.OpenElement(123, "div");
					__builder.AddAttribute(124, "class", "attach-thumb attach-thumb--" + text3 + " " + ((!attachment.Ready) ? "exhausted" : "") + " " + (HasActionsForCard(attachment) ? "can-use-ability" : ""));
					__builder.AddAttribute(125, "title", value2);
					__builder.AddAttribute(126, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => HoverCard(attachment, e)));
					__builder.AddAttribute(127, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () => ClearHover()));
					__builder.AddAttribute(128, "onclick", EventCallback.Factory.Create(this, (MouseEventArgs e) => ClickCard(attachment, e)));
					__builder.AddEventStopPropagationAttribute(129, "onclick", value: true);
					if (!string.IsNullOrEmpty(attachment.ImageUrl))
					{
						__builder.OpenElement(130, "img");
						__builder.AddAttribute(131, "src", attachment.ImageUrl);
						__builder.AddAttribute(132, "alt", attachment.Name);
						__builder.AddAttribute(133, "class", "card-image");
						__builder.CloseElement();
					}
					else
					{
						__builder.OpenElement(134, "div");
						__builder.AddAttribute(135, "class", "attach-thumb-fallback attach-thumb-fallback--" + text3);
						__builder.AddContent(136, attachment.Name);
						__builder.CloseElement();
					}
					if (num > 0)
					{
						__builder.OpenElement(137, "span");
						__builder.AddAttribute(138, "class", "attach-thumb-tokens");
						__builder.AddAttribute(139, "title", string.Join(", ", from t in attachment.Tokens
							where t.Count > 0
							select $"{t.Count} {t.Type}"));
						__builder.AddContent(140, num);
						__builder.CloseElement();
					}
					if (attachment.AccelerationIcons > 0)
					{
						__builder.OpenElement(141, "span");
						__builder.AddAttribute(142, "class", "attach-thumb-accel");
						__builder.AddAttribute(143, "title", $"{attachment.AccelerationIcons} acceleration icon(s). Each adds threat to the main scheme during the villain phase");
						__builder.OpenComponent<Icon>(144);
						__builder.AddComponentParameter(145, "Name", "zap");
						__builder.AddComponentParameter(146, "Size", RuntimeHelpers.TypeCheck(9));
						__builder.CloseComponent();
						__builder.AddContent(147, attachment.AccelerationIcons);
						__builder.CloseElement();
					}
					if (attachment.Threat > 0)
					{
						__builder.OpenElement(148, "span");
						__builder.AddAttribute(149, "class", "attach-thumb-threat");
						__builder.AddAttribute(150, "title", $"{attachment.Threat} threat on {attachment.Name}");
						__builder.AddContent(151, attachment.Threat);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(152, "\n\n    \n    ");
			__builder.OpenElement(153, "div");
			__builder.AddAttribute(154, "class", "cards-section");
			__builder.OpenElement(155, "div");
			__builder.AddAttribute(156, "class", "card-group allies");
			__builder.OpenElement(157, "div");
			__builder.AddAttribute(158, "class", "group-header");
			__builder.AddMarkupContent(159, "<span class=\"group-icon\">Allies</span>\n                ");
			__builder.OpenElement(160, "span");
			__builder.AddAttribute(161, "class", "group-count");
			__builder.AddContent(162, Player.Allies.Count);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(163, "\n            ");
			__builder.OpenElement(164, "div");
			__builder.AddAttribute(165, "class", "cards-row");
			foreach (CardDto ally in Ordered("allies", Player.Allies))
			{
				__builder.OpenElement(166, "div");
				string[] array = new string[10]
				{
					"board-card ally-card ",
					(!ally.Ready) ? "exhausted" : "",
					" ",
					IsTargetable(ally.UniqueId.ToString()) ? "targetable" : "",
					" ",
					IsTargeted(ally.UniqueId.ToString()) ? "targeted" : "",
					" ",
					ally.CanUseAbility ? "can-use-ability" : "",
					" ",
					null
				};
				List<CardDto> attachedCards = ally.AttachedCards;
				array[9] = ((attachedCards != null && attachedCards.Any()) ? "has-attached" : "");
				__builder.AddAttribute(167, "class", string.Concat(array));
				__builder.AddAttribute(168, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => HoverCard(ally, e)));
				__builder.AddAttribute(169, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () => ClearHover()));
				__builder.AddAttribute(170, "onclick", EventCallback.Factory.Create(this, (MouseEventArgs e) => ClickCard(ally, e)));
				__builder.AddAttribute(171, "draggable", IsCurrentPlayer ? "true" : "false");
				__builder.AddAttribute(172, "ondragstart", EventCallback.Factory.Create<DragEventArgs>(this, () =>
				{
					StartZoneDrag("allies", ally.UniqueId);
				}));
				__builder.AddAttribute(173, "ondragover", EventCallback.Factory.Create((object)this, (Action<DragEventArgs>)OnDragOverNoop));
				__builder.AddEventPreventDefaultAttribute(174, "ondragover", value: true);
				__builder.AddAttribute(175, "ondragenter", EventCallback.Factory.Create((object)this, (Action<DragEventArgs>)OnDragOverNoop));
				__builder.AddEventPreventDefaultAttribute(176, "ondragenter", value: true);
				__builder.AddAttribute(177, "ondrop", EventCallback.Factory.Create<DragEventArgs>(this, () =>
				{
					DropOnZoneCard("allies", Player.Allies, ally.UniqueId);
				}));
				__builder.AddEventPreventDefaultAttribute(178, "ondrop", value: true);
				if (!string.IsNullOrEmpty(ally.ImageUrl))
				{
					__builder.OpenElement(179, "img");
					__builder.AddAttribute(180, "src", ally.ImageUrl);
					__builder.AddAttribute(181, "alt", ally.Name);
					__builder.AddAttribute(182, "class", "card-image");
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(183, "div");
					__builder.AddAttribute(184, "class", "card-fallback");
					__builder.OpenElement(185, "div");
					__builder.AddAttribute(186, "class", "card-name");
					__builder.AddContent(187, ally.Name);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.OpenElement(188, "div");
				__builder.AddAttribute(189, "class", "card-stats");
				__builder.OpenElement(190, "span");
				__builder.AddAttribute(191, "class", "card-stat card-stat--hp");
				__builder.AddAttribute(192, "title", ally.Health + " / " + (ally.MaxHealth ?? ally.Health) + " HP");
				__builder.OpenComponent<Icon>(193);
				__builder.AddComponentParameter(194, "Name", "heart");
				__builder.AddComponentParameter(195, "Size", RuntimeHelpers.TypeCheck(10));
				__builder.CloseComponent();
				__builder.AddContent(196, ally.Health);
				__builder.AddContent(197, "/");
				__builder.AddContent(198, ally.MaxHealth ?? ally.Health);
				__builder.CloseElement();
				__builder.AddMarkupContent(199, "\n                            ");
				__builder.OpenElement(200, "span");
				__builder.AddAttribute(201, "class", "card-stat card-stat--attack");
				__builder.AddAttribute(202, "title", "Attack");
				__builder.OpenComponent<Icon>(203);
				__builder.AddComponentParameter(204, "Name", "swords");
				__builder.AddComponentParameter(205, "Size", RuntimeHelpers.TypeCheck(10));
				__builder.CloseComponent();
				__builder.AddContent(206, ally.Attack);
				__builder.CloseElement();
				__builder.AddMarkupContent(207, "\n                            ");
				__builder.OpenElement(208, "span");
				__builder.AddAttribute(209, "class", "card-stat card-stat--thwart");
				__builder.AddAttribute(210, "title", "Thwart");
				__builder.OpenComponent<Icon>(211);
				__builder.AddComponentParameter(212, "Name", "crosshair");
				__builder.AddComponentParameter(213, "Size", RuntimeHelpers.TypeCheck(10));
				__builder.CloseComponent();
				__builder.AddContent(214, ally.Thwart);
				__builder.CloseElement();
				int countersCount = GetCountersCount(ally);
				if (ally.StunnedCount > 0 || ally.ConfusedCount > 0 || ally.Tough || ally.Weakened || ally.Empowered || ally.Cloaked || ally.Dazed || ally.Retaliate > 0 || countersCount > 0 || ally.Threat > 0)
				{
					__builder.OpenElement(215, "div");
					__builder.AddAttribute(216, "class", "ally-status-effects");
					if (ally.Threat > 0)
					{
						__builder.OpenComponent<StatusChip>(217);
						__builder.AddComponentParameter(218, "Type", "threat");
						__builder.AddComponentParameter(219, "Count", RuntimeHelpers.TypeCheck(ally.Threat.GetValueOrDefault()));
						__builder.CloseComponent();
					}
					if (ally.StunnedCount > 0)
					{
						__builder.OpenComponent<StatusChip>(220);
						__builder.AddComponentParameter(221, "Type", "stunned");
						__builder.AddComponentParameter(222, "Count", RuntimeHelpers.TypeCheck(ally.StunnedCount));
						__builder.AddComponentParameter(223, "Active", RuntimeHelpers.TypeCheck(ally.Stunned));
						__builder.CloseComponent();
					}
					if (ally.ConfusedCount > 0)
					{
						__builder.OpenComponent<StatusChip>(224);
						__builder.AddComponentParameter(225, "Type", "confused");
						__builder.AddComponentParameter(226, "Count", RuntimeHelpers.TypeCheck(ally.ConfusedCount));
						__builder.AddComponentParameter(227, "Active", RuntimeHelpers.TypeCheck(ally.Confused));
						__builder.CloseComponent();
					}
					if (ally.Tough)
					{
						__builder.OpenComponent<StatusChip>(228);
						__builder.AddComponentParameter(229, "Type", "tough");
						__builder.AddComponentParameter(230, "Count", RuntimeHelpers.TypeCheck(ally.ToughCount));
						__builder.CloseComponent();
					}
					if (ally.Weakened)
					{
						__builder.OpenComponent<StatusChip>(231);
						__builder.AddComponentParameter(232, "Type", "weakened");
						__builder.CloseComponent();
					}
					if (ally.Empowered)
					{
						__builder.OpenComponent<StatusChip>(233);
						__builder.AddComponentParameter(234, "Type", "empowered");
						__builder.CloseComponent();
					}
					if (ally.Cloaked)
					{
						__builder.OpenComponent<StatusChip>(235);
						__builder.AddComponentParameter(236, "Type", "cloaked");
						__builder.CloseComponent();
					}
					if (ally.Dazed)
					{
						__builder.OpenComponent<StatusChip>(237);
						__builder.AddComponentParameter(238, "Type", "dazed");
						__builder.CloseComponent();
					}
					if (ally.Retaliate > 0)
					{
						__builder.OpenComponent<StatusChip>(239);
						__builder.AddComponentParameter(240, "Type", "retaliate");
						__builder.AddComponentParameter(241, "Count", RuntimeHelpers.TypeCheck(ally.Retaliate));
						__builder.CloseComponent();
					}
					if (countersCount > 0)
					{
						__builder.OpenElement(242, "span");
						__builder.AddAttribute(243, "class", "ally-counter-pill");
						__builder.AddAttribute(244, "title", $"{countersCount} counter(s)");
						__builder.AddContent(245, countersCount);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				if (ally.AttachedCards == null || !ally.AttachedCards.Any())
				{
					continue;
				}
				__builder.OpenElement(246, "div");
				__builder.AddAttribute(247, "class", "attached-cards-stack");
				foreach (CardDto attached in ally.AttachedCards)
				{
					__builder.OpenElement(248, "div");
					__builder.AddAttribute(249, "class", "attached-mini-card " + ((!attached.Ready) ? "exhausted" : "") + " " + (attached.CanUseAbility ? "can-use-ability" : ""));
					__builder.AddAttribute(250, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => HoverCard(attached, e)));
					__builder.AddAttribute(251, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () => ClearHover()));
					__builder.AddAttribute(252, "onclick", EventCallback.Factory.Create(this, (MouseEventArgs e) => ClickCard(attached, e)));
					__builder.AddEventStopPropagationAttribute(253, "onclick", value: true);
					__builder.AddAttribute(254, "title", attached.Name + ((!attached.Ready) ? " (exhausted)" : ""));
					if (!string.IsNullOrEmpty(attached.ImageUrl))
					{
						__builder.OpenElement(255, "img");
						__builder.AddAttribute(256, "src", attached.ImageUrl);
						__builder.AddAttribute(257, "alt", attached.Name);
						__builder.AddAttribute(258, "class", "mini-card-image");
						__builder.CloseElement();
					}
					else
					{
						__builder.OpenElement(259, "div");
						__builder.AddAttribute(260, "class", "mini-card-fallback");
						string name = attached.Name;
						__builder.AddContent(261, (name != null && name.Length > 0) ? attached.Name.Substring(0, Math.Min(3, attached.Name.Length)) : "?");
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			if (Player.Allies.Count == 0)
			{
				__builder.AddMarkupContent(262, "<div class=\"empty-slot\">No allies</div>");
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(263, "\n\n        \n        ");
			__builder.OpenElement(264, "div");
			__builder.AddAttribute(265, "class", "card-group supports");
			__builder.OpenElement(266, "div");
			__builder.AddAttribute(267, "class", "group-header");
			__builder.AddMarkupContent(268, "<span class=\"group-icon\">Supports</span>\n                ");
			__builder.OpenElement(269, "span");
			__builder.AddAttribute(270, "class", "group-count");
			__builder.AddContent(271, Player.Supports.Count);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(272, "\n            ");
			__builder.OpenElement(273, "div");
			__builder.AddAttribute(274, "class", "cards-row");
			foreach (CardDto support in Ordered("supports", Player.Supports))
			{
				__builder.OpenElement(275, "div");
				__builder.AddAttribute(276, "class", "board-card support-card " + ((!support.Ready) ? "exhausted" : "") + " " + (support.CanUseAbility ? "can-use-ability" : ""));
				__builder.AddAttribute(277, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => HoverCard(support, e)));
				__builder.AddAttribute(278, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () => ClearHover()));
				__builder.AddAttribute(279, "onclick", EventCallback.Factory.Create(this, (MouseEventArgs e) => ClickCard(support, e)));
				__builder.AddAttribute(280, "draggable", IsCurrentPlayer ? "true" : "false");
				__builder.AddAttribute(281, "ondragstart", EventCallback.Factory.Create<DragEventArgs>(this, () =>
				{
					StartZoneDrag("supports", support.UniqueId);
				}));
				__builder.AddAttribute(282, "ondragover", EventCallback.Factory.Create((object)this, (Action<DragEventArgs>)OnDragOverNoop));
				__builder.AddEventPreventDefaultAttribute(283, "ondragover", value: true);
				__builder.AddAttribute(284, "ondragenter", EventCallback.Factory.Create((object)this, (Action<DragEventArgs>)OnDragOverNoop));
				__builder.AddEventPreventDefaultAttribute(285, "ondragenter", value: true);
				__builder.AddAttribute(286, "ondrop", EventCallback.Factory.Create<DragEventArgs>(this, () =>
				{
					DropOnZoneCard("supports", Player.Supports, support.UniqueId);
				}));
				__builder.AddEventPreventDefaultAttribute(287, "ondrop", value: true);
				if (!string.IsNullOrEmpty(support.ImageUrl))
				{
					__builder.OpenElement(288, "img");
					__builder.AddAttribute(289, "src", support.ImageUrl);
					__builder.AddAttribute(290, "alt", support.Name);
					__builder.AddAttribute(291, "class", "card-image");
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(292, "div");
					__builder.AddAttribute(293, "class", "card-fallback");
					__builder.OpenElement(294, "div");
					__builder.AddAttribute(295, "class", "card-name");
					__builder.AddContent(296, support.Name);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				int usesCount = GetUsesCount(support);
				int countersCount2 = GetCountersCount(support);
				if (usesCount > 0)
				{
					__builder.OpenElement(297, "div");
					__builder.AddAttribute(298, "class", "uses-badge");
					__builder.AddContent(299, usesCount);
					__builder.CloseElement();
				}
				if (countersCount2 > 0)
				{
					__builder.OpenElement(300, "div");
					__builder.AddAttribute(301, "class", "counters-badge");
					__builder.AddContent(302, countersCount2);
					__builder.CloseElement();
				}
				if (support.AttachedCards != null && support.AttachedCards.Any())
				{
					__builder.OpenElement(303, "div");
					__builder.AddAttribute(304, "class", "attached-cards-count");
					__builder.AddAttribute(305, "title", support.AttachedCards.Count + " attached: " + string.Join(", ", support.AttachedCards.Select((CardDto a) => (!(a.Type == "Hidden")) ? a.Name : "Face-down card")));
					__builder.AddContent(306, support.AttachedCards.Count);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				if (support.AttachedCards == null || !support.AttachedCards.Any())
				{
					continue;
				}
				__builder.OpenElement(307, "div");
				__builder.AddAttribute(308, "class", "attached-cards-stack");
				foreach (CardDto attached2 in support.AttachedCards)
				{
					__builder.OpenElement(309, "div");
					__builder.AddAttribute(310, "class", "attached-mini-card " + ((!attached2.Ready) ? "exhausted" : ""));
					__builder.AddAttribute(311, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => HoverCard(attached2, e)));
					__builder.AddAttribute(312, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () => ClearHover()));
					__builder.AddAttribute(313, "title", (attached2.Type == "Hidden") ? "Face-down card" : (attached2.Name + ((!attached2.Ready) ? " (exhausted)" : "")));
					if (attached2.Type != "Hidden" && !string.IsNullOrEmpty(attached2.ImageUrl))
					{
						__builder.OpenElement(314, "img");
						__builder.AddAttribute(315, "src", attached2.ImageUrl);
						__builder.AddAttribute(316, "alt", attached2.Name);
						__builder.AddAttribute(317, "class", "mini-card-image");
						__builder.CloseElement();
					}
					else
					{
						__builder.OpenElement(318, "div");
						__builder.AddAttribute(319, "class", "mini-card-fallback");
						object textContent2;
						if (!(attached2.Type == "Hidden"))
						{
							string name2 = attached2.Name;
							textContent2 = ((name2 != null && name2.Length > 0) ? attached2.Name.Substring(0, Math.Min(3, attached2.Name.Length)) : "?");
						}
						else
						{
							textContent2 = "?";
						}
						__builder.AddContent(320, (string?)textContent2);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			if (Player.Supports.Count == 0)
			{
				__builder.AddMarkupContent(321, "<div class=\"empty-slot\">No supports</div>");
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(322, "\n\n        \n        ");
			__builder.OpenElement(323, "div");
			__builder.AddAttribute(324, "class", "card-group upgrades");
			__builder.OpenElement(325, "div");
			__builder.AddAttribute(326, "class", "group-header");
			__builder.AddMarkupContent(327, "<span class=\"group-icon\">Upgrades</span>\n                ");
			__builder.OpenElement(328, "span");
			__builder.AddAttribute(329, "class", "group-count");
			__builder.AddContent(330, (Player?.Upgrades?.Count).GetValueOrDefault());
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(331, "\n            ");
			__builder.OpenElement(332, "div");
			__builder.AddAttribute(333, "class", "cards-row");
			foreach (CardDto upgrade in Ordered("upgrades", Player?.Upgrades ?? new List<CardDto>()))
			{
				__builder.OpenElement(334, "div");
				string[] array2 = new string[8]
				{
					"board-card upgrade-card ",
					(!upgrade.Ready) ? "exhausted" : "",
					" ",
					(!upgrade.FaceUp) ? "face-down" : "",
					" ",
					upgrade.CanUseAbility ? "can-use-ability" : "",
					" ",
					null
				};
				List<CardDto> attachedCards2 = upgrade.AttachedCards;
				array2[7] = ((attachedCards2 != null && attachedCards2.Any()) ? "has-attached" : "");
				__builder.AddAttribute(335, "class", string.Concat(array2));
				__builder.AddAttribute(336, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => HoverCard(upgrade, e)));
				__builder.AddAttribute(337, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () => ClearHover()));
				__builder.AddAttribute(338, "onclick", EventCallback.Factory.Create(this, (MouseEventArgs e) => ClickCard(upgrade, e)));
				__builder.AddAttribute(339, "draggable", IsCurrentPlayer ? "true" : "false");
				__builder.AddAttribute(340, "ondragstart", EventCallback.Factory.Create<DragEventArgs>(this, () =>
				{
					StartZoneDrag("upgrades", upgrade.UniqueId);
				}));
				__builder.AddAttribute(341, "ondragover", EventCallback.Factory.Create((object)this, (Action<DragEventArgs>)OnDragOverNoop));
				__builder.AddEventPreventDefaultAttribute(342, "ondragover", value: true);
				__builder.AddAttribute(343, "ondragenter", EventCallback.Factory.Create((object)this, (Action<DragEventArgs>)OnDragOverNoop));
				__builder.AddEventPreventDefaultAttribute(344, "ondragenter", value: true);
				__builder.AddAttribute(345, "ondrop", EventCallback.Factory.Create<DragEventArgs>(this, () =>
				{
					DropOnZoneCard("upgrades", Player?.Upgrades ?? new List<CardDto>(), upgrade.UniqueId);
				}));
				__builder.AddEventPreventDefaultAttribute(346, "ondrop", value: true);
				if (!string.IsNullOrEmpty(upgrade.ImageUrl))
				{
					__builder.OpenElement(347, "img");
					__builder.AddAttribute(348, "src", upgrade.ImageUrl);
					__builder.AddAttribute(349, "alt", upgrade.Name);
					__builder.AddAttribute(350, "class", "card-image");
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(351, "div");
					__builder.AddAttribute(352, "class", "card-fallback");
					__builder.OpenElement(353, "div");
					__builder.AddAttribute(354, "class", "card-name");
					__builder.AddContent(355, upgrade.Name);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				int usesCount2 = GetUsesCount(upgrade);
				int countersCount3 = GetCountersCount(upgrade);
				if (usesCount2 > 0)
				{
					__builder.OpenElement(356, "div");
					__builder.AddAttribute(357, "class", "uses-badge");
					__builder.AddContent(358, usesCount2);
					__builder.CloseElement();
				}
				if (countersCount3 > 0)
				{
					__builder.OpenElement(359, "div");
					__builder.AddAttribute(360, "class", "counters-badge");
					__builder.AddContent(361, countersCount3);
					__builder.CloseElement();
				}
				if (upgrade.AttachedCards != null && upgrade.AttachedCards.Any())
				{
					__builder.OpenElement(362, "div");
					__builder.AddAttribute(363, "class", "attached-cards-count");
					__builder.AddAttribute(364, "title", upgrade.AttachedCards.Count + " attached: " + string.Join(", ", upgrade.AttachedCards.Select((CardDto a) => (!(a.Type == "Hidden")) ? a.Name : "Face-down card")));
					__builder.AddContent(365, upgrade.AttachedCards.Count);
					__builder.CloseElement();
				}
				if (upgrade.Name == "Blackout" || upgrade.Name == "Tic-Tac-Toe")
				{
					__builder.OpenComponent<MetagameGrid>(366);
					__builder.AddComponentParameter(367, "Card", RuntimeHelpers.TypeCheck(upgrade));
					__builder.CloseComponent();
				}
				__builder.CloseElement();
				if (upgrade.AttachedCards == null || !upgrade.AttachedCards.Any())
				{
					continue;
				}
				__builder.OpenElement(368, "div");
				__builder.AddAttribute(369, "class", "attached-cards-stack");
				foreach (CardDto attached3 in upgrade.AttachedCards)
				{
					__builder.OpenElement(370, "div");
					__builder.AddAttribute(371, "class", "attached-mini-card " + ((!attached3.Ready) ? "exhausted" : ""));
					__builder.AddAttribute(372, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => HoverCard(attached3, e)));
					__builder.AddAttribute(373, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () => ClearHover()));
					__builder.AddAttribute(374, "title", attached3.Name + ((!attached3.Ready) ? " (exhausted)" : ""));
					if (!string.IsNullOrEmpty(attached3.ImageUrl))
					{
						__builder.OpenElement(375, "img");
						__builder.AddAttribute(376, "src", attached3.ImageUrl);
						__builder.AddAttribute(377, "alt", attached3.Name);
						__builder.AddAttribute(378, "class", "mini-card-image");
						__builder.CloseElement();
					}
					else
					{
						__builder.OpenElement(379, "div");
						__builder.AddAttribute(380, "class", "mini-card-fallback");
						string name3 = attached3.Name;
						__builder.AddContent(381, (name3 != null && name3.Length > 0) ? attached3.Name.Substring(0, Math.Min(3, attached3.Name.Length)) : "?");
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			PlayerStateDto player = Player;
			if (player != null && player.Upgrades?.Count == 0)
			{
				__builder.AddMarkupContent(382, "<div class=\"empty-slot\">No upgrades</div>");
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(383, "\n\n    \n    ");
			__builder.OpenElement(384, "div");
			__builder.AddAttribute(385, "class", "deck-section");
			__builder.OpenElement(386, "div");
			__builder.AddAttribute(387, "class", "deck-pile");
			__builder.AddAttribute(388, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnDeckClick.InvokeAsync("player")));
			__builder.AddAttribute(389, "style", "cursor: pointer;");
			__builder.AddAttribute(390, "title", "Click to view deck");
			__builder.OpenElement(391, "div");
			__builder.AddAttribute(392, "class", "deck-count");
			__builder.AddContent(393, Player?.DeckCount ?? 0);
			__builder.CloseElement();
			__builder.AddMarkupContent(394, "\n            ");
			__builder.AddMarkupContent(395, "<div class=\"deck-label\">Deck</div>");
			__builder.CloseElement();
			if (Player?.RevealedTopCard != null)
			{
				CardDto topCard = Player.RevealedTopCard;
				__builder.OpenElement(396, "div");
				__builder.AddAttribute(397, "class", "deck-topcard-display");
				__builder.OpenElement(398, "div");
				__builder.AddAttribute(399, "class", "board-card deck-topcard " + (Player.RevealedTopCardPlayable ? "can-use-ability" : ""));
				__builder.AddAttribute(400, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => HoverCard(topCard, e)));
				__builder.AddAttribute(401, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () => ClearHover()));
				__builder.AddAttribute(402, "onclick", EventCallback.Factory.Create(this, (MouseEventArgs e) => ClickTopCard(topCard, e)));
				__builder.AddAttribute(403, "title", "Top of deck (faceup)");
				if (!string.IsNullOrEmpty(topCard.ImageUrl))
				{
					__builder.OpenElement(404, "img");
					__builder.AddAttribute(405, "src", topCard.ImageUrl);
					__builder.AddAttribute(406, "alt", topCard.Name);
					__builder.AddAttribute(407, "class", "card-image");
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(408, "div");
					__builder.AddAttribute(409, "class", "card-fallback");
					__builder.OpenElement(410, "div");
					__builder.AddAttribute(411, "class", "card-name");
					__builder.AddContent(412, topCard.Name);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.AddMarkupContent(413, "<div class=\"deck-topcard-label\">Top of Deck</div>");
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.OpenElement(414, "div");
			__builder.AddAttribute(415, "class", "discard-pile");
			__builder.AddAttribute(416, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnDeckClick.InvokeAsync("player-discard")));
			__builder.AddAttribute(417, "style", "cursor: pointer;");
			__builder.AddAttribute(418, "title", "Click to view discard");
			__builder.OpenElement(419, "div");
			__builder.AddAttribute(420, "class", "discard-count");
			__builder.AddContent(421, Player?.DiscardCount ?? 0);
			__builder.CloseElement();
			__builder.AddMarkupContent(422, "\n            ");
			__builder.AddMarkupContent(423, "<div class=\"discard-label\">Discard</div>");
			__builder.CloseElement();
			if ((Player?.InvocationDeckCount ?? 0) > 0 || (Player?.InvocationDiscardCount ?? 0) > 0)
			{
				CardDto topInvocation = GetTopInvocationCard();
				if (topInvocation != null)
				{
					__builder.OpenElement(424, "div");
					__builder.AddAttribute(425, "class", "invocation-card-display");
					__builder.OpenElement(426, "div");
					__builder.AddAttribute(427, "class", "board-card invocation-card");
					__builder.AddAttribute(428, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => HoverCard(topInvocation, e)));
					__builder.AddAttribute(429, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () => ClearHover()));
					__builder.AddAttribute(430, "onclick", EventCallback.Factory.Create(this, (MouseEventArgs e) => ClickInvocationCard(topInvocation, e)));
					if (!string.IsNullOrEmpty(topInvocation.ImageUrl))
					{
						__builder.OpenElement(431, "img");
						__builder.AddAttribute(432, "src", topInvocation.ImageUrl);
						__builder.AddAttribute(433, "alt", topInvocation.Name);
						__builder.AddAttribute(434, "class", "card-image");
						__builder.CloseElement();
					}
					else
					{
						__builder.OpenElement(435, "div");
						__builder.AddAttribute(436, "class", "card-fallback invocation-fallback");
						__builder.OpenElement(437, "div");
						__builder.AddAttribute(438, "class", "card-name");
						__builder.AddContent(439, topInvocation.Name);
						__builder.CloseElement();
						__builder.AddMarkupContent(440, "\n                                ");
						__builder.AddMarkupContent(441, "<div class=\"card-type\">Invocation</div>");
						__builder.CloseElement();
					}
					__builder.OpenElement(442, "div");
					__builder.AddAttribute(443, "class", "invocation-deck-count");
					__builder.AddContent(444, Player?.InvocationDeckCount ?? 0);
					__builder.CloseElement();
					__builder.CloseElement();
					if ((Player?.InvocationDiscardCount ?? 0) > 0)
					{
						__builder.OpenElement(445, "div");
						__builder.AddAttribute(446, "class", "invocation-discard-indicator");
						__builder.AddAttribute(447, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnDeckClick.InvokeAsync("invocation-discard")));
						__builder.OpenElement(448, "span");
						__builder.AddAttribute(449, "class", "discard-count");
						__builder.AddContent(450, Player?.InvocationDiscardCount ?? 0);
						__builder.CloseElement();
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				else if ((Player?.InvocationDeckCount ?? 0) > 0)
				{
					__builder.OpenElement(451, "div");
					__builder.AddAttribute(452, "class", "invocation-deck-pile");
					__builder.AddAttribute(453, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnDeckClick.InvokeAsync("invocation")));
					__builder.AddAttribute(454, "style", "cursor: pointer;");
					__builder.AddAttribute(455, "title", "Click to view Invocation deck");
					__builder.OpenElement(456, "div");
					__builder.AddAttribute(457, "class", "invocation-count");
					__builder.AddContent(458, Player?.InvocationDeckCount ?? 0);
					__builder.CloseElement();
					__builder.AddMarkupContent(459, "\n                    ");
					__builder.AddMarkupContent(460, "<div class=\"invocation-label\">Invocation</div>");
					__builder.CloseElement();
				}
				if ((Player?.InvocationDiscardCount ?? 0) > 0 && topInvocation == null)
				{
					__builder.OpenElement(461, "div");
					__builder.AddAttribute(462, "class", "invocation-discard-pile");
					__builder.AddAttribute(463, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnDeckClick.InvokeAsync("invocation-discard")));
					__builder.AddAttribute(464, "style", "cursor: pointer;");
					__builder.AddAttribute(465, "title", "Click to view Invocation discards");
					__builder.OpenElement(466, "div");
					__builder.AddAttribute(467, "class", "invocation-discard-count");
					__builder.AddContent(468, Player?.InvocationDiscardCount ?? 0);
					__builder.CloseElement();
					__builder.AddMarkupContent(469, "\n                    ");
					__builder.AddMarkupContent(470, "<div class=\"invocation-discard-label\">Inv. Discard</div>");
					__builder.CloseElement();
				}
			}
			if ((Player?.SenseDeckCount ?? 0) > 0)
			{
				CardDto topSense = Player?.SenseDeck?.FirstOrDefault();
				if (topSense != null)
				{
					__builder.OpenElement(471, "div");
					__builder.AddAttribute(472, "class", "invocation-card-display");
					__builder.AddAttribute(473, "title", "Sense deck: Daredevil's ability plays the top card. Click to view the full order.");
					__builder.OpenElement(474, "div");
					__builder.AddAttribute(475, "class", "board-card invocation-card");
					__builder.AddAttribute(476, "style", "cursor: pointer;");
					__builder.AddAttribute(477, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnDeckClick.InvokeAsync("sense")));
					__builder.AddAttribute(478, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => HoverCard(topSense, e)));
					__builder.AddAttribute(479, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () => ClearHover()));
					if (!string.IsNullOrEmpty(topSense.ImageUrl))
					{
						__builder.OpenElement(480, "img");
						__builder.AddAttribute(481, "src", topSense.ImageUrl);
						__builder.AddAttribute(482, "alt", topSense.Name);
						__builder.AddAttribute(483, "class", "card-image");
						__builder.CloseElement();
					}
					else
					{
						__builder.OpenElement(484, "div");
						__builder.AddAttribute(485, "class", "card-fallback invocation-fallback");
						__builder.OpenElement(486, "div");
						__builder.AddAttribute(487, "class", "card-name");
						__builder.AddContent(488, topSense.Name);
						__builder.CloseElement();
						__builder.AddMarkupContent(489, "\n                                ");
						__builder.AddMarkupContent(490, "<div class=\"card-type\">Sense</div>");
						__builder.CloseElement();
					}
					__builder.OpenElement(491, "div");
					__builder.AddAttribute(492, "class", "invocation-deck-count");
					__builder.AddContent(493, Player?.SenseDeckCount ?? 0);
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
				}
			}
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.AddMarkupContent(494, "<style>\n    .player-board-area {\n        display: grid;\n        grid-template-columns: clamp(148px, 19vh, 180px) 1fr 80px;\n        gap: 8px;\n        background: linear-gradient(135deg, rgba(22, 27, 34, 0.95) 0%, rgba(13, 17, 23, 0.95) 100%);\n        border: 1px solid var(--border-default);\n        border-radius: 10px;\n        padding: 8px;\n        margin-bottom: 0;\n        min-height: 0;\n    }\n\n    /* Identity Section */\n    .identity-section {\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        gap: 6px;\n        min-width: 0;\n    }\n\n    /* The identity renders as a featured-slot inside a fixed clamp() grid\n     * column. Firefox computes the slot's min-content wider than the column\n     * (it doesn't collapse the inner state the way Chromium does), and the\n     * centered overflow clipped the LEFT edge of the card. Pin the slot to\n     * the column width; the inner state has min-width:0 and shrinks. */\n    .identity-section > .featured-slot {\n        width: 100%;\n        min-width: 0;\n    }\n\n    /* When the player section scrolls (lots of upgrades in play), keep the\n       hero identity pinned in view — the scroll container is .my-player-section\n       on the game board. */\n    .my-player-section .player-board-area .identity-section {\n        position: sticky;\n        top: 0;\n        align-self: start;\n        z-index: 3;\n    }\n\n    .identity-card {\n        /* The identity column is clamp(148px, 19vh, 180px) — on short windows it\n         * shrinks below 180px, and a fixed-width card centered in it overflowed\n         * and clipped on the left. Fit the column instead. */\n        width: 100%;\n        max-width: 180px;\n        border-radius: 10px;\n        overflow: hidden;\n        cursor: pointer;\n        transition: all 0.2s ease;\n        position: relative;\n    }\n\n    .identity-card:hover {\n        transform: scale(1.03);\n        z-index: 5;\n    }\n\n    .identity-card.hero-form {\n        background: linear-gradient(180deg, rgba(220, 53, 69, 0.3) 0%, rgba(13, 17, 23, 0.9) 100%);\n        border: 2px solid var(--color-danger);\n        box-shadow: 0 0 15px rgba(220, 53, 69, 0.3);\n    }\n\n    .identity-card.alter-ego-form {\n        background: linear-gradient(180deg, rgba(108, 117, 125, 0.3) 0%, rgba(13, 17, 23, 0.9) 100%);\n        border: 2px solid #6c757d;\n        box-shadow: 0 0 15px rgba(108, 117, 125, 0.3);\n    }\n\n    /* Identity image container for exhausted state */\n    .identity-image-container {\n        position: relative;\n        transition: transform 0.3s ease;\n    }\n\n    /* Exhausted identity - only the image rotates, not the whole card.\n       No extra vertical margin: it would push villain content (env row) past\n       the visible area. Slight scale-down keeps the rotated art inside the card. */\n    .identity-image-container.exhausted {\n        transform: rotate(90deg) scale(0.78);\n        transform-origin: center;\n        filter: brightness(0.7) saturate(0.8);\n    }\n\n    .identity-image-container.exhausted:hover {\n        transform: rotate(90deg) scale(0.82);\n        filter: brightness(0.85) saturate(0.9);\n    }\n\n    .identity-image {\n        width: 100%;\n        /* Scale with viewport — short browsers get smaller art, tall ones get up to 200px */\n        height: clamp(130px, 19vh, 200px);\n        object-fit: cover;\n        object-position: top;\n    }\n\n    .identity-fallback {\n        width: 100%;\n        height: clamp(130px, 19vh, 200px);\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        background: var(--surface-input);\n    }\n\n    .identity-initial {\n        font-size: 3rem;\n        font-weight: bold;\n        color: var(--text-secondary);\n    }\n\n    .identity-info {\n        padding: 4px 6px;\n        text-align: center;\n    }\n\n    .identity-name {\n        font-weight: bold;\n        color: var(--text-primary);\n        font-size: 0.8rem;\n        margin-bottom: 2px;\n    }\n\n    .form-badge {\n        display: inline-block;\n        padding: 2px 8px;\n        border-radius: 10px;\n        font-size: 0.7rem;\n        font-weight: bold;\n    }\n\n    .form-badge.hero {\n        background: var(--color-danger);\n        color: white;\n    }\n\n    .form-badge.alter-ego {\n        background: #6c757d;\n        color: white;\n    }\n\n    .health-bar {\n        height: 18px;\n        background: rgba(255, 255, 255, 0.06);\n        margin: 6px 6px 4px;\n        border-radius: 9px;\n        position: relative;\n        overflow: hidden;\n        box-shadow: inset 0 0 0 0.5px rgba(255, 255, 255, 0.08);\n    }\n\n    .health-fill {\n        height: 100%;\n        background: linear-gradient(90deg, #2a8a4a, var(--health-hero));\n        border-radius: 9px;\n        transition: width var(--dur-slow) var(--ease-out),\n                    background var(--dur-base) var(--ease-out);\n        box-shadow: 0 0 8px rgba(63, 207, 122, 0.4);\n    }\n\n    .health-fill.warning {\n        background: linear-gradient(90deg, #c89a32, var(--color-warning));\n        box-shadow: 0 0 8px rgba(255, 214, 10, 0.35);\n    }\n\n    .health-fill.critical {\n        background: linear-gradient(90deg, #c8362c, var(--color-danger));\n        box-shadow: 0 0 10px rgba(255, 69, 58, 0.5);\n    }\n\n    .health-bar.pulse-critical {\n        animation: hp-pulse 1.4s ease-in-out infinite;\n    }\n\n    @keyframes hp-pulse {\n        0%, 100% { box-shadow: inset 0 0 0 0.5px rgba(255, 255, 255, 0.08); }\n        50%      { box-shadow: inset 0 0 0 1px var(--color-danger),\n                                0 0 10px rgba(255, 69, 58, 0.4); }\n    }\n\n    .health-text {\n        position: absolute;\n        top: 50%;\n        left: 50%;\n        transform: translate(-50%, -50%);\n        font-size: 0.75rem;\n        font-weight: var(--fw-bold);\n        font-variant-numeric: tabular-nums;\n        color: var(--text-primary);\n        text-shadow: 0 1px 2px rgba(0, 0, 0, 0.8);\n        letter-spacing: -0.01em;\n    }\n\n    .identity-stats {\n        display: flex;\n        justify-content: space-around;\n        padding: 3px 6px;\n        background: rgba(0, 0, 0, 0.3);\n    }\n\n    .stat {\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n    }\n\n    .stat-label {\n        font-size: 0.55rem;\n        color: var(--text-secondary);\n    }\n\n    .stat-value {\n        font-size: 0.8rem;\n        font-weight: bold;\n        color: var(--text-primary);\n    }\n\n    .status-badges {\n        display: flex;\n        flex-wrap: wrap;\n        gap: 6px;\n        justify-content: center;\n        padding: 6px;\n    }\n\n    .status-badge {\n        padding: 4px 10px;\n        border-radius: 6px;\n        font-size: 0.75rem;\n        font-weight: bold;\n        letter-spacing: 0.5px;\n        text-shadow: 0 1px 2px rgba(0,0,0,0.2);\n        box-shadow: 0 2px 4px rgba(0,0,0,0.3);\n        animation: statusPulse 2s ease-in-out infinite;\n    }\n\n    @keyframes statusPulse {\n        0%, 100% { opacity: 1; }\n        50% { opacity: 0.8; }\n    }\n\n    .status-badge.exhausted { background: var(--aspect-justice); color: var(--surface-base); border: 1px solid #f0c040; }\n    .status-badge.stunned { background: #2563eb; color: #fff; border: 1px solid #60a5fa; }\n    .status-badge.confused { background: #7c3aed; color: white; border: 1px solid #a78bfa; }\n    .status-badge.tough { background: #16a34a; color: #fff; border: 1px solid #4ade80; }\n    .status-badge.weakened { background: #b91c1c; color: #fff; border: 1px solid var(--color-danger); }\n    .status-badge.empowered { background: #b45309; color: #fff; border: 1px solid var(--color-warning); }\n\n    /* Identity Tokens (Vengeance, etc.) */\n    .identity-tokens {\n        display: flex;\n        flex-wrap: wrap;\n        gap: 4px;\n        justify-content: center;\n        padding: 6px;\n        background: rgba(0, 0, 0, 0.3);\n    }\n\n    .identity-token {\n        display: flex;\n        align-items: center;\n        gap: 4px;\n        background: linear-gradient(135deg, #f0883e, var(--aspect-justice));\n        padding: 3px 8px;\n        border-radius: 12px;\n        box-shadow: 0 2px 4px rgba(0, 0, 0, 0.3);\n    }\n\n    .token-count {\n        font-size: 0.9rem;\n        font-weight: bold;\n        color: var(--surface-base);\n    }\n\n    .token-type {\n        font-size: 0.6rem;\n        color: var(--surface-base);\n        text-transform: uppercase;\n    }\n\n    /* Negative Effects Row (Attachments like Counterspell, Obligations like Physical Toll) */\n    /* Identity attachment fan: fixed-height strip of overlapping thumbnails so\n       upgrades/tucked/attached cards never change the identity column height.\n       Kind is conveyed by the bottom color bar (green upgrade, gold tucked,\n       red attached) + tooltip; the shared hover preview shows the full card. */\n    .identity-attach-strip {\n        display: flex;\n        align-items: flex-end;\n        justify-content: center;\n        height: 66px;\n        padding: 2px 4px 0;\n        overflow: visible;\n    }\n\n    .attach-thumb {\n        width: 44px;\n        height: 60px;\n        flex-shrink: 0;\n        border-radius: 4px;\n        overflow: hidden;\n        position: relative;\n        cursor: pointer;\n        border: 1px solid var(--border-default);\n        box-shadow: 0 2px 6px rgba(0, 0, 0, 0.55);\n        background: #0d1117;\n        transition: transform 0.15s ease, box-shadow 0.15s ease;\n    }\n\n    .attach-thumb + .attach-thumb {\n        margin-left: -26px;\n    }\n\n    .attach-thumb:hover {\n        transform: translateY(-8px) scale(1.35);\n        z-index: 10;\n        box-shadow: 0 6px 14px rgba(0, 0, 0, 0.7);\n    }\n\n    .attach-thumb .card-image {\n        width: 100%;\n        height: 100%;\n        object-fit: cover;\n        object-position: top;\n    }\n\n    .attach-thumb::after {\n        content: \"\";\n        position: absolute;\n        left: 0;\n        right: 0;\n        bottom: 0;\n        height: 3px;\n        z-index: 2;\n    }\n\n    .attach-thumb--upgrade { border-color: #2e8b57; }\n    .attach-thumb--upgrade::after { background: #2e8b57; }\n    .attach-thumb--tucked { border-color: #d4a017; }\n    .attach-thumb--tucked::after { background: #d4a017; }\n    .attach-thumb--attached { border-color: #8b0000; }\n    .attach-thumb--attached::after { background: #8b0000; }\n\n    .attach-thumb.exhausted {\n        /* Sideways like every other exhausted player card */\n        transform: rotate(90deg) scale(0.85);\n        filter: brightness(0.7) saturate(0.8);\n    }\n\n    .attach-thumb.exhausted:hover {\n        /* Stay rotated while zooming (the generic hover transform would un-rotate) */\n        transform: rotate(90deg) scale(1.25);\n        filter: brightness(0.85) saturate(0.9);\n        z-index: 10;\n    }\n\n    .attach-thumb.can-use-ability {\n        border-color: #ffd700;\n        box-shadow: 0 0 8px rgba(255, 215, 0, 0.6);\n    }\n\n    .attach-thumb-fallback {\n        width: 100%;\n        height: 100%;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        text-align: center;\n        padding: 2px;\n        font-size: 0.5rem;\n        font-weight: 600;\n        color: #e8eaed;\n        overflow: hidden;\n    }\n\n    .attach-thumb-fallback--upgrade { background: linear-gradient(135deg, #1f6b3a, #0e3a1f); }\n    .attach-thumb-fallback--tucked { background: linear-gradient(135deg, #7a5c0e, #3d2f08); }\n    .attach-thumb-fallback--attached { background: linear-gradient(135deg, #8b0000, #4a0000); }\n\n    .attach-thumb-tokens {\n        position: absolute;\n        top: 2px;\n        right: 2px;\n        min-width: 14px;\n        padding: 0 3px;\n        border-radius: 7px;\n        background: rgba(13, 17, 23, 0.9);\n        border: 1px solid #ffd700;\n        color: #ffd700;\n        font-size: 0.6rem;\n        font-weight: bold;\n        text-align: center;\n        z-index: 3;\n    }\n\n    /* Acceleration icons granted to a card in play (Mojo in the Middle -> obligations).\n       Bottom-left so it never collides with the token count in the top-right. */\n    .attach-thumb-threat {\n        position: absolute;\n        bottom: 2px;\n        right: 2px;\n        min-width: 14px;\n        padding: 0 3px;\n        border-radius: 7px;\n        background: rgba(13, 17, 23, 0.9);\n        border: 1px solid var(--threat, #c77dff);\n        color: var(--threat, #c77dff);\n        font-size: 0.6rem;\n        font-weight: bold;\n        text-align: center;\n        z-index: 3;\n    }\n\n    .attach-thumb-accel {\n        position: absolute;\n        bottom: 2px;\n        left: 2px;\n        display: inline-flex;\n        align-items: center;\n        gap: 1px;\n        padding: 0 3px;\n        border-radius: 7px;\n        background: rgba(13, 17, 23, 0.9);\n        border: 1px solid #f0883e;\n        color: #f0883e;\n        font-size: 0.6rem;\n        font-weight: bold;\n        z-index: 3;\n    }\n\n    /* Attachment Tokens */\n    .attachment-tokens {\n        position: absolute;\n        top: 4px;\n        right: 4px;\n        display: flex;\n        flex-direction: column;\n        gap: 2px;\n        z-index: 2;\n    }\n\n    .token-badge {\n        display: flex;\n        align-items: center;\n        gap: 2px;\n        padding: 2px 6px;\n        border-radius: 8px;\n        font-size: 0.65rem;\n        font-weight: bold;\n        color: white;\n        text-shadow: 0 1px 2px rgba(0, 0, 0, 0.8);\n    }\n\n    .token-poison {\n        background: linear-gradient(135deg, #4a0080, #800080);\n        border: 1px solid #9932cc;\n        box-shadow: 0 0 6px rgba(153, 50, 204, 0.6);\n    }\n\n    .token-damage {\n        background: linear-gradient(135deg, #8b0000, var(--color-danger));\n        border: 1px solid var(--color-danger);\n    }\n\n    .token-threat {\n        background: linear-gradient(135deg, #856404, var(--color-warning));\n        border: 1px solid var(--marvel-gold);\n        color: #000;\n        text-shadow: none;\n    }\n\n    .token-default {\n        background: linear-gradient(135deg, var(--border-default), var(--border-prominent));\n        border: 1px solid #6e7681;\n    }\n\n    /* Cards Section - horizontal layout so allies/supports/upgrades share the row */\n    .cards-section {\n        display: grid;\n        grid-template-columns: 1fr 1fr 1fr;\n        gap: 6px;\n        min-height: 0;\n        min-width: 0;\n    }\n\n    /* Hotfix: 3 columns crush at narrow widths — header labels overlap\n     * (\"AlliesSupportsUpgrades\" runs together). Stack to a single column\n     * below 900px so each row gets its own horizontal scroller. */\n    @media (max-width: 900px) {\n        .cards-section {\n            grid-template-columns: 1fr;\n            gap: 4px;\n        }\n\n        .cards-section .cards-row {\n            overflow-x: auto;\n            flex-wrap: nowrap;\n            -webkit-overflow-scrolling: touch;\n            min-height: auto;\n        }\n    }\n\n    /* ===== Phone (≤767px) — single-column player board (mobile plan M2) =====\n     *\n     * The desktop board is a 3-column grid (identity 148-180px | cards | 80px\n     * piles); on a 390px phone that leaves ~130px for the card rows. Stack\n     * to one column: identity strip → ally/upgrade/support scroll rows →\n     * deck+discard piles in a horizontal row. */\n    @media (max-width: 767px) {\n        .player-board-area {\n            grid-template-columns: minmax(0, 1fr);\n            gap: 3px;\n            padding: 3px 6px;\n        }\n\n        /* One-screen dashboard: slim identity strip to match the villain's. */\n        .identity-section {\n            gap: 3px;\n        }\n\n        .identity-section .featured-slot {\n            padding: 3px 6px;\n            gap: 6px;\n        }\n\n        .identity-section .featured-slot__thumb {\n            width: 34px;\n            min-width: 34px;\n            height: 46px;\n        }\n\n        .identity-section .featured-slot__name {\n            font-size: 0.72rem;\n        }\n\n        .identity-section .featured-slot__hp {\n            height: 9px;\n        }\n\n        .identity-section .featured-slot__hp-text {\n            font-size: 8px;\n        }\n\n        .identity-section .featured-slot__stats {\n            gap: 6px;\n            font-size: 0.68rem;\n        }\n\n        .identity-attach-strip {\n            height: 44px;\n        }\n\n        .identity-attach-strip .attach-thumb {\n            width: 30px;\n            height: 42px;\n        }\n\n        /* Card groups: whisper-quiet headers, tight scroll rows. The\n         * .player-board-area prefix outranks the base rules that sit later\n         * in this file. */\n        .player-board-area .card-group {\n            padding: 2px 4px;\n        }\n\n        .player-board-area .group-header {\n            margin-bottom: 1px;\n            padding-bottom: 1px;\n        }\n\n        .player-board-area .group-icon,\n        .player-board-area .group-count {\n            font-size: 8px;\n        }\n\n        /* All three in-play groups on ONE horizontal line: caps the section\n         * at a single tile row no matter how much is in play. */\n        .cards-section {\n            display: flex;\n            flex-flow: row nowrap;\n            overflow-x: auto;\n            -webkit-overflow-scrolling: touch;\n            gap: 4px;\n        }\n\n        .cards-section .card-group {\n            flex: 0 0 auto;\n        }\n\n        .cards-section .cards-row {\n            gap: 3px;\n            flex-wrap: nowrap;\n            overflow-x: visible;\n        }\n\n        .attached-cards-stack .attached-mini-card {\n            width: 24px;\n            height: 34px;\n        }\n\n        /* The featured-slot identity strip already stretches full width;\n         * cap the attach fan's centering and let it scroll if crowded. */\n        .identity-attach-strip {\n            max-width: 100%;\n            overflow-x: auto;\n            -webkit-overflow-scrolling: touch;\n            justify-content: flex-start;\n        }\n\n        /* Sticky identity fights the single-column flow on phones — the\n         * strip would cover the rows beneath it while scrolling. */\n        .my-player-section .player-board-area .identity-section {\n            position: static;\n        }\n\n        /* .player-board-area prefix: the base .deck-section rule sits LATER\n         * in this file and wins a plain class tie — piles rendered stacked\n         * (~300px tall) instead of a slim row. */\n        .player-board-area .deck-section {\n            flex-direction: row;\n            flex-wrap: wrap;\n            justify-content: flex-start;\n            gap: 6px;\n        }\n\n        .player-board-area .deck-pile,\n        .player-board-area .discard-pile {\n            width: 56px;\n            padding: 3px 4px;\n            font-size: 0.7rem;\n        }\n\n        .player-board-area .deck-count,\n        .player-board-area .discard-count {\n            font-size: 0.85rem;\n        }\n\n        /* Hover-lift wobbles cards during touch scroll-drags. */\n        .board-card:hover,\n        .attached-mini-card:hover {\n            transform: none;\n        }\n    }\n\n    .card-group {\n        background: rgba(0, 0, 0, 0.2);\n        border-radius: 6px;\n        padding: 4px 6px;\n        min-width: 0;\n        display: flex;\n        flex-direction: column;\n    }\n\n    .group-header {\n        display: flex;\n        align-items: center;\n        gap: 6px;\n        margin-bottom: 3px;\n        padding-bottom: 2px;\n        border-bottom: 1px solid var(--border-default);\n    }\n\n    .group-icon {\n        font-size: 0.7rem;\n        font-weight: bold;\n    }\n\n    .allies .group-icon { color: var(--aspect-justice); }\n    .supports .group-icon { color: var(--color-success); }\n    .upgrades .group-icon { color: var(--color-purple); }\n\n    .group-count {\n        background: var(--border-default);\n        padding: 1px 6px;\n        border-radius: 8px;\n        font-size: 0.65rem;\n        color: var(--text-secondary);\n    }\n\n    .cards-row {\n        display: flex;\n        flex-wrap: wrap;\n        gap: 4px;\n        align-items: center;\n        min-height: var(--board-card-h, 96px);\n        min-width: 0;\n    }\n\n    .board-card {\n        width: var(--board-card-w, 68px);\n        height: var(--board-card-h, 96px);\n        border-radius: 5px;\n        overflow: hidden;\n        cursor: pointer;\n        transition: all 0.2s ease;\n        position: relative;\n        border: 2px solid transparent;\n    }\n\n    /* Drag-to-reorder: the img must not intercept drag events or dragstart never\n       reaches the draggable parent. Touch devices don't fire HTML5 drag — no-op. */\n    .board-card[draggable=\"true\"] img { pointer-events: none; -webkit-user-drag: none; }\n\n    .board-card:hover {\n        transform: translateY(-8px) scale(1.05);\n        z-index: 10;\n    }\n\n    .board-card.ally-card {\n        border-color: var(--aspect-justice);\n        /* Own scale (see --ally-card-w): at the shared board-card width the three stats\n           could not sit on one line and the bar wrapped over the art. */\n        width: var(--ally-card-w, var(--board-card-w, 68px));\n        height: calc(var(--ally-card-w, var(--board-card-w, 68px)) * 1.41);\n    }\n\n\n    .ally-card:hover {\n        box-shadow: 0 4px 15px rgba(210, 153, 34, 0.4);\n    }\n    \n    /* Attachment indicators - positioned outside card to not obscure art */\n    .attachment-indicators {\n        position: absolute;\n        top: -8px;\n        right: -8px;\n        display: flex;\n        gap: 3px;\n        z-index: 15;\n    }\n    \n    .attachment-badge {\n        width: 20px;\n        height: 20px;\n        background: linear-gradient(135deg, #4a9eff, #2e7dd6);\n        border: 2px solid #1a1a2e;\n        border-radius: 50%;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        box-shadow: 0 2px 4px rgba(0, 0, 0, 0.3);\n        cursor: help;\n        transition: all 0.2s ease;\n        position: relative;\n    }\n    \n    /* Different colors for different attachment types */\n    .attachment-badge.upgrade-type {\n        background: linear-gradient(135deg, var(--marvel-gold), #ffb800);\n    }\n    \n    .attachment-badge.attachment-type {\n        background: linear-gradient(135deg, #9c27b0, #7b1fa2);\n    }\n    \n    .attachment-badge.default-type {\n        background: linear-gradient(135deg, #4a9eff, #2e7dd6);\n    }\n    \n    .attachment-badge:hover {\n        transform: scale(1.2);\n        z-index: 20;\n        box-shadow: 0 3px 6px rgba(0, 0, 0, 0.5);\n    }\n    \n    .attachment-icon {\n        position: absolute;\n        top: -2px;\n        right: -2px;\n        font-size: 8px;\n        display: none; /* Hide icon by default, show on hover */\n    }\n    \n    .attachment-badge:hover .attachment-icon {\n        display: block;\n    }\n    \n    .attachment-initial {\n        font-size: 11px;\n        font-weight: bold;\n        color: white;\n        text-shadow: 0 1px 2px rgba(0, 0, 0, 0.5);\n    }\n    \n    /* Tooltip enhancement */\n    .attachment-badge::after {\n        content: attr(title);\n        position: absolute;\n        bottom: 100%;\n        left: 50%;\n        transform: translateX(-50%);\n        background: #1a1a2e;\n        color: white;\n        padding: 4px 8px;\n        border-radius: 4px;\n        font-size: 11px;\n        white-space: nowrap;\n        opacity: 0;\n        pointer-events: none;\n        transition: opacity 0.2s;\n        margin-bottom: 4px;\n        box-shadow: 0 2px 4px rgba(0, 0, 0, 0.3);\n    }\n    \n    .attachment-badge:hover::after {\n        opacity: 1;\n    }\n    \n    /* Stacking when multiple attachments */\n    .attachment-indicators > .attachment-badge:nth-child(2) {\n        margin-left: -8px;\n    }\n    \n    .attachment-indicators > .attachment-badge:nth-child(3) {\n        margin-left: -8px;\n    }\n    \n    .attachment-indicators > .attachment-badge:nth-child(n+2) {\n        z-index: 14;\n    }\n    \n    .attachment-indicators > .attachment-badge:nth-child(n+3) {\n        z-index: 13;\n    }\n\n    .support-card {\n        border-color: var(--color-success);\n    }\n\n    .support-card:hover {\n        box-shadow: 0 4px 15px rgba(63, 185, 80, 0.4);\n    }\n\n    .upgrade-card {\n        border-color: var(--color-purple);\n    }\n\n    .upgrade-card:hover {\n        box-shadow: 0 4px 15px rgba(163, 113, 247, 0.4);\n    }\n\n    /* Exhausted = sideways, like the physical game. Only the card ART rotates\n       (same pattern as the identity card) — the absolute-positioned stats bar\n       and badges stay upright so HP/ATK/THW remain clearly readable. */\n    .board-card.exhausted .card-image,\n    .board-card.exhausted .card-fallback {\n        transform: rotate(90deg) scale(0.8);\n        transform-origin: center;\n        filter: brightness(0.7) saturate(0.8);\n    }\n\n    .board-card.exhausted:hover .card-image,\n    .board-card.exhausted:hover .card-fallback {\n        filter: brightness(0.85) saturate(0.9);\n    }\n\n    .board-card.face-down {\n        filter: brightness(0.45) saturate(0) contrast(0.9);\n        opacity: 0.7;\n    }\n\n    .board-card.face-down:hover {\n        filter: brightness(0.55) saturate(0) contrast(0.9);\n        opacity: 0.85;\n    }\n\n    .card-image {\n        width: 100%;\n        height: 100%;\n        object-fit: cover;\n        transition: transform 0.3s ease, filter 0.2s ease;\n    }\n\n    .card-fallback {\n        width: 100%;\n        height: 100%;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        background: var(--surface-input);\n        padding: 6px;\n        transition: transform 0.3s ease, filter 0.2s ease;\n    }\n\n    .card-fallback .card-name {\n        font-size: 0.65rem;\n        color: var(--text-primary);\n        text-align: center;\n        font-weight: bold;\n        word-break: break-word;\n    }\n\n    /* Scoped under .board-card: CardZoom, CardDisplay, and DeckViewerModal all\n       declare global .card-stats/.card-stat rules that otherwise bleed in here\n       (translucent background, 20px gaps, 35%-opacity text). Every property\n       they pollute is asserted explicitly. */\n    .board-card .card-stats {\n        position: absolute;\n        bottom: 0;\n        left: 0;\n        right: 0;\n        margin: 0;\n        border-radius: 0;\n        gap: 0;\n        background: rgba(0, 0, 0, 0.92);\n        border-top: 1px solid rgba(255, 255, 255, 0.18);\n        padding: 3px 4px;\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        font-size: 0.72rem;\n        font-weight: 700;\n        line-height: 1;\n        flex-wrap: wrap;\n        color: #fff;\n        text-shadow: 0 1px 2px rgba(0, 0, 0, 0.9);\n    }\n\n    .ally-status-effects {\n        /* Floating badge row pinned just above the stats bar. As an in-flow second\n           row inside the near-opaque bar it doubled the bar's height, covering a\n           third of the card art on any ally holding a status (Pip the Troll's\n           near-permanent Tough). */\n        position: absolute;\n        bottom: 100%;\n        left: 0;\n        right: 0;\n        margin: 0 0 2px 0;\n        display: flex;\n        justify-content: center;\n        align-items: center;\n        flex-wrap: wrap;\n        gap: 3px;\n        pointer-events: none;\n    }\n\n    .ally-counter-pill {\n        background: #f0883e;\n        color: white;\n        min-width: 14px;\n        height: 14px;\n        padding: 0 3px;\n        border-radius: 7px;\n        display: inline-flex;\n        align-items: center;\n        justify-content: center;\n        font-size: 0.6rem;\n        font-weight: bold;\n    }\n\n    .board-card .card-stat {\n        display: inline-flex;\n        align-items: center;\n        justify-content: center;\n        gap: 2px;\n        white-space: nowrap;\n        color: #fff;\n        font-size: 0.72rem;\n        /* Share the row and shrink rather than wrap — the three stats must\n           always render as one horizontal line (status chips wrap below). */\n        flex: 1 1 0;\n        min-width: 0;\n    }\n\n    /* Belt and braces for the line above: the bar itself must not wrap either, or a\n       wide HP value (\"12/12\") pushes thwart onto a second row over the art. */\n    .board-card.ally-card .card-stats {\n        flex-wrap: nowrap;\n        gap: 1px;\n    }\n\n    /* Color the icons for meaning; keep the numbers white for contrast on the dark bar */\n    .board-card .card-stat--hp .icon { color: var(--health-hero); }\n    .board-card .card-stat--attack .icon { color: var(--color-warning); }\n    .board-card .card-stat--thwart .icon { color: var(--threat); }\n\n    .uses-badge, .counter-badge {\n        position: absolute;\n        top: 3px;\n        right: 3px;\n        background: var(--color-info);\n        color: white;\n        min-width: 14px;\n        height: 14px;\n        padding: 0 3px;\n        border-radius: 7px;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        font-size: 0.6rem;\n        font-weight: bold;\n    }\n\n    .counters-badge {\n        position: absolute;\n        top: 3px;\n        left: 3px;\n        background: #f0883e;\n        color: white;\n        min-width: 14px;\n        height: 14px;\n        padding: 0 3px;\n        border-radius: 7px;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        font-size: 0.6rem;\n        font-weight: bold;\n    }\n\n    .empty-slot {\n        color: var(--border-prominent);\n        font-size: 0.7rem;\n        font-style: italic;\n        padding: 4px;\n    }\n\n    /* Deck Section */\n    .deck-section {\n        display: flex;\n        flex-direction: column;\n        gap: 4px;\n        align-items: center;\n        justify-content: center;\n    }\n\n    .deck-pile, .discard-pile, .invocation-deck-pile, .invocation-discard-pile {\n        width: 72px;\n        padding: 6px 6px;\n        border-radius: 6px;\n        text-align: center;\n        transition: all 0.3s ease;\n        position: relative;\n        cursor: pointer;\n    }\n\n    .deck-pile {\n        background: linear-gradient(180deg, var(--border-default), var(--surface-input));\n        border: 2px solid var(--border-prominent);\n        box-shadow: 0 2px 8px rgba(0, 0, 0, 0.3);\n    }\n\n    .deck-pile:hover {\n        transform: translateY(-2px);\n        border-color: var(--color-info);\n        box-shadow: 0 4px 12px rgba(88, 166, 255, 0.4);\n        background: linear-gradient(180deg, #3a424b, #262b33);\n    }\n\n    .discard-pile {\n        background: linear-gradient(180deg, rgba(139, 148, 158, 0.1), rgba(0, 0, 0, 0.3));\n        border: 2px dashed var(--border-prominent);\n        position: relative;\n    }\n\n    .discard-pile:hover {\n        transform: translateY(-2px);\n        border-color: var(--color-info);\n        border-style: solid;\n        box-shadow: 0 4px 12px rgba(88, 166, 255, 0.3);\n        background: linear-gradient(180deg, rgba(88, 166, 255, 0.15), rgba(0, 0, 0, 0.4));\n    }\n\n    /* Invocation Deck specific styling */\n    .invocation-deck-pile {\n        background: linear-gradient(180deg, #6b46c1, #4a148c);\n        border: 2px solid #9c27b0;\n        box-shadow: 0 2px 8px rgba(156, 39, 176, 0.3);\n    }\n\n    .invocation-deck-pile:hover {\n        transform: translateY(-2px);\n        border-color: #ce93d8;\n        box-shadow: 0 4px 12px rgba(206, 147, 216, 0.5);\n        background: linear-gradient(180deg, #7e57c2, #5e35b1);\n    }\n\n    .invocation-discard-pile {\n        background: linear-gradient(180deg, rgba(156, 39, 176, 0.1), rgba(0, 0, 0, 0.3));\n        border: 2px dashed #9c27b0;\n    }\n\n    .invocation-discard-pile:hover {\n        transform: translateY(-2px);\n        border-color: #ce93d8;\n        border-style: solid;\n        box-shadow: 0 4px 12px rgba(206, 147, 216, 0.3);\n        background: linear-gradient(180deg, rgba(156, 39, 176, 0.15), rgba(0, 0, 0, 0.4));\n    }\n\n    .deck-count, .discard-count, .invocation-count, .invocation-discard-count {\n        font-size: 1.3rem;\n        font-weight: bold;\n        color: var(--text-primary);\n        transition: color 0.3s ease;\n    }\n\n    .deck-pile:hover .deck-count,\n    .discard-pile:hover .discard-count {\n        color: var(--color-info);\n    }\n\n    .invocation-deck-pile:hover .invocation-count,\n    .invocation-discard-pile:hover .invocation-discard-count {\n        color: #ce93d8;\n    }\n\n    .deck-label, .discard-label, .invocation-label, .invocation-discard-label {\n        font-size: 0.6rem;\n        color: var(--text-secondary);\n        text-transform: uppercase;\n        letter-spacing: 0.5px;\n        transition: color 0.3s ease;\n    }\n\n    .deck-pile:hover .deck-label,\n    .discard-pile:hover .discard-label {\n        color: var(--text-primary);\n    }\n\n    .invocation-deck-pile:hover .invocation-label,\n    .invocation-discard-pile:hover .invocation-discard-label {\n        color: #e1bee7;\n    }\n    \n    /* Invocation card display */\n    /* Faceup top card of deck (Magik) */\n    .deck-topcard-display {\n        position: relative;\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n    }\n\n    .deck-topcard {\n        width: 90px !important;\n        height: 126px !important;\n        border: 2px solid #26a69a !important;\n        box-shadow: 0 2px 8px rgba(38, 166, 154, 0.4), 0 0 16px rgba(38, 166, 154, 0.2) !important;\n        position: relative;\n        cursor: pointer;\n        transition: all 0.3s ease;\n    }\n\n    .deck-topcard:hover {\n        transform: translateY(-4px) scale(1.05);\n        border-color: #4db6ac !important;\n        box-shadow: 0 4px 12px rgba(77, 182, 172, 0.6), 0 0 24px rgba(77, 182, 172, 0.4) !important;\n    }\n\n    .deck-topcard.can-use-ability {\n        border-color: #ffd54f !important;\n        box-shadow: 0 0 12px rgba(255, 213, 79, 0.7), 0 0 24px rgba(255, 213, 79, 0.4) !important;\n    }\n\n    .deck-topcard .card-image {\n        width: 100%;\n        height: 100%;\n        object-fit: cover;\n        border-radius: 6px;\n    }\n\n    .deck-topcard-label {\n        position: absolute;\n        bottom: 2px;\n        left: 0;\n        right: 0;\n        text-align: center;\n        font-size: 0.6rem;\n        color: #e0f2f1;\n        background: rgba(0, 0, 0, 0.55);\n        padding: 1px 0;\n    }\n\n    .invocation-card-display {\n        position: relative;\n        display: flex;\n        flex-direction: column;\n        gap: 8px;\n        align-items: center;\n    }\n    \n    .invocation-card {\n        width: 90px !important;\n        height: 126px !important;\n        border: 2px solid #9c27b0 !important;\n        box-shadow: 0 2px 8px rgba(156, 39, 176, 0.4), 0 0 20px rgba(156, 39, 176, 0.2) !important;\n        position: relative;\n        cursor: pointer;\n        transition: all 0.3s ease;\n    }\n    \n    .invocation-card:hover {\n        transform: translateY(-4px) scale(1.05);\n        border-color: #ce93d8 !important;\n        box-shadow: 0 4px 12px rgba(206, 147, 216, 0.6), 0 0 30px rgba(206, 147, 216, 0.4) !important;\n    }\n    \n    .invocation-card .card-image {\n        width: 100%;\n        height: 100%;\n        object-fit: cover;\n        border-radius: 6px;\n    }\n    \n    .invocation-fallback {\n        background: linear-gradient(135deg, #6b46c1 0%, #4a148c 100%);\n        color: white;\n        padding: 8px 4px;\n        text-align: center;\n        height: 100%;\n        display: flex;\n        flex-direction: column;\n        justify-content: center;\n        align-items: center;\n        border-radius: 6px;\n    }\n    \n    .invocation-fallback .card-type {\n        font-size: 0.65rem;\n        opacity: 0.8;\n        margin-top: 4px;\n    }\n    \n    .invocation-deck-count {\n        position: absolute;\n        top: -8px;\n        right: -8px;\n        background: linear-gradient(135deg, #9c27b0, #6b46c1);\n        color: white;\n        width: 24px;\n        height: 24px;\n        border-radius: 50%;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        font-size: 0.9rem;\n        font-weight: bold;\n        border: 2px solid #1c1f26;\n        box-shadow: 0 2px 4px rgba(0, 0, 0, 0.3);\n    }\n    \n    .invocation-discard-indicator {\n        background: linear-gradient(180deg, rgba(156, 39, 176, 0.2), rgba(0, 0, 0, 0.3));\n        border: 1px dashed #9c27b0;\n        border-radius: 4px;\n        padding: 4px 12px;\n        cursor: pointer;\n        transition: all 0.2s ease;\n        font-size: 0.75rem;\n        color: #ce93d8;\n    }\n    \n    .invocation-discard-indicator:hover {\n        background: linear-gradient(180deg, rgba(156, 39, 176, 0.3), rgba(0, 0, 0, 0.4));\n        border-style: solid;\n        transform: translateY(-1px);\n    }\n    \n    .invocation-discard-indicator .discard-count {\n        font-weight: bold;\n    }\n\n    /* Visual indicator when there are cards */\n    .discard-pile:has(.discard-count:not(:empty)) {\n        background: linear-gradient(180deg, rgba(220, 53, 69, 0.1), rgba(0, 0, 0, 0.3));\n        border-color: rgba(220, 53, 69, 0.5);\n    }\n\n    /* Targeting Highlights */\n    .board-card.targetable {\n        animation: pulse-highlight 1.5s ease-in-out infinite;\n        box-shadow: 0 0 15px rgba(58, 166, 255, 0.8);\n        border: 2px solid var(--color-info) !important;\n    }\n\n    .board-card.targeted {\n        animation: none;\n        box-shadow: 0 0 20px rgba(63, 185, 80, 0.9);\n        border: 2px solid var(--color-success) !important;\n        transform: scale(1.08);\n    }\n\n    @keyframes pulse-highlight {\n        0%, 100% {\n            box-shadow: 0 0 8px rgba(58, 166, 255, 0.4);\n        }\n        50% {\n            box-shadow: 0 0 20px rgba(58, 166, 255, 0.9);\n        }\n    }\n\n    /* Can Use Ability - yellow/gold glow for usable cards */\n    .board-card.can-use-ability {\n        animation: ability-glow 2s ease-in-out infinite;\n    }\n\n    @keyframes ability-glow {\n        0%, 100% {\n            box-shadow: 0 0 5px rgba(210, 153, 34, 0.4),\n                        0 0 10px rgba(210, 153, 34, 0.2);\n        }\n        50% {\n            box-shadow: 0 0 15px rgba(210, 153, 34, 0.6),\n                        0 0 25px rgba(210, 153, 34, 0.4),\n                        0 0 35px rgba(210, 153, 34, 0.2);\n        }\n    }\n\n    .board-card.can-use-ability:not(.exhausted) {\n        border-color: var(--aspect-justice) !important;\n    }\n\n    /* Attachment Visualization */\n    .attached-cards {\n        position: absolute;\n        bottom: -8px;\n        left: 50%;\n        transform: translateX(-50%);\n        display: flex;\n        gap: 2px;\n        z-index: 10;\n    }\n\n    .attachment-mini {\n        width: 24px;\n        height: 32px;\n        border-radius: 3px;\n        overflow: hidden;\n        border: 2px solid var(--color-success);\n        background: linear-gradient(135deg, #2d3a2d 0%, var(--surface-base) 100%);\n        box-shadow: 0 2px 6px rgba(0, 0, 0, 0.5);\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        cursor: pointer;\n        transition: transform 0.2s;\n    }\n\n    .attachment-mini:hover {\n        transform: scale(1.3) translateY(-4px);\n        z-index: 15;\n    }\n\n    .attachment-mini img {\n        width: 100%;\n        height: 100%;\n        object-fit: cover;\n    }\n\n    .attachment-mini span {\n        color: var(--color-success);\n        font-weight: bold;\n        font-size: 0.7rem;\n    }\n\n    /* Identity Attachments */\n    .identity-attachments {\n        position: absolute;\n        top: 4px;\n        right: 4px;\n        display: flex;\n        flex-direction: column;\n        gap: 2px;\n    }\n\n    .attachment-badge {\n        width: 28px;\n        height: 28px;\n        border-radius: 50%;\n        background: linear-gradient(135deg, var(--color-success) 0%, #2d3a2d 100%);\n        border: 2px solid var(--color-success);\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        color: white;\n        font-weight: bold;\n        font-size: 0.8rem;\n        box-shadow: 0 2px 6px rgba(63, 185, 80, 0.5);\n        cursor: pointer;\n        transition: transform 0.2s;\n    }\n\n    .attachment-badge:hover {\n        transform: scale(1.2);\n    }\n\n    /* Identity card targeting */\n    .identity-card.targetable {\n        animation: pulse-identity 1.5s ease-in-out infinite;\n        box-shadow: 0 0 20px rgba(58, 166, 255, 0.8) !important;\n        border-color: var(--color-info) !important;\n    }\n\n    .identity-card.targeted {\n        animation: none;\n        box-shadow: 0 0 25px rgba(63, 185, 80, 0.9) !important;\n        border-color: var(--color-success) !important;\n        transform: scale(1.05);\n    }\n\n    @keyframes pulse-identity {\n        0%, 100% {\n            box-shadow: 0 0 10px rgba(58, 166, 255, 0.4);\n        }\n        50% {\n            box-shadow: 0 0 25px rgba(58, 166, 255, 0.9);\n        }\n    }\n\n    /* Attached cards stack (for Quiver arrows, Sky Cycle on allies, etc.) */\n    .attached-cards-stack {\n        display: flex;\n        flex-direction: row;\n        gap: 2px;\n        margin-left: -10px;\n        align-items: flex-start;\n    }\n\n    .attached-mini-card {\n        width: 35px;\n        height: 50px;\n        border-radius: 3px;\n        overflow: hidden;\n        box-shadow: 0 1px 3px rgba(0, 0, 0, 0.5);\n        cursor: pointer;\n        transition: transform 0.2s;\n        border: 1px solid rgba(255, 215, 0, 0.5);\n        flex-shrink: 0;\n    }\n\n    .attached-mini-card:hover {\n        transform: scale(1.5);\n        z-index: 100;\n    }\n\n    .attached-mini-card .mini-card-image {\n        width: 100%;\n        height: 100%;\n        object-fit: cover;\n    }\n\n    .attached-mini-card .mini-card-fallback {\n        width: 100%;\n        height: 100%;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        background: linear-gradient(135deg, #2a2a4a, #1a1a2e);\n        color: var(--marvel-gold);\n        font-size: 8px;\n        font-weight: bold;\n    }\n\n    .attached-mini-card.can-use-ability {\n        border-color: var(--aspect-justice);\n        box-shadow: 0 0 8px rgba(210, 153, 34, 0.6);\n    }\n\n    /* Exhausted attachments (e.g. Sky Cycle after readying its ally) rotate and\n       dim like full-size board cards so their state is readable at a glance. */\n    .attached-mini-card.exhausted {\n        transform: rotate(90deg);\n        filter: brightness(0.7) saturate(0.8);\n    }\n\n    .attached-mini-card.exhausted:hover {\n        transform: rotate(90deg) scale(1.5);\n        filter: brightness(0.85) saturate(0.9);\n    }\n</style>");
	}

	private IEnumerable<CardDto> Ordered(string zone, List<CardDto>? cards)
	{
		if (cards == null || cards.Count < 2)
		{
			return cards ?? new List<CardDto>();
		}
		if (!zoneOrder.TryGetValue(zone, out List<Guid> order))
		{
			return cards;
		}
		return cards.OrderBy((CardDto c) =>
		{
			int num = order.IndexOf(c.UniqueId);
			return (num >= 0) ? num : int.MaxValue;
		}).ToList();
	}

	private void StartZoneDrag(string zone, Guid id)
	{
		ClearHover();
		draggingZone = zone;
		draggingCardId = id;
	}

	private void OnDragOverNoop(DragEventArgs _)
	{
	}

	private void DropOnZoneCard(string zone, List<CardDto> cards, Guid targetId)
	{
		if (draggingCardId == Guid.Empty || draggingZone != zone || targetId == draggingCardId)
		{
			draggingCardId = Guid.Empty;
			draggingZone = null;
			return;
		}
		List<Guid> list = (from c in Ordered(zone, cards)
			select c.UniqueId).ToList();
		list.Remove(draggingCardId);
		int num = list.IndexOf(targetId);
		list.Insert((num < 0) ? list.Count : num, draggingCardId);
		zoneOrder[zone] = list;
		draggingCardId = Guid.Empty;
		draggingZone = null;
		StateHasChanged();
	}

	private string GetHealthFillClass()
	{
		if (HealthPercentage < 30.0)
		{
			return "critical";
		}
		if (HealthPercentage < 60.0)
		{
			return "warning";
		}
		return "";
	}

	private int GetUsesCount(CardDto card)
	{
		return card.Tokens.FirstOrDefault((TokenDto t) => t.Type == "Uses")?.Count ?? 0;
	}

	private int GetCountersCount(CardDto card)
	{
		if (!(card.Name == "Blackout") && !(card.Name == "Tic-Tac-Toe"))
		{
			return card.Tokens.Where((TokenDto t) => t.Type != "Uses").Sum((TokenDto t) => t.Count);
		}
		return 0;
	}

	private async Task HoverCard(CardDto card, MouseEventArgs e)
	{
		if (OnCardHover.HasDelegate)
		{
			await OnCardHover.InvokeAsync((card, e.ClientX, e.ClientY));
		}
	}

	private async Task HoverIdentity(MouseEventArgs e)
	{
		if (OnCardHover.HasDelegate)
		{
			CardDto item = new CardDto
			{
				Name = (Player.IsHeroForm ? Player.HeroName : Player.PlayerName),
				ImageUrl = (Player.IsHeroForm ? Player.HeroImageUrl : Player.AlterEgoImageUrl),
				Type = (Player.IsHeroForm ? "Hero" : "Alter-Ego"),
				HasThirdSide = Player.IdentityHasThirdForm
			};
			await OnCardHover.InvokeAsync((item, e.ClientX, e.ClientY));
		}
	}

	private async Task ClearHover()
	{
		if (OnCardHover.HasDelegate)
		{
			await OnCardHover.InvokeAsync((null, 0.0, 0.0));
		}
	}

	private bool IsTargetable(string? cardId)
	{
		if (!string.IsNullOrEmpty(cardId))
		{
			return TargetableIds?.Contains(cardId) ?? false;
		}
		return false;
	}

	private bool IsTargeted(string? cardId)
	{
		if (!string.IsNullOrEmpty(cardId))
		{
			return SelectedTargetId == cardId;
		}
		return false;
	}

	private bool IsIdentityTargetable()
	{
		return TargetableIds?.Contains("identity") ?? false;
	}

	private bool IsIdentityTargeted()
	{
		return SelectedTargetId == "identity";
	}

	private async Task ClickCard(CardDto card, MouseEventArgs e)
	{
		if (OnCardClick.HasDelegate)
		{
			List<AvailableActionDto> actionsForCard = GetActionsForCard(card);
			await OnCardClick.InvokeAsync((card, e.ClientX, e.ClientY, actionsForCard));
		}
	}

	private async Task ClickIdentity(MouseEventArgs e)
	{
		if (OnCardClick.HasDelegate)
		{
			CardDto item = new CardDto
			{
				CardId = (Player.IdentityCardId ?? string.Empty),
				Name = (Player.IsHeroForm ? Player.HeroName : Player.PlayerName),
				ImageUrl = (Player.IsHeroForm ? Player.HeroImageUrl : Player.AlterEgoImageUrl),
				Type = (Player.IsHeroForm ? "Hero" : "Alter-Ego"),
				HasThirdSide = Player.IdentityHasThirdForm
			};
			List<AvailableActionDto> identityActions = GetIdentityActions();
			await OnCardClick.InvokeAsync((item, e.ClientX, e.ClientY, identityActions));
		}
	}

	private List<AvailableActionDto> GetActionsForCard(CardDto card)
	{
		return AvailableActions.Where((AvailableActionDto a) => a.SourceCardId == card.CardId || a.SourceCardId == card.UniqueId.ToString()).ToList();
	}

	private bool HasActionsForCard(CardDto card)
	{
		return AvailableActions.Any((AvailableActionDto a) => a.SourceCardId == card.CardId || a.SourceCardId == card.UniqueId.ToString());
	}

	private List<AvailableActionDto> GetIdentityActions()
	{
		List<AvailableActionDto> list = new List<AvailableActionDto>();
		List<AvailableActionDto> collection = AvailableActions.Where((AvailableActionDto a) =>
		{
			if (!(a.ActionType == "Attack") && !(a.ActionType == "Thwart") && !(a.ActionType == "Defend") && !(a.ActionType == "Recover") && !(a.ActionType == "ChangeForm") && !(a.SourceCardId == Player.IdentityCardId))
			{
				if (a.ActionType == "UseAbility")
				{
					string sourceCardId = a.SourceCardId;
					if (sourceCardId != null)
					{
						return VictoryDisplayIds?.Contains(sourceCardId) ?? false;
					}
				}
				return false;
			}
			return true;
		}).ToList();
		list.AddRange(collection);
		return list;
	}

	private List<AvailableActionDto> GetTopCardActions()
	{
		return AvailableActions.Where((AvailableActionDto a) => a.ActionType == "UseAbility" && a.SourceCardId == Player.IdentityCardId).ToList();
	}

	private async Task ClickTopCard(CardDto card, MouseEventArgs e)
	{
		if (OnCardClick.HasDelegate)
		{
			await OnCardClick.InvokeAsync((card, e.ClientX, e.ClientY, GetTopCardActions()));
		}
	}

	private CardDto? GetTopInvocationCard()
	{
		return Player.InvocationDeck?.FirstOrDefault();
	}

	private async Task HoverInvocationTop(MouseEventArgs e)
	{
		CardDto topInvocationCard = GetTopInvocationCard();
		if (topInvocationCard != null && OnCardHover.HasDelegate)
		{
			await OnCardHover.InvokeAsync((topInvocationCard, e.ClientX, e.ClientY));
		}
	}

	private async Task ClickInvocationCard(CardDto card, MouseEventArgs e)
	{
		if (OnDeckClick.HasDelegate)
		{
			await OnDeckClick.InvokeAsync("invocation");
		}
	}

	private string GetTokenClass(string tokenType)
	{
		return tokenType?.ToLower() switch
		{
			"poison" => "token-poison",
			"damage" => "token-damage",
			"threat" => "token-threat",
			_ => "token-default",
		};
	}

	private string GetTokenIconName(string tokenType)
	{
		return tokenType?.ToLower() switch
		{
			"poison" => "skull",
			"damage" => "zap-off",
			"threat" => "alert-triangle",
			_ => "more-horizontal",
		};
	}
}
