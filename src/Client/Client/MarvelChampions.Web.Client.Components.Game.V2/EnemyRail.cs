using System;
using System.Collections.Generic;
using System.Linq;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class EnemyRail : ComponentBase
{
	[Parameter]
	public List<MinionStateDto> Minions { get; set; } = new List<MinionStateDto>();

	[CascadingParameter(Name = "TextBlanked")]
	public HashSet<Guid>? TextBlanked { get; set; }

	[Parameter]
	public List<VillainStateDto> Villains { get; set; } = new List<VillainStateDto>();

	[Parameter]
	public BoardTargeting Targeting { get; set; } = BoardTargeting.None;

	[Parameter]
	public string? Class { get; set; }

	[Parameter]
	public Guid? ActingId { get; set; }

	[Parameter]
	public EventCallback<CardDto> OnUseAbility { get; set; }

	[Parameter]
	public RenderFragment? ChildContent { get; set; }

	[Parameter]
	public List<PlayerStateDto> Players { get; set; } = new List<PlayerStateDto>();

	[Parameter]
	public string? MyPlayerId { get; set; }

	private IEnumerable<MinionStateDto> Ordered
	{
		get
		{
			IEnumerable<MinionStateDto> enumerable = (from m in Minions
				group m by m.Name).SelectMany((IGrouping<string, MinionStateDto> g) => g);
			if (Players.Count >= 2)
			{
				return from m in enumerable
					orderby (!Mine(m)) ? 1 : 0, Seat(m)?.PlayerNumber ?? int.MaxValue
					select m;
			}
			return enumerable;
		}
	}

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "row2 " + Class);
		__builder.OpenElement(2, "div");
		__builder.AddAttribute(3, "class", "enemies");
		__builder.AddMarkupContent(4, "<span class=\"enemies__label t-label\">Engaged</span>");
		if (Minions.Count == 0 && Villains.Count == 0)
		{
			__builder.AddMarkupContent(5, "<span class=\"enemies__empty t-small\">No enemies engaged</span>");
		}
		foreach (VillainStateDto v in Villains)
		{
			string[] vids = new string[2]
			{
				v.VillainId,
				v.UniqueId.ToString()
			};
			bool vtargetable = Targeting.IsTargetable(vids);
			bool flag = Targeting.IsChosen(vids);
			__builder.OpenElement(6, "div");
			__builder.AddAttribute(7, "data-uid", v.UniqueId);
			__builder.AddAttribute(8, "class", "enemy enemy--villain " + (flag ? "is-target" : "") + " " + (IsActing(v.UniqueId) ? "is-acting" : ""));
			__builder.SetKey(v.UniqueId);
			int? activationOrder = v.ActivationOrder;
			if (activationOrder.HasValue)
			{
				int valueOrDefault = activationOrder.GetValueOrDefault();
				if (valueOrDefault > 1)
				{
					__builder.OpenElement(9, "div");
					__builder.AddAttribute(10, "class", "enemy__turn " + ((valueOrDefault == 2) ? "is-next" : ""));
					__builder.AddAttribute(11, "title", TurnTitle(valueOrDefault));
					__builder.AddContent(12, TurnLabel(valueOrDefault));
					__builder.CloseElement();
				}
			}
			__builder.OpenComponent<Card>(13);
			__builder.AddComponentParameter(14, "Art", RuntimeHelpers.TypeCheck(v.ImageUrl));
			__builder.AddComponentParameter(15, "Name", RuntimeHelpers.TypeCheck(v.Name));
			__builder.AddComponentParameter(16, "Size", "board");
			__builder.AddComponentParameter(17, "AriaLabel", RuntimeHelpers.TypeCheck(VillainLabel(v)));
			__builder.AddComponentParameter(18, "Targetable", RuntimeHelpers.TypeCheck(vtargetable));
			__builder.AddComponentParameter(19, "Targeted", RuntimeHelpers.TypeCheck(flag));
			__builder.AddComponentParameter(20, "Confused", RuntimeHelpers.TypeCheck(v.Confused));
			__builder.AddComponentParameter(21, "Stunned", RuntimeHelpers.TypeCheck(v.Stunned));
			__builder.AddComponentParameter(22, "Tough", RuntimeHelpers.TypeCheck(v.Tough));
			__builder.AddComponentParameter(23, "Menu", RuntimeHelpers.TypeCheck(!vtargetable));
			__builder.AddComponentParameter(24, "MenuFill", (Action<CardMenuRequest>)((CardMenuRequest r) =>
			{
				r.Subtitle = "Villain, " + VillainStageSpoken(v);
				r.Scheme = v.Scheme;
				r.Attack = v.Attack;
				r.Health = v.Health;
				r.MaxHealth = v.MaxHealth;
			}));
			__builder.AddComponentParameter(25, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, vtargetable ? EventCallback.Factory.Create(this, () => Targeting.Pick(vids)) : default(EventCallback))));
			__builder.AddAttribute(26, "Markers", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				if (v.StunnedCount > 0)
				{
					renderTreeBuilder.OpenComponent<StatusMarker>(27);
					renderTreeBuilder.AddComponentParameter(28, "Named", RuntimeHelpers.TypeCheck(value: true));
					renderTreeBuilder.AddComponentParameter(29, "Type", "stunned");
					renderTreeBuilder.AddComponentParameter(30, "Count", RuntimeHelpers.TypeCheck(v.StunnedCount));
					renderTreeBuilder.AddComponentParameter(31, "Active", RuntimeHelpers.TypeCheck(v.Stunned));
					renderTreeBuilder.CloseComponent();
				}
				if (v.ConfusedCount > 0)
				{
					renderTreeBuilder.OpenComponent<StatusMarker>(32);
					renderTreeBuilder.AddComponentParameter(33, "Named", RuntimeHelpers.TypeCheck(value: true));
					renderTreeBuilder.AddComponentParameter(34, "Type", "confused");
					renderTreeBuilder.AddComponentParameter(35, "Count", RuntimeHelpers.TypeCheck(v.ConfusedCount));
					renderTreeBuilder.AddComponentParameter(36, "Active", RuntimeHelpers.TypeCheck(v.Confused));
					renderTreeBuilder.CloseComponent();
				}
				if (v.Tough)
				{
					renderTreeBuilder.OpenComponent<StatusMarker>(37);
					renderTreeBuilder.AddComponentParameter(38, "Named", RuntimeHelpers.TypeCheck(value: true));
					renderTreeBuilder.AddComponentParameter(39, "Type", "tough");
					renderTreeBuilder.AddComponentParameter(40, "Count", RuntimeHelpers.TypeCheck(Math.Max(1, v.ToughCount)));
					renderTreeBuilder.CloseComponent();
				}
				if (v.Weakened)
				{
					renderTreeBuilder.OpenComponent<StatusMarker>(41);
					renderTreeBuilder.AddComponentParameter(42, "Named", RuntimeHelpers.TypeCheck(value: true));
					renderTreeBuilder.AddComponentParameter(43, "Type", "weakened");
					renderTreeBuilder.CloseComponent();
				}
				if (v.Empowered)
				{
					renderTreeBuilder.OpenComponent<StatusMarker>(44);
					renderTreeBuilder.AddComponentParameter(45, "Named", RuntimeHelpers.TypeCheck(value: true));
					renderTreeBuilder.AddComponentParameter(46, "Type", "empowered");
					renderTreeBuilder.CloseComponent();
				}
				if (v.Cloaked)
				{
					renderTreeBuilder.OpenComponent<StatusMarker>(47);
					renderTreeBuilder.AddComponentParameter(48, "Named", RuntimeHelpers.TypeCheck(value: true));
					renderTreeBuilder.AddComponentParameter(49, "Type", "cloaked");
					renderTreeBuilder.AddComponentParameter(50, "Count", RuntimeHelpers.TypeCheck(Math.Max(1, v.CloakedCount)));
					renderTreeBuilder.CloseComponent();
				}
				if (v.Dazed)
				{
					renderTreeBuilder.OpenComponent<StatusMarker>(51);
					renderTreeBuilder.AddComponentParameter(52, "Named", RuntimeHelpers.TypeCheck(value: true));
					renderTreeBuilder.AddComponentParameter(53, "Type", "dazed");
					renderTreeBuilder.CloseComponent();
				}
				if (v.Retaliate > 0)
				{
					renderTreeBuilder.OpenComponent<StatusMarker>(54);
					renderTreeBuilder.AddComponentParameter(55, "Named", RuntimeHelpers.TypeCheck(value: true));
					renderTreeBuilder.AddComponentParameter(56, "Type", "retaliate");
					renderTreeBuilder.AddComponentParameter(57, "Count", RuntimeHelpers.TypeCheck(v.Retaliate));
					renderTreeBuilder.CloseComponent();
				}
			}));
			__builder.AddAttribute(58, "Badge", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.OpenElement(59, "span");
				renderTreeBuilder.AddAttribute(60, "class", "enemy__hp float-host " + ((v.Health < v.MaxHealth) ? "is-hurt" : ""));
				renderTreeBuilder.AddContent(61, VillainHp(v, v.Health));
				renderTreeBuilder.OpenComponent<FloatNum>(62);
				renderTreeBuilder.AddComponentParameter(63, "Id", RuntimeHelpers.TypeCheck(v.UniqueId.ToString()));
				renderTreeBuilder.CloseComponent();
				renderTreeBuilder.CloseElement();
				if (v.BoostCardCount > 0)
				{
					renderTreeBuilder.OpenComponent<Token>(64);
					renderTreeBuilder.AddComponentParameter(65, "Icon", "boost");
					renderTreeBuilder.AddComponentParameter(66, "Count", RuntimeHelpers.TypeCheck(v.BoostCardCount));
					renderTreeBuilder.AddComponentParameter(67, "Variant", "boost");
					renderTreeBuilder.AddComponentParameter(68, "Label", "boost");
					renderTreeBuilder.AddComponentParameter(69, "ShowLabel", RuntimeHelpers.TypeCheck(value: true));
					renderTreeBuilder.AddComponentParameter(70, "Tooltip", RuntimeHelpers.TypeCheck(FacedownBoost.Tip(v.BoostCardCount)));
					renderTreeBuilder.CloseComponent();
				}
				foreach (TokenDto item in (v.Tokens ?? new List<TokenDto>()).Where((TokenDto t) => t.Count > 0))
				{
					renderTreeBuilder.OpenComponent<Token>(71);
					renderTreeBuilder.AddComponentParameter(72, "Icon", "boost");
					renderTreeBuilder.AddComponentParameter(73, "Count", RuntimeHelpers.TypeCheck(item.Count));
					renderTreeBuilder.AddComponentParameter(74, "Tooltip", RuntimeHelpers.TypeCheck($"{item.Count} {item.Type} counter{((item.Count == 1) ? "" : "s")}"));
					renderTreeBuilder.CloseComponent();
				}
				if (vtargetable)
				{
					int? num = Targeting.Resulting(v.Health, v.Tough);
					if (num.HasValue)
					{
						int valueOrDefault2 = num.GetValueOrDefault();
						renderTreeBuilder.OpenElement(75, "span");
						renderTreeBuilder.AddAttribute(76, "class", "consequence");
						renderTreeBuilder.AddContent(77, "→ ");
						renderTreeBuilder.AddContent(78, valueOrDefault2);
						renderTreeBuilder.AddContent(79, Targeting.AbsorbedByTough(v.Tough) ? " (tough)" : "");
						renderTreeBuilder.CloseElement();
					}
				}
			}));
			__builder.AddAttribute(80, "Foot", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.OpenElement(81, "div");
				renderTreeBuilder.AddAttribute(82, "class", "statbar");
				renderTreeBuilder.OpenElement(83, "div");
				renderTreeBuilder.AddAttribute(84, "class", "st st--sch");
				renderTreeBuilder.AddContent(85, v.Scheme);
				renderTreeBuilder.AddMarkupContent(86, "<small>SCH</small>");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(87, "\n                            ");
				renderTreeBuilder.OpenElement(88, "div");
				renderTreeBuilder.AddAttribute(89, "class", "st st--atk");
				renderTreeBuilder.AddContent(90, v.Attack);
				renderTreeBuilder.AddMarkupContent(91, "<small>ATK</small>");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(92, "\n                            ");
				renderTreeBuilder.OpenElement(93, "div");
				renderTreeBuilder.AddAttribute(94, "class", "st st--hp");
				renderTreeBuilder.AddContent(95, VillainHp(v, v.MaxHealth));
				renderTreeBuilder.AddMarkupContent(96, "<small>HP</small>");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
			}));
			__builder.CloseComponent();
			__builder.AddMarkupContent(97, "\n                ");
			__builder.OpenComponent<Attached>(98);
			__builder.AddComponentParameter(99, "Cards", RuntimeHelpers.TypeCheck(v.Attachments));
			__builder.AddComponentParameter(100, "Targeting", RuntimeHelpers.TypeCheck(Targeting));
			__builder.AddComponentParameter(101, "OnUseAbility", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnUseAbility)));
			__builder.AddComponentParameter(102, "OnHostPick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, vtargetable ? EventCallback.Factory.Create(this, () => Targeting.Pick(vids)) : default(EventCallback))));
			__builder.CloseComponent();
			__builder.AddMarkupContent(103, "\n                ");
			__builder.OpenElement(104, "div");
			__builder.AddAttribute(105, "class", "enemy__name");
			__builder.AddAttribute(106, "translate", "no");
			__builder.AddContent(107, v.Name);
			__builder.CloseElement();
			__builder.AddMarkupContent(108, "\n                ");
			__builder.OpenElement(109, "div");
			__builder.AddAttribute(110, "class", "enemy__trait");
			__builder.AddMarkupContent(111, "Villain · ");
			__builder.AddContent(112, v.StageLabel ?? $"Stage {v.Stage}");
			__builder.AddContent(113, (v.IsActiveVillain && !v.ActivationOrder.HasValue) ? " · Active" : "");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		foreach (MinionStateDto m in Ordered)
		{
			string[] ids = new string[2]
			{
				m.UniqueId.ToString(),
				m.MinionId
			};
			bool flag2 = Targeting.IsTargetable(ids);
			bool flag3 = Targeting.IsChosen(ids);
			string text = (string.IsNullOrEmpty(m.ZoneLabel) ? null : m.ZoneLabel);
			__builder.OpenElement(114, "div");
			__builder.AddAttribute(115, "data-uid", m.UniqueId);
			__builder.AddAttribute(116, "class", "enemy " + (flag3 ? "is-target" : "") + " " + (IsActing(m.UniqueId) ? "is-acting" : "") + " " + (Mine(m) ? "" : "enemy--theirs") + " " + ((text != null) ? "enemy--held" : ""));
			__builder.SetKey(m.UniqueId);
			if (text != null)
			{
				__builder.OpenElement(117, "div");
				__builder.AddAttribute(118, "class", "enemy__held");
				__builder.AddAttribute(119, "title", "On " + text + ": in play and can be targeted, but not engaged with anyone");
				__builder.AddContent(120, text);
				__builder.AddMarkupContent(121, " · not engaged");
				__builder.CloseElement();
			}
			__builder.OpenComponent<Card>(122);
			__builder.AddComponentParameter(123, "Art", RuntimeHelpers.TypeCheck(m.ImageUrl));
			__builder.AddComponentParameter(124, "Name", RuntimeHelpers.TypeCheck(m.Name));
			__builder.AddComponentParameter(125, "Size", "board");
			__builder.AddComponentParameter(126, "Class", RuntimeHelpers.TypeCheck(string.IsNullOrEmpty(m.ImageUrl) ? "is-facedown" : null));
			__builder.AddComponentParameter(127, "AriaLabel", RuntimeHelpers.TypeCheck(Label(m)));
			__builder.AddComponentParameter(128, "Targetable", RuntimeHelpers.TypeCheck(flag2));
			__builder.AddComponentParameter(129, "Targeted", RuntimeHelpers.TypeCheck(flag3));
			__builder.AddComponentParameter(130, "Confused", RuntimeHelpers.TypeCheck(m.Confused));
			__builder.AddComponentParameter(131, "Stunned", RuntimeHelpers.TypeCheck(m.Stunned));
			__builder.AddComponentParameter(132, "Tough", RuntimeHelpers.TypeCheck(m.Tough));
			__builder.AddComponentParameter(133, "Menu", RuntimeHelpers.TypeCheck(!flag2));
			__builder.AddComponentParameter(134, "MenuFill", (Action<CardMenuRequest>)((CardMenuRequest r) =>
			{
				r.Subtitle = "Minion";
				r.Scheme = m.Scheme;
				r.Attack = m.Attack;
				r.Health = m.Health;
				r.MaxHealth = m.MaxHealth;
			}));
			__builder.AddComponentParameter(135, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, flag2 ? EventCallback.Factory.Create(this, () => Targeting.Pick(ids)) : default(EventCallback))));
			__builder.AddAttribute(136, "Markers", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				if (m.StunnedCount > 0)
				{
					renderTreeBuilder.OpenComponent<StatusMarker>(137);
					renderTreeBuilder.AddComponentParameter(138, "Named", RuntimeHelpers.TypeCheck(value: true));
					renderTreeBuilder.AddComponentParameter(139, "Type", "stunned");
					renderTreeBuilder.AddComponentParameter(140, "Count", RuntimeHelpers.TypeCheck(m.StunnedCount));
					renderTreeBuilder.AddComponentParameter(141, "Active", RuntimeHelpers.TypeCheck(m.Stunned));
					renderTreeBuilder.CloseComponent();
				}
				if (m.ConfusedCount > 0)
				{
					renderTreeBuilder.OpenComponent<StatusMarker>(142);
					renderTreeBuilder.AddComponentParameter(143, "Named", RuntimeHelpers.TypeCheck(value: true));
					renderTreeBuilder.AddComponentParameter(144, "Type", "confused");
					renderTreeBuilder.AddComponentParameter(145, "Count", RuntimeHelpers.TypeCheck(m.ConfusedCount));
					renderTreeBuilder.AddComponentParameter(146, "Active", RuntimeHelpers.TypeCheck(m.Confused));
					renderTreeBuilder.CloseComponent();
				}
				if (m.Tough)
				{
					renderTreeBuilder.OpenComponent<StatusMarker>(147);
					renderTreeBuilder.AddComponentParameter(148, "Named", RuntimeHelpers.TypeCheck(value: true));
					renderTreeBuilder.AddComponentParameter(149, "Type", "tough");
					renderTreeBuilder.AddComponentParameter(150, "Count", RuntimeHelpers.TypeCheck(Math.Max(1, m.ToughCount)));
					renderTreeBuilder.CloseComponent();
				}
				if (m.Weakened)
				{
					renderTreeBuilder.OpenComponent<StatusMarker>(151);
					renderTreeBuilder.AddComponentParameter(152, "Named", RuntimeHelpers.TypeCheck(value: true));
					renderTreeBuilder.AddComponentParameter(153, "Type", "weakened");
					renderTreeBuilder.CloseComponent();
				}
				if (m.Empowered)
				{
					renderTreeBuilder.OpenComponent<StatusMarker>(154);
					renderTreeBuilder.AddComponentParameter(155, "Named", RuntimeHelpers.TypeCheck(value: true));
					renderTreeBuilder.AddComponentParameter(156, "Type", "empowered");
					renderTreeBuilder.CloseComponent();
				}
				if (m.Cloaked)
				{
					renderTreeBuilder.OpenComponent<StatusMarker>(157);
					renderTreeBuilder.AddComponentParameter(158, "Named", RuntimeHelpers.TypeCheck(value: true));
					renderTreeBuilder.AddComponentParameter(159, "Type", "cloaked");
					renderTreeBuilder.CloseComponent();
				}
				if (m.Dazed)
				{
					renderTreeBuilder.OpenComponent<StatusMarker>(160);
					renderTreeBuilder.AddComponentParameter(161, "Named", RuntimeHelpers.TypeCheck(value: true));
					renderTreeBuilder.AddComponentParameter(162, "Type", "dazed");
					renderTreeBuilder.CloseComponent();
				}
				if (m.Retaliate > 0)
				{
					renderTreeBuilder.OpenComponent<StatusMarker>(163);
					renderTreeBuilder.AddComponentParameter(164, "Named", RuntimeHelpers.TypeCheck(value: true));
					renderTreeBuilder.AddComponentParameter(165, "Type", "retaliate");
					renderTreeBuilder.AddComponentParameter(166, "Count", RuntimeHelpers.TypeCheck(m.Retaliate));
					renderTreeBuilder.CloseComponent();
				}
				foreach (string item2 in Guards(m))
				{
					_ = item2;
					renderTreeBuilder.OpenComponent<StatusMarker>(167);
					renderTreeBuilder.AddComponentParameter(168, "Type", "guard");
					renderTreeBuilder.CloseComponent();
				}
			}));
			__builder.AddAttribute(169, "Badge", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.OpenElement(170, "span");
				renderTreeBuilder.AddAttribute(171, "class", "enemy__hp float-host " + ((m.Health < m.MaxHealth) ? "is-hurt" : ""));
				renderTreeBuilder.AddContent(172, HitPoints(m.Health));
				renderTreeBuilder.OpenComponent<FloatNum>(173);
				renderTreeBuilder.AddComponentParameter(174, "Id", RuntimeHelpers.TypeCheck(m.UniqueId.ToString()));
				renderTreeBuilder.CloseComponent();
				renderTreeBuilder.CloseElement();
				HashSet<Guid>? textBlanked = TextBlanked;
				if (textBlanked != null && textBlanked.Contains(m.UniqueId))
				{
					renderTreeBuilder.AddMarkupContent(175, "<span class=\"kw kw--blank\" title=\"This card's text box is blank: its abilities don't work until the effect ends\">Blank</span>");
				}
				if (m.BoostCardCount > 0)
				{
					renderTreeBuilder.OpenComponent<Token>(176);
					renderTreeBuilder.AddComponentParameter(177, "Icon", "boost");
					renderTreeBuilder.AddComponentParameter(178, "Count", RuntimeHelpers.TypeCheck(m.BoostCardCount));
					renderTreeBuilder.AddComponentParameter(179, "Variant", "boost");
					renderTreeBuilder.AddComponentParameter(180, "Label", "boost");
					renderTreeBuilder.AddComponentParameter(181, "ShowLabel", RuntimeHelpers.TypeCheck(value: true));
					renderTreeBuilder.AddComponentParameter(182, "Tooltip", RuntimeHelpers.TypeCheck(FacedownBoost.Tip(m.BoostCardCount)));
					renderTreeBuilder.CloseComponent();
				}
				if (m.AccelerationTokens > 0)
				{
					renderTreeBuilder.OpenComponent<Token>(183);
					renderTreeBuilder.AddComponentParameter(184, "Icon", "acceleration");
					renderTreeBuilder.AddComponentParameter(185, "Count", RuntimeHelpers.TypeCheck(m.AccelerationTokens));
					renderTreeBuilder.AddComponentParameter(186, "Variant", "accel");
					renderTreeBuilder.AddComponentParameter(187, "Tooltip", RuntimeHelpers.TypeCheck($"{m.AccelerationTokens} acceleration token{((m.AccelerationTokens == 1) ? "" : "s")}"));
					renderTreeBuilder.CloseComponent();
				}
				foreach (TokenDto item3 in (m.Tokens ?? new List<TokenDto>()).Where((TokenDto t) => t.Count > 0))
				{
					renderTreeBuilder.OpenComponent<Token>(188);
					renderTreeBuilder.AddComponentParameter(189, "Icon", "boost");
					renderTreeBuilder.AddComponentParameter(190, "Count", RuntimeHelpers.TypeCheck(item3.Count));
					renderTreeBuilder.AddComponentParameter(191, "Tooltip", RuntimeHelpers.TypeCheck($"{item3.Count} {item3.Type} counter{((item3.Count == 1) ? "" : "s")}"));
					renderTreeBuilder.CloseComponent();
				}
				if (m.MaxHealth != int.MaxValue && Targeting.IsTargetable(ids))
				{
					int? num = Targeting.Resulting(m.Health, m.Tough);
					if (num.HasValue)
					{
						int valueOrDefault2 = num.GetValueOrDefault();
						renderTreeBuilder.OpenElement(192, "span");
						renderTreeBuilder.AddAttribute(193, "class", "consequence");
						renderTreeBuilder.AddContent(194, "→ ");
						renderTreeBuilder.AddContent(195, valueOrDefault2);
						renderTreeBuilder.AddContent(196, Targeting.AbsorbedByTough(m.Tough) ? " (tough)" : "");
						renderTreeBuilder.CloseElement();
					}
				}
			}));
			__builder.AddAttribute(197, "Foot", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.OpenElement(198, "div");
				renderTreeBuilder.AddAttribute(199, "class", "statbar");
				renderTreeBuilder.OpenElement(200, "div");
				renderTreeBuilder.AddAttribute(201, "class", "st st--sch");
				renderTreeBuilder.AddContent(202, m.Scheme);
				renderTreeBuilder.AddMarkupContent(203, "<small>SCH</small>");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(204, "\n                            ");
				renderTreeBuilder.OpenElement(205, "div");
				renderTreeBuilder.AddAttribute(206, "class", "st st--atk");
				renderTreeBuilder.AddContent(207, m.Attack);
				renderTreeBuilder.AddMarkupContent(208, "<small>ATK</small>");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(209, "\n                            ");
				renderTreeBuilder.OpenElement(210, "div");
				renderTreeBuilder.AddAttribute(211, "class", "st st--hp");
				renderTreeBuilder.AddContent(212, HitPoints(m.MaxHealth));
				renderTreeBuilder.AddMarkupContent(213, "<small>HP</small>");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.CloseElement();
			}));
			__builder.CloseComponent();
			__builder.AddMarkupContent(214, "\n                ");
			__builder.OpenComponent<Attached>(215);
			__builder.AddComponentParameter(216, "Cards", RuntimeHelpers.TypeCheck(m.Attachments));
			__builder.AddComponentParameter(217, "Targeting", RuntimeHelpers.TypeCheck(Targeting));
			__builder.AddComponentParameter(218, "OnUseAbility", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnUseAbility)));
			__builder.AddComponentParameter(219, "OnHostPick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, flag2 ? EventCallback.Factory.Create(this, () => Targeting.Pick(ids)) : default(EventCallback))));
			__builder.CloseComponent();
			__builder.AddMarkupContent(220, "\n                ");
			__builder.OpenElement(221, "div");
			__builder.AddAttribute(222, "class", "enemy__name");
			__builder.AddAttribute(223, "translate", "no");
			__builder.AddContent(224, m.Name);
			__builder.CloseElement();
			if (!Targeting.Active && m.HasActionAbility)
			{
				__builder.OpenElement(225, "button");
				__builder.AddAttribute(226, "type", "button");
				__builder.AddAttribute(227, "class", "btn btn--sm enemy__use");
				__builder.AddAttribute(228, "title", "Use " + m.Name + "'s ability");
				__builder.AddAttribute(229, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnUseAbility.InvokeAsync(new CardDto
				{
					UniqueId = m.UniqueId,
					Name = m.Name
				})));
				__builder.AddMarkupContent(230, "\n                        Use ability\n                    ");
				__builder.CloseElement();
			}
			if (text == null)
			{
				string text2 = Held(m);
				if (text2 != null)
				{
					__builder.OpenElement(231, "div");
					__builder.AddAttribute(232, "class", "enemy__who");
					__builder.AddAttribute(233, "title", text2);
					__builder.AddContent(234, text2);
					__builder.CloseElement();
				}
			}
			string text3 = TraitLine(m);
			if (text3 != null && text3.Length > 0)
			{
				__builder.OpenElement(235, "div");
				__builder.AddAttribute(236, "class", "enemy__trait");
				__builder.AddContent(237, text3);
				__builder.CloseElement();
			}
			__builder.OpenComponent<KeywordChip>(238);
			__builder.AddComponentParameter(239, "Keywords", RuntimeHelpers.TypeCheck(m.ActiveKeywords));
			__builder.CloseComponent();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(240, "\n\n    ");
		__builder.AddContent(241, ChildContent);
		__builder.CloseElement();
	}

	private static string TurnLabel(int turn)
	{
		return turn switch
		{
			2 => "Activates next",
			3 => "Activates 3rd",
			_ => $"Activates {turn}th",
		};
	}

	private static string TurnTitle(int turn)
	{
		return $"The active counter moves along the row after each villain activates. This villain gets it after {turn - 1} more activation{((turn == 2) ? "" : "s")}, unless a card moves it.";
	}

	private bool IsActing(Guid id)
	{
		Guid? actingId = ActingId;
		if (actingId.HasValue)
		{
			Guid valueOrDefault = actingId.GetValueOrDefault();
			return valueOrDefault == id;
		}
		return false;
	}

	private bool Mine(MinionStateDto m)
	{
		if (Players.Count >= 2)
		{
			return m.EngagedWithPlayerId == MyPlayerId;
		}
		return true;
	}

	private PlayerStateDto? Seat(MinionStateDto m)
	{
		return Players.FirstOrDefault((PlayerStateDto p) => p.PlayerId == m.EngagedWithPlayerId);
	}

	private string? Held(MinionStateDto m)
	{
		if (!string.IsNullOrEmpty(m.ZoneLabel))
		{
			return m.ZoneLabel;
		}
		if (Mine(m))
		{
			return null;
		}
		PlayerStateDto playerStateDto = Seat(m);
		if (playerStateDto != null)
		{
			return "Engaged with " + SeatName(playerStateDto);
		}
		return null;
	}

	private string SeatName(PlayerStateDto p)
	{
		if (Players.Count((PlayerStateDto o) => o.HeroName == p.HeroName) <= 1 || string.IsNullOrWhiteSpace(p.HeroTitle))
		{
			return p.HeroName;
		}
		return p.HeroTitle;
	}

	private static string VillainLabel(VillainStateDto v)
	{
		List<string> list = new List<string>();
		List<CardDto> attachments = v.Attachments;
		if (attachments != null && attachments.Count > 0)
		{
			list.Add("attached: " + string.Join(", ", v.Attachments.Select((CardDto a) => a.Name)));
		}
		if (v.Stunned)
		{
			list.Add("stunned");
		}
		if (v.Confused)
		{
			list.Add("confused");
		}
		if (v.Tough)
		{
			list.Add("tough");
		}
		if (v.Cloaked)
		{
			list.Add((v.CloakedCount > 1) ? $"{v.CloakedCount} cloaked" : "cloaked");
		}
		if (v.Dazed)
		{
			list.Add("dazed");
		}
		string value = ((list.Count > 0) ? (", " + string.Join(", ", list)) : "");
		return $"{v.Name}, villain, {VillainStageSpoken(v)}, {(v.NoHitPoints ? "no hit points" : $"{v.Health} of {v.MaxHealth} health")}, attack {v.Attack}, scheme {v.Scheme}{value}";
	}

	private static string VillainHp(VillainStateDto v, int value)
	{
		if (!v.NoHitPoints)
		{
			return HitPoints(value);
		}
		return "–";
	}

	private static string VillainStageSpoken(VillainStateDto v)
	{
		string stageLabel = v.StageLabel;
		if (stageLabel == null || stageLabel.Length <= 0)
		{
			return $"stage {v.Stage}";
		}
		return "side " + stageLabel;
	}

	private static string HitPoints(int value)
	{
		if (value != int.MaxValue)
		{
			return value.ToString();
		}
		return "∞";
	}

	private static IEnumerable<string> Guards(MinionStateDto m)
	{
		return (m.ActiveKeywords ?? new List<string>()).Where((string k) => k.StartsWith("Guard", StringComparison.OrdinalIgnoreCase));
	}

	private static string Label(MinionStateDto m)
	{
		List<string> list = new List<string>();
		List<CardDto> attachments = m.Attachments;
		if (attachments != null && attachments.Count > 0)
		{
			list.Add("attached: " + string.Join(", ", m.Attachments.Select((CardDto a) => a.Name)));
		}
		if (m.Stunned)
		{
			list.Add("stunned");
		}
		if (m.Confused)
		{
			list.Add("confused");
		}
		if (m.Tough)
		{
			list.Add("tough");
		}
		if (m.Cloaked)
		{
			list.Add("cloaked");
		}
		if (m.Dazed)
		{
			list.Add("dazed");
		}
		string value = ((list.Count > 0) ? (", " + string.Join(", ", list)) : "");
		return $"{m.Name}, minion, {((m.MaxHealth == int.MaxValue) ? "unlimited" : $"{m.Health} of {m.MaxHealth}")} health, attack {m.Attack}, scheme {m.Scheme}{value}";
	}

	private static string TraitLine(MinionStateDto m)
	{
		HashSet<string> chips = new HashSet<string>(m.ActiveKeywords ?? new List<string>(), StringComparer.OrdinalIgnoreCase);
		return string.Join(" · ", (m.Keywords ?? new List<string>()).Where((string k) => !chips.Contains(k)));
	}
}
