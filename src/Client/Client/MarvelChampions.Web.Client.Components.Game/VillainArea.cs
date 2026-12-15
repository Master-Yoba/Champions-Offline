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

public class VillainArea : ComponentBase
{
	[Parameter]
	public VillainStateDto Villain { get; set; } = new VillainStateDto();

	[Parameter]
	public List<SchemeStateDto> MainSchemes { get; set; } = new List<SchemeStateDto>();

	[Parameter]
	public List<SchemeStateDto> SideSchemes { get; set; } = new List<SchemeStateDto>();

	[Parameter]
	public List<MinionStateDto> Minions { get; set; } = new List<MinionStateDto>();

	[Parameter]
	public List<CardDto> Environments { get; set; } = new List<CardDto>();

	[Parameter]
	public int EncounterDeckCount { get; set; }

	[Parameter]
	public int EncounterDiscardCount { get; set; }

	[Parameter]
	public int VictoryDisplayCount { get; set; }

	[Parameter]
	public bool CanPeekEncounterTop { get; set; }

	[Parameter]
	public CardDto? TopEncounterCard { get; set; }

	[Parameter]
	public int AccelerationTokens { get; set; }

	[Parameter]
	public int TotalAccelerationThreat { get; set; }

	[Parameter]
	public int DealtEncounterCardsCount { get; set; }

	[Parameter]
	public int DealtBoostCardsCount { get; set; }

	[Parameter]
	public EventCallback<(CardDto? card, double x, double y)> OnCardHover { get; set; }

	[Parameter]
	public EventCallback<(CardDto card, double x, double y)> OnCardClick { get; set; }

	[Parameter]
	public List<string>? TargetableIds { get; set; }

	[Parameter]
	public string? SelectedTargetId { get; set; }

	[Parameter]
	public EventCallback<string> OnDeckClick { get; set; }

	[Parameter]
	public int SetAsideCount { get; set; }

	[Parameter]
	public int InfinityStoneDeckCount { get; set; }

	[Parameter]
	public int InfinityStoneDiscardCount { get; set; }

	[Parameter]
	public List<CardDto>? Obligations { get; set; }

	[Parameter]
	public List<CardDto>? Collection { get; set; }

	[Parameter]
	public int CollectionLimit { get; set; } = 5;

	[Parameter]
	public List<VillainStateDto>? AdditionalVillains { get; set; }

	private bool HasMultipleVillains
	{
		get
		{
			List<VillainStateDto>? additionalVillains = AdditionalVillains;
			if (additionalVillains == null)
			{
				return false;
			}
			return additionalVillains.Count > 0;
		}
	}

	private double HealthPercentage
	{
		get
		{
			if (Villain.MaxHealth != int.MaxValue)
			{
				if (Villain.MaxHealth <= 0)
				{
					return 0.0;
				}
				return Math.Min(100.0, Math.Max(0.0, (double)Villain.Health / (double)Villain.MaxHealth * 100.0));
			}
			return 100.0;
		}
	}

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "villain-area " + (HasMultipleVillains ? "multi-villain" : ""));
		__builder.OpenElement(2, "div");
		__builder.AddAttribute(3, "class", "villain-grid");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "villains-row");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "villain-section " + (HasMultipleVillains ? "villain-pair" : ""));
		if (HasMultipleVillains)
		{
			__builder.AddMarkupContent(8, "<div class=\"active-badge\">Active</div>");
		}
		__builder.OpenElement(9, "div");
		__builder.AddAttribute(10, "id", "villain-main");
		__builder.AddAttribute(11, "class", "featured-slot featured-slot--villain " + (IsTargetable("villain", Villain.UniqueId) ? "targetable" : "") + " " + (IsTargeted("villain", Villain.UniqueId) ? "targeted" : ""));
		__builder.AddAttribute(12, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => HoverVillain(e)));
		__builder.AddAttribute(13, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () => HoverEnd()));
		__builder.AddAttribute(14, "onclick", EventCallback.Factory.Create(this, (MouseEventArgs e) => ClickVillain(e)));
		__builder.OpenElement(15, "div");
		__builder.AddAttribute(16, "class", "featured-slot__thumb");
		if (!string.IsNullOrEmpty(Villain.ImageUrl))
		{
			__builder.OpenElement(17, "img");
			__builder.AddAttribute(18, "src", Villain.ImageUrl);
			__builder.AddAttribute(19, "alt", Villain.Name);
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(20, "div");
			__builder.AddAttribute(21, "class", "featured-slot__thumb-fallback");
			__builder.AddContent(22, Villain.Name);
			__builder.AddMarkupContent(23, "\n                            <br>");
			__builder.OpenElement(24, "small");
			__builder.AddContent(25, "Stage ");
			__builder.AddContent(26, Villain.Stage);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(27, "\n                ");
		__builder.OpenElement(28, "div");
		__builder.AddAttribute(29, "class", "featured-slot__state");
		__builder.OpenElement(30, "div");
		__builder.AddAttribute(31, "class", "featured-slot__head");
		__builder.OpenElement(32, "div");
		__builder.AddAttribute(33, "class", "featured-slot__name");
		__builder.AddContent(34, Villain.Name);
		__builder.CloseElement();
		if (HasMultipleVillains)
		{
			__builder.OpenElement(35, "span");
			__builder.AddAttribute(36, "class", "active-villain-badge");
			__builder.AddAttribute(37, "title", "This villain activates against you this phase");
			__builder.OpenComponent<Icon>(38);
			__builder.AddComponentParameter(39, "Name", "target");
			__builder.AddComponentParameter(40, "Size", RuntimeHelpers.TypeCheck(11));
			__builder.CloseComponent();
			__builder.AddMarkupContent(41, " ACTIVE\n                            ");
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(42, "\n                    ");
		__builder.OpenElement(43, "div");
		__builder.AddAttribute(44, "class", "featured-slot__hp");
		if (Villain.MaxHealth != int.MaxValue)
		{
			__builder.OpenElement(45, "div");
			__builder.AddAttribute(46, "class", "featured-slot__hp-fill");
			__builder.AddAttribute(47, "style", "width: " + HealthPercentage + "%");
			__builder.CloseElement();
		}
		__builder.OpenElement(48, "span");
		__builder.AddAttribute(49, "class", "featured-slot__hp-text");
		__builder.AddContent(50, (Villain.MaxHealth == int.MaxValue) ? "∞" : $"{Villain.Health} / {Villain.MaxHealth}");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(51, "\n                    ");
		__builder.OpenElement(52, "div");
		__builder.AddAttribute(53, "class", "featured-slot__stats");
		__builder.OpenElement(54, "span");
		__builder.AddAttribute(55, "class", "featured-slot__stat featured-slot__stat-scheme");
		__builder.OpenComponent<Icon>(56);
		__builder.AddComponentParameter(57, "Name", "crosshair");
		__builder.AddComponentParameter(58, "Size", RuntimeHelpers.TypeCheck(13));
		__builder.CloseComponent();
		__builder.AddContent(59, " ");
		__builder.AddContent(60, Villain.Scheme);
		__builder.CloseElement();
		__builder.AddMarkupContent(61, "\n                        ");
		__builder.OpenElement(62, "span");
		__builder.AddAttribute(63, "class", "featured-slot__stat featured-slot__stat-attack");
		__builder.OpenComponent<Icon>(64);
		__builder.AddComponentParameter(65, "Name", "swords");
		__builder.AddComponentParameter(66, "Size", RuntimeHelpers.TypeCheck(13));
		__builder.CloseComponent();
		__builder.AddContent(67, " ");
		__builder.AddContent(68, Villain.Attack);
		__builder.CloseElement();
		__builder.CloseElement();
		List<TokenDto> list = Villain.Tokens?.Where((TokenDto t) => t.Count > 0).ToList() ?? new List<TokenDto>();
		if (Villain.StunnedCount <= 0 && Villain.ConfusedCount <= 0 && !Villain.Tough && !Villain.Weakened && !Villain.Empowered && !Villain.Cloaked && !Villain.Dazed && Villain.Retaliate <= 0 && Villain.BoostCardCount <= 0 && DealtBoostCardsCount <= 0 && list.Count <= 0)
		{
			List<string> activeKeywords = Villain.ActiveKeywords;
			if (activeKeywords == null || activeKeywords.Count <= 0)
			{
				goto IL_0c0e;
			}
		}
		__builder.OpenElement(69, "div");
		__builder.AddAttribute(70, "class", "featured-slot__chips");
		if (Villain.StunnedCount > 0)
		{
			__builder.OpenComponent<StatusChip>(71);
			__builder.AddComponentParameter(72, "Type", "stunned");
			__builder.AddComponentParameter(73, "Count", RuntimeHelpers.TypeCheck(Villain.StunnedCount));
			__builder.AddComponentParameter(74, "Active", RuntimeHelpers.TypeCheck(Villain.Stunned));
			__builder.CloseComponent();
		}
		if (Villain.ConfusedCount > 0)
		{
			__builder.OpenComponent<StatusChip>(75);
			__builder.AddComponentParameter(76, "Type", "confused");
			__builder.AddComponentParameter(77, "Count", RuntimeHelpers.TypeCheck(Villain.ConfusedCount));
			__builder.AddComponentParameter(78, "Active", RuntimeHelpers.TypeCheck(Villain.Confused));
			__builder.CloseComponent();
		}
		if (Villain.Tough)
		{
			__builder.OpenComponent<StatusChip>(79);
			__builder.AddComponentParameter(80, "Type", "tough");
			__builder.AddComponentParameter(81, "Count", RuntimeHelpers.TypeCheck(Math.Max(1, Villain.ToughCount)));
			__builder.CloseComponent();
		}
		if (Villain.Weakened)
		{
			__builder.OpenComponent<StatusChip>(82);
			__builder.AddComponentParameter(83, "Type", "weakened");
			__builder.CloseComponent();
		}
		if (Villain.Empowered)
		{
			__builder.OpenComponent<StatusChip>(84);
			__builder.AddComponentParameter(85, "Type", "empowered");
			__builder.CloseComponent();
		}
		if (Villain.Cloaked)
		{
			__builder.OpenComponent<StatusChip>(86);
			__builder.AddComponentParameter(87, "Type", "cloaked");
			__builder.AddComponentParameter(88, "Count", RuntimeHelpers.TypeCheck(Math.Max(1, Villain.CloakedCount)));
			__builder.CloseComponent();
		}
		if (Villain.Dazed)
		{
			__builder.OpenComponent<StatusChip>(89);
			__builder.AddComponentParameter(90, "Type", "dazed");
			__builder.CloseComponent();
		}
		if (Villain.Retaliate > 0)
		{
			__builder.OpenComponent<StatusChip>(91);
			__builder.AddComponentParameter(92, "Type", "retaliate");
			__builder.AddComponentParameter(93, "Count", RuntimeHelpers.TypeCheck(Villain.Retaliate));
			__builder.CloseComponent();
		}
		__builder.OpenComponent<KeywordStrip>(94);
		__builder.AddComponentParameter(95, "Keywords", RuntimeHelpers.TypeCheck(Villain.ActiveKeywords));
		__builder.CloseComponent();
		foreach (TokenDto item in list)
		{
			__builder.OpenComponent<TokenBadge>(96);
			__builder.AddComponentParameter(97, "Icon", RuntimeHelpers.TypeCheck(GetTokenIconName(item.Type)));
			__builder.AddComponentParameter(98, "Count", RuntimeHelpers.TypeCheck((int?)item.Count));
			__builder.AddComponentParameter(99, "Variant", RuntimeHelpers.TypeCheck(GetSchemeTokenVariant(item.Type)));
			__builder.AddComponentParameter(100, "Label", RuntimeHelpers.TypeCheck(item.Type.ToLower()));
			__builder.AddComponentParameter(101, "Tooltip", RuntimeHelpers.TypeCheck(GetVillainTokenTooltip(item)));
			__builder.CloseComponent();
		}
		if (Villain.BoostCardCount > 0)
		{
			__builder.OpenComponent<TokenBadge>(102);
			__builder.AddComponentParameter(103, "Icon", "layers");
			__builder.AddComponentParameter(104, "Count", RuntimeHelpers.TypeCheck((int?)Villain.BoostCardCount));
			__builder.AddComponentParameter(105, "Variant", "info");
			__builder.AddComponentParameter(106, "Label", "boost");
			__builder.AddComponentParameter(107, "Tooltip", RuntimeHelpers.TypeCheck($"{Villain.BoostCardCount} facedown boost card(s), added to its next attack or scheme"));
			__builder.CloseComponent();
		}
		if (DealtBoostCardsCount > 0)
		{
			__builder.OpenComponent<TokenBadge>(108);
			__builder.AddComponentParameter(109, "Icon", "zap");
			__builder.AddComponentParameter(110, "Count", RuntimeHelpers.TypeCheck((int?)DealtBoostCardsCount));
			__builder.AddComponentParameter(111, "Variant", "warning");
			__builder.AddComponentParameter(112, "ShowPlus", RuntimeHelpers.TypeCheck(value: true));
			__builder.AddComponentParameter(113, "Tooltip", RuntimeHelpers.TypeCheck($"{DealtBoostCardsCount} facedown boost card(s) for next attack"));
			__builder.CloseComponent();
		}
		__builder.CloseElement();
		goto IL_0c0e;
		IL_0c0e:
		__builder.CloseElement();
		__builder.CloseElement();
		List<CardDto> attachments = Villain.Attachments;
		if (attachments != null && attachments.Count > 0)
		{
			__builder.OpenElement(114, "div");
			__builder.AddAttribute(115, "class", "villain-attachments");
			foreach (CardDto attachment in Villain.Attachments)
			{
				__builder.OpenElement(116, "div");
				__builder.AddAttribute(117, "class", "attachment-card " + (attachment.CanUseAbility ? "can-use-ability" : ""));
				__builder.AddAttribute(118, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => HoverAttachment(attachment, e)));
				__builder.AddAttribute(119, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () => HoverEnd()));
				__builder.AddAttribute(120, "onclick", EventCallback.Factory.Create(this, (MouseEventArgs e) => ClickAttachment(attachment, e)));
				__builder.AddAttribute(121, "title", attachment.Name);
				if (!string.IsNullOrEmpty(attachment.ImageUrl))
				{
					__builder.OpenElement(122, "img");
					__builder.AddAttribute(123, "src", attachment.ImageUrl);
					__builder.AddAttribute(124, "alt", attachment.Name);
					__builder.AddAttribute(125, "class", "attachment-image");
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(126, "span");
					__builder.AddAttribute(127, "class", "attachment-name");
					__builder.AddContent(128, attachment.Name);
					__builder.CloseElement();
				}
				List<TokenDto> tokens = attachment.Tokens;
				if (tokens != null && tokens.Count > 0)
				{
					__builder.OpenElement(129, "div");
					__builder.AddAttribute(130, "class", "attachment-tokens");
					foreach (TokenDto token in attachment.Tokens)
					{
						__builder.OpenElement(131, "span");
						__builder.AddAttribute(132, "class", "token-badge " + GetTokenClass(token.Type));
						__builder.AddAttribute(133, "title", token.Type);
						__builder.OpenComponent<Icon>(134);
						__builder.AddComponentParameter(135, "Name", RuntimeHelpers.TypeCheck(GetTokenIconName(token.Type)));
						__builder.AddComponentParameter(136, "Size", RuntimeHelpers.TypeCheck(11));
						__builder.CloseComponent();
						__builder.AddContent(137, " ");
						__builder.AddContent(138, token.Count);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		List<VillainStateDto>? additionalVillains = AdditionalVillains;
		if (additionalVillains != null && additionalVillains.Count > 0)
		{
			foreach (VillainStateDto addVillain in AdditionalVillains)
			{
				__builder.OpenElement(139, "div");
				__builder.AddAttribute(140, "class", "villain-section additional-villain " + (HasMultipleVillains ? "villain-pair" : ""));
				__builder.OpenElement(141, "div");
				__builder.AddAttribute(142, "class", "featured-slot featured-slot--villain inactive-villain " + (IsTargetable(addVillain.VillainId, addVillain.UniqueId) ? "targetable" : "") + " " + (IsTargeted(addVillain.VillainId, addVillain.UniqueId) ? "targeted" : ""));
				__builder.AddAttribute(143, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => HoverAdditionalVillain(addVillain, e)));
				__builder.AddAttribute(144, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () => HoverEnd()));
				__builder.AddAttribute(145, "onclick", EventCallback.Factory.Create(this, (MouseEventArgs e) => ClickAdditionalVillain(addVillain, e)));
				__builder.OpenElement(146, "div");
				__builder.AddAttribute(147, "class", "featured-slot__thumb");
				if (!string.IsNullOrEmpty(addVillain.ImageUrl))
				{
					__builder.OpenElement(148, "img");
					__builder.AddAttribute(149, "src", addVillain.ImageUrl);
					__builder.AddAttribute(150, "alt", addVillain.Name);
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(151, "div");
					__builder.AddAttribute(152, "class", "featured-slot__thumb-fallback");
					__builder.AddContent(153, addVillain.Name);
					__builder.AddMarkupContent(154, "\n                                    <br>");
					__builder.OpenElement(155, "small");
					__builder.AddContent(156, "Stage ");
					__builder.AddContent(157, addVillain.Stage);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(158, "\n                        ");
				__builder.OpenElement(159, "div");
				__builder.AddAttribute(160, "class", "featured-slot__state");
				__builder.OpenElement(161, "div");
				__builder.AddAttribute(162, "class", "featured-slot__head");
				__builder.OpenElement(163, "div");
				__builder.AddAttribute(164, "class", "featured-slot__name");
				__builder.AddContent(165, addVillain.Name);
				__builder.CloseElement();
				int? activationOrder = addVillain.ActivationOrder;
				if (activationOrder.HasValue)
				{
					int valueOrDefault = activationOrder.GetValueOrDefault();
					if (valueOrDefault > 1)
					{
						__builder.OpenElement(166, "span");
						__builder.AddAttribute(167, "class", "active-villain-badge " + ((valueOrDefault == 2) ? "is-next" : "is-later"));
						__builder.AddContent(168, valueOrDefault switch
						{
							3 => "3RD",
							2 => "NEXT",
							_ => $"{valueOrDefault}TH",
						});
						__builder.CloseElement();
					}
				}
				__builder.CloseElement();
				__builder.AddMarkupContent(169, "\n                            ");
				__builder.OpenElement(170, "div");
				__builder.AddAttribute(171, "class", "featured-slot__hp");
				__builder.OpenElement(172, "div");
				__builder.AddAttribute(173, "class", "featured-slot__hp-fill");
				__builder.AddAttribute(174, "style", "width: " + GetAdditionalVillainHealthPct(addVillain) + "%");
				__builder.CloseElement();
				__builder.AddMarkupContent(175, "\n                                ");
				__builder.OpenElement(176, "span");
				__builder.AddAttribute(177, "class", "featured-slot__hp-text");
				__builder.AddContent(178, addVillain.Health);
				__builder.AddContent(179, " / ");
				__builder.AddContent(180, addVillain.MaxHealth);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(181, "\n                            ");
				__builder.OpenElement(182, "div");
				__builder.AddAttribute(183, "class", "featured-slot__stats");
				__builder.OpenElement(184, "span");
				__builder.AddAttribute(185, "class", "featured-slot__stat featured-slot__stat-scheme");
				__builder.OpenComponent<Icon>(186);
				__builder.AddComponentParameter(187, "Name", "crosshair");
				__builder.AddComponentParameter(188, "Size", RuntimeHelpers.TypeCheck(13));
				__builder.CloseComponent();
				__builder.AddContent(189, " ");
				__builder.AddContent(190, addVillain.Scheme);
				__builder.CloseElement();
				__builder.AddMarkupContent(191, "\n                                ");
				__builder.OpenElement(192, "span");
				__builder.AddAttribute(193, "class", "featured-slot__stat featured-slot__stat-attack");
				__builder.OpenComponent<Icon>(194);
				__builder.AddComponentParameter(195, "Name", "swords");
				__builder.AddComponentParameter(196, "Size", RuntimeHelpers.TypeCheck(13));
				__builder.CloseComponent();
				__builder.AddContent(197, " ");
				__builder.AddContent(198, addVillain.Attack);
				__builder.CloseElement();
				__builder.CloseElement();
				if (addVillain.StunnedCount > 0 || addVillain.ConfusedCount > 0 || addVillain.Tough || addVillain.Retaliate > 0)
				{
					__builder.OpenElement(199, "div");
					__builder.AddAttribute(200, "class", "featured-slot__chips");
					if (addVillain.StunnedCount > 0)
					{
						__builder.OpenComponent<StatusChip>(201);
						__builder.AddComponentParameter(202, "Type", "stunned");
						__builder.AddComponentParameter(203, "Count", RuntimeHelpers.TypeCheck(addVillain.StunnedCount));
						__builder.AddComponentParameter(204, "Active", RuntimeHelpers.TypeCheck(addVillain.Stunned));
						__builder.CloseComponent();
					}
					if (addVillain.ConfusedCount > 0)
					{
						__builder.OpenComponent<StatusChip>(205);
						__builder.AddComponentParameter(206, "Type", "confused");
						__builder.AddComponentParameter(207, "Count", RuntimeHelpers.TypeCheck(addVillain.ConfusedCount));
						__builder.AddComponentParameter(208, "Active", RuntimeHelpers.TypeCheck(addVillain.Confused));
						__builder.CloseComponent();
					}
					if (addVillain.Tough)
					{
						__builder.OpenComponent<StatusChip>(209);
						__builder.AddComponentParameter(210, "Type", "tough");
						__builder.CloseComponent();
					}
					if (addVillain.Retaliate > 0)
					{
						__builder.OpenComponent<StatusChip>(211);
						__builder.AddComponentParameter(212, "Type", "retaliate");
						__builder.AddComponentParameter(213, "Count", RuntimeHelpers.TypeCheck(addVillain.Retaliate));
						__builder.CloseComponent();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
				List<CardDto> attachments2 = addVillain.Attachments;
				if (attachments2 != null && attachments2.Count > 0)
				{
					__builder.OpenElement(214, "div");
					__builder.AddAttribute(215, "class", "villain-attachments");
					foreach (CardDto attachment2 in addVillain.Attachments)
					{
						__builder.OpenElement(216, "div");
						__builder.AddAttribute(217, "class", "attachment-card " + (attachment2.CanUseAbility ? "can-use-ability" : ""));
						__builder.AddAttribute(218, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => HoverAttachment(attachment2, e)));
						__builder.AddAttribute(219, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () => HoverEnd()));
						__builder.AddAttribute(220, "onclick", EventCallback.Factory.Create(this, (MouseEventArgs e) => ClickAttachment(attachment2, e)));
						__builder.AddAttribute(221, "title", attachment2.Name);
						if (!string.IsNullOrEmpty(attachment2.ImageUrl))
						{
							__builder.OpenElement(222, "img");
							__builder.AddAttribute(223, "src", attachment2.ImageUrl);
							__builder.AddAttribute(224, "alt", attachment2.Name);
							__builder.AddAttribute(225, "class", "attachment-image");
							__builder.CloseElement();
						}
						else
						{
							__builder.OpenElement(226, "span");
							__builder.AddAttribute(227, "class", "attachment-name");
							__builder.AddContent(228, attachment2.Name);
							__builder.CloseElement();
						}
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(229, "\n\n        \n        ");
		__builder.OpenElement(230, "div");
		__builder.AddAttribute(231, "class", "scheme-section");
		__builder.OpenElement(232, "h6");
		__builder.AddAttribute(233, "class", "section-title");
		__builder.AddContent(234, (MainSchemes.Count > 1) ? "Main Schemes" : "Main Scheme");
		__builder.CloseElement();
		__builder.AddMarkupContent(235, "\n            ");
		__builder.OpenElement(236, "div");
		__builder.AddAttribute(237, "class", "main-schemes-row");
		foreach (SchemeStateDto scheme in MainSchemes)
		{
			__builder.OpenElement(238, "div");
			__builder.AddAttribute(239, "id", "scheme-" + (scheme.Name?.Replace(" ", "-") ?? "main"));
			__builder.AddAttribute(240, "class", "featured-slot featured-slot--scheme " + (IsTargetable(scheme.SchemeId, scheme.UniqueId) ? "targetable" : "") + " " + (IsTargeted(scheme.SchemeId, scheme.UniqueId) ? "targeted" : "") + " " + (scheme.CanUseAbility ? "can-use-ability" : ""));
			__builder.AddAttribute(241, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => HoverScheme(scheme, e)));
			__builder.AddAttribute(242, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () => HoverEnd()));
			__builder.AddAttribute(243, "onclick", EventCallback.Factory.Create(this, (MouseEventArgs e) => ClickScheme(scheme, e)));
			__builder.OpenElement(244, "div");
			__builder.AddAttribute(245, "class", "featured-slot__thumb");
			if (!string.IsNullOrEmpty(scheme.ImageUrl))
			{
				__builder.OpenElement(246, "img");
				__builder.AddAttribute(247, "src", scheme.ImageUrl);
				__builder.AddAttribute(248, "alt", scheme.Name);
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(249, "div");
				__builder.AddAttribute(250, "class", "featured-slot__thumb-fallback");
				__builder.AddContent(251, scheme.Name);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(252, "\n                    ");
			__builder.OpenElement(253, "div");
			__builder.AddAttribute(254, "class", "featured-slot__state");
			__builder.OpenElement(255, "div");
			__builder.AddAttribute(256, "class", "featured-slot__head");
			__builder.OpenElement(257, "div");
			__builder.AddAttribute(258, "class", "featured-slot__name");
			__builder.AddContent(259, scheme.Name);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(260, "\n                        ");
			__builder.OpenElement(261, "div");
			__builder.AddAttribute(262, "class", "featured-slot__hp");
			__builder.OpenElement(263, "div");
			__builder.AddAttribute(264, "class", "featured-slot__hp-fill");
			__builder.AddAttribute(265, "style", "width: " + GetThreatPercentage(scheme) + "%");
			__builder.CloseElement();
			__builder.AddMarkupContent(266, "\n                            ");
			__builder.OpenElement(267, "span");
			__builder.AddAttribute(268, "class", "featured-slot__hp-text");
			int? activationOrder = scheme.ThreatLimit;
			bool flag;
			if (activationOrder.HasValue)
			{
				int valueOrDefault2 = activationOrder.GetValueOrDefault();
				if (valueOrDefault2 > 0 && valueOrDefault2 != int.MaxValue)
				{
					flag = false;
					goto IL_1f5e;
				}
			}
			flag = true;
			goto IL_1f5e;
			IL_1f5e:
			__builder.AddContent(269, flag ? $"{scheme.Threat} threat" : $"{scheme.Threat} / {scheme.ThreatLimit} threat");
			__builder.CloseElement();
			__builder.CloseElement();
			bool flag2 = scheme == MainSchemes.First();
			bool flag3 = scheme.Tokens != null && scheme.Tokens.Any((TokenDto t) => t.Count > 0);
			bool flag4 = flag2 && (AccelerationTokens > 0 || GetTotalAcceleration() > 0);
			if (flag3 | flag4)
			{
				__builder.OpenElement(270, "div");
				__builder.AddAttribute(271, "class", "featured-slot__chips");
				if (flag3)
				{
					foreach (TokenDto item2 in scheme.Tokens.Where((TokenDto t) => t.Count > 0))
					{
						__builder.OpenComponent<TokenBadge>(272);
						__builder.AddComponentParameter(273, "Icon", RuntimeHelpers.TypeCheck(GetTokenIconName(item2.Type)));
						__builder.AddComponentParameter(274, "Count", RuntimeHelpers.TypeCheck((int?)item2.Count));
						__builder.AddComponentParameter(275, "Variant", RuntimeHelpers.TypeCheck(GetSchemeTokenVariant(item2.Type)));
						__builder.AddComponentParameter(276, "Label", RuntimeHelpers.TypeCheck(item2.Type));
						__builder.AddComponentParameter(277, "Tooltip", RuntimeHelpers.TypeCheck(item2.Type));
						__builder.CloseComponent();
					}
				}
				if (flag2 && AccelerationTokens > 0)
				{
					__builder.OpenComponent<TokenBadge>(278);
					__builder.AddComponentParameter(279, "Icon", "zap");
					__builder.AddComponentParameter(280, "Count", RuntimeHelpers.TypeCheck((int?)AccelerationTokens));
					__builder.AddComponentParameter(281, "Variant", "acceleration");
					__builder.AddComponentParameter(282, "Tooltip", "Acceleration tokens");
					__builder.CloseComponent();
				}
				if (flag2 && GetTotalAcceleration() > 0)
				{
					__builder.OpenComponent<TokenBadge>(283);
					__builder.AddComponentParameter(284, "Icon", "zap");
					__builder.AddComponentParameter(285, "Count", RuntimeHelpers.TypeCheck((int?)GetTotalAcceleration()));
					__builder.AddComponentParameter(286, "Variant", "danger");
					__builder.AddComponentParameter(287, "ShowPlus", RuntimeHelpers.TypeCheck(value: true));
					__builder.AddComponentParameter(288, "Label", "threat/turn");
					__builder.AddComponentParameter(289, "Tooltip", "Total threat added per villain phase");
					__builder.CloseComponent();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			List<CardDto> attachedCards = scheme.AttachedCards;
			if (attachedCards == null || attachedCards.Count <= 0)
			{
				continue;
			}
			__builder.OpenElement(290, "div");
			__builder.AddAttribute(291, "class", "scheme-attachments");
			foreach (CardDto attachment3 in scheme.AttachedCards)
			{
				__builder.OpenElement(292, "div");
				__builder.AddAttribute(293, "class", "scheme-attachment-card " + (attachment3.CanUseAbility ? "can-use-ability" : ""));
				__builder.AddAttribute(294, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => HoverAttachment(attachment3, e)));
				__builder.AddAttribute(295, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () => HoverEnd()));
				__builder.AddAttribute(296, "onclick", EventCallback.Factory.Create(this, (MouseEventArgs e) => ClickAttachment(attachment3, e)));
				__builder.AddAttribute(297, "title", attachment3.Name);
				if (!string.IsNullOrEmpty(attachment3.ImageUrl))
				{
					__builder.OpenElement(298, "img");
					__builder.AddAttribute(299, "src", attachment3.ImageUrl);
					__builder.AddAttribute(300, "alt", attachment3.Name);
					__builder.AddAttribute(301, "class", "scheme-attachment-image");
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(302, "span");
					__builder.AddAttribute(303, "class", "scheme-attachment-name");
					__builder.AddContent(304, attachment3.Name);
					__builder.CloseElement();
				}
				if (attachment3.Health.HasValue)
				{
					__builder.OpenElement(305, "div");
					__builder.AddAttribute(306, "class", "scheme-attachment-hp " + ((attachment3.Health < attachment3.MaxHealth) ? "hurt" : ""));
					__builder.AddAttribute(307, "title", attachment3.Name + ": " + attachment3.Health + " of " + (attachment3.MaxHealth ?? attachment3.Health) + " health remaining");
					__builder.OpenComponent<Icon>(308);
					__builder.AddComponentParameter(309, "Name", "heart");
					__builder.AddComponentParameter(310, "Size", RuntimeHelpers.TypeCheck(8));
					__builder.CloseComponent();
					__builder.AddContent(311, attachment3.Health);
					__builder.AddContent(312, "/");
					__builder.AddContent(313, attachment3.MaxHealth ?? attachment3.Health);
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(314, "\n\n        \n        ");
		__builder.OpenElement(315, "div");
		__builder.AddAttribute(316, "class", "side-schemes-section");
		__builder.OpenElement(317, "h6");
		__builder.AddAttribute(318, "class", "section-title");
		__builder.AddContent(319, "Side Schemes (");
		__builder.AddContent(320, SideSchemes.Count);
		__builder.AddContent(321, ")");
		__builder.CloseElement();
		__builder.AddMarkupContent(322, "\n            ");
		__builder.OpenElement(323, "div");
		__builder.AddAttribute(324, "class", "side-schemes-grid");
		foreach (SchemeStateDto scheme2 in SideSchemes)
		{
			__builder.OpenElement(325, "div");
			__builder.AddAttribute(326, "class", "featured-slot featured-slot--scheme featured-slot--scheme-small " + (IsTargetable(scheme2.SchemeId, scheme2.UniqueId) ? "targetable" : "") + " " + (IsTargeted(scheme2.SchemeId, scheme2.UniqueId) ? "targeted" : ""));
			__builder.AddAttribute(327, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => HoverScheme(scheme2, e)));
			__builder.AddAttribute(328, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () => HoverEnd()));
			__builder.AddAttribute(329, "onclick", EventCallback.Factory.Create(this, (MouseEventArgs e) => ClickScheme(scheme2, e)));
			__builder.OpenElement(330, "div");
			__builder.AddAttribute(331, "class", "featured-slot__thumb");
			if (!string.IsNullOrEmpty(scheme2.ImageUrl))
			{
				__builder.OpenElement(332, "img");
				__builder.AddAttribute(333, "src", scheme2.ImageUrl);
				__builder.AddAttribute(334, "alt", scheme2.Name);
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(335, "div");
				__builder.AddAttribute(336, "class", "featured-slot__thumb-fallback");
				__builder.AddContent(337, scheme2.Name);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(338, "\n                        ");
			__builder.OpenElement(339, "div");
			__builder.AddAttribute(340, "class", "featured-slot__state");
			__builder.OpenElement(341, "div");
			__builder.AddAttribute(342, "class", "featured-slot__head");
			__builder.OpenElement(343, "div");
			__builder.AddAttribute(344, "class", "featured-slot__name");
			__builder.AddContent(345, scheme2.Name);
			__builder.CloseElement();
			__builder.CloseElement();
			if (scheme2.ThreatLimit.HasValue && scheme2.ThreatLimit.Value > 0)
			{
				__builder.OpenElement(346, "div");
				__builder.AddAttribute(347, "class", "featured-slot__hp");
				__builder.OpenElement(348, "div");
				__builder.AddAttribute(349, "class", "featured-slot__hp-fill");
				__builder.AddAttribute(350, "style", "width: " + GetThreatPercentage(scheme2) + "%");
				__builder.CloseElement();
				__builder.AddMarkupContent(351, "\n                                    ");
				__builder.OpenElement(352, "span");
				__builder.AddAttribute(353, "class", "featured-slot__hp-text");
				__builder.AddContent(354, scheme2.Threat);
				__builder.AddContent(355, " / ");
				__builder.AddContent(356, scheme2.ThreatLimit);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			bool flag5 = scheme2.Tokens != null && scheme2.Tokens.Any((TokenDto t) => t.Count > 0);
			if (((scheme2.AccelerationIcons > 0 || scheme2.AmplifyIcons > 0 || scheme2.Crisis) | flag5) || scheme2.CardsLeft.HasValue)
			{
				__builder.OpenElement(357, "div");
				__builder.AddAttribute(358, "class", "featured-slot__chips");
				int? cardsLeft = scheme2.CardsLeft;
				if (cardsLeft.HasValue)
				{
					int valueOrDefault3 = cardsLeft.GetValueOrDefault();
					__builder.OpenComponent<TokenBadge>(359);
					__builder.AddComponentParameter(360, "Icon", "more-horizontal");
					__builder.AddComponentParameter(361, "Count", RuntimeHelpers.TypeCheck((int?)valueOrDefault3));
					__builder.AddComponentParameter(362, "Label", "left");
					__builder.AddComponentParameter(363, "Tooltip", RuntimeHelpers.TypeCheck($"{valueOrDefault3} {scheme2.CardsLeftLabel}"));
					__builder.CloseComponent();
				}
				if (flag5)
				{
					foreach (TokenDto item3 in scheme2.Tokens.Where((TokenDto t) => t.Count > 0))
					{
						__builder.OpenComponent<TokenBadge>(364);
						__builder.AddComponentParameter(365, "Icon", RuntimeHelpers.TypeCheck(GetTokenIconName(item3.Type)));
						__builder.AddComponentParameter(366, "Count", RuntimeHelpers.TypeCheck((int?)item3.Count));
						__builder.AddComponentParameter(367, "Variant", RuntimeHelpers.TypeCheck(GetSchemeTokenVariant(item3.Type)));
						__builder.AddComponentParameter(368, "Label", RuntimeHelpers.TypeCheck(item3.Type));
						__builder.AddComponentParameter(369, "Tooltip", RuntimeHelpers.TypeCheck(item3.Type));
						__builder.CloseComponent();
					}
				}
				if (scheme2.AccelerationIcons > 0)
				{
					__builder.OpenComponent<TokenBadge>(370);
					__builder.AddComponentParameter(371, "Icon", "zap");
					__builder.AddComponentParameter(372, "Count", RuntimeHelpers.TypeCheck((int?)scheme2.AccelerationIcons));
					__builder.AddComponentParameter(373, "Variant", "acceleration");
					__builder.AddComponentParameter(374, "Tooltip", "Acceleration icons");
					__builder.CloseComponent();
				}
				if (scheme2.AmplifyIcons > 0)
				{
					__builder.OpenComponent<TokenBadge>(375);
					__builder.AddComponentParameter(376, "Icon", "zap");
					__builder.AddComponentParameter(377, "Count", RuntimeHelpers.TypeCheck((int?)scheme2.AmplifyIcons));
					__builder.AddComponentParameter(378, "Variant", "acceleration");
					__builder.AddComponentParameter(379, "Tooltip", RuntimeHelpers.TypeCheck($"Amplify: +{scheme2.AmplifyIcons} boost icon on every boost card"));
					__builder.CloseComponent();
				}
				if (scheme2.Crisis)
				{
					__builder.OpenComponent<TokenBadge>(380);
					__builder.AddComponentParameter(381, "Icon", "alert-triangle");
					__builder.AddComponentParameter(382, "Variant", "danger");
					__builder.AddComponentParameter(383, "Label", "Crisis");
					__builder.AddComponentParameter(384, "Tooltip", "Crisis: Heroes cannot thwart the main scheme");
					__builder.CloseComponent();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			List<CardDto> attachedCards2 = scheme2.AttachedCards;
			if (attachedCards2 == null || attachedCards2.Count <= 0)
			{
				continue;
			}
			__builder.OpenElement(385, "div");
			__builder.AddAttribute(386, "class", "scheme-attachments");
			foreach (CardDto attachment4 in scheme2.AttachedCards)
			{
				__builder.OpenElement(387, "div");
				__builder.AddAttribute(388, "class", "scheme-attachment-card");
				__builder.AddAttribute(389, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => HoverCard(attachment4, e)));
				__builder.AddAttribute(390, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () => HoverEnd()));
				__builder.AddAttribute(391, "title", attachment4.Name);
				if (!string.IsNullOrEmpty(attachment4.ImageUrl))
				{
					__builder.OpenElement(392, "img");
					__builder.AddAttribute(393, "src", attachment4.ImageUrl);
					__builder.AddAttribute(394, "alt", attachment4.Name);
					__builder.AddAttribute(395, "class", "scheme-attachment-image");
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(396, "span");
					__builder.AddAttribute(397, "class", "scheme-attachment-name");
					__builder.AddContent(398, attachment4.Name);
					__builder.CloseElement();
				}
				if (attachment4.Health.HasValue)
				{
					__builder.OpenElement(399, "div");
					__builder.AddAttribute(400, "class", "scheme-attachment-hp " + ((attachment4.Health < attachment4.MaxHealth) ? "hurt" : ""));
					__builder.AddAttribute(401, "title", attachment4.Name + ": " + attachment4.Health + " of " + (attachment4.MaxHealth ?? attachment4.Health) + " health remaining");
					__builder.OpenComponent<Icon>(402);
					__builder.AddComponentParameter(403, "Name", "heart");
					__builder.AddComponentParameter(404, "Size", RuntimeHelpers.TypeCheck(8));
					__builder.CloseComponent();
					__builder.AddContent(405, attachment4.Health);
					__builder.AddContent(406, "/");
					__builder.AddContent(407, attachment4.MaxHealth ?? attachment4.Health);
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		if (SideSchemes.Count == 0)
		{
			__builder.AddMarkupContent(408, "<div class=\"empty-section\">No side schemes</div>");
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(409, "\n\n        \n        ");
		__builder.OpenElement(410, "div");
		__builder.AddAttribute(411, "class", "minions-section");
		__builder.OpenElement(412, "h6");
		__builder.AddAttribute(413, "class", "section-title");
		__builder.AddContent(414, "Minions (");
		__builder.AddContent(415, Minions.Count);
		__builder.AddContent(416, ")");
		__builder.CloseElement();
		__builder.AddMarkupContent(417, "\n            ");
		__builder.OpenElement(418, "div");
		__builder.AddAttribute(419, "class", "minions-grid");
		foreach (MinionStateDto minion in Minions)
		{
			__builder.OpenElement(420, "div");
			__builder.AddAttribute(421, "class", "minion-wrapper");
			if (!string.IsNullOrEmpty(minion.ZoneLabel))
			{
				__builder.OpenElement(422, "div");
				__builder.AddAttribute(423, "class", "minion-zone-badge");
				__builder.AddAttribute(424, "title", "Attached to " + minion.ZoneLabel + ". In play and can be targeted");
				__builder.AddContent(425, minion.ZoneLabel);
				__builder.CloseElement();
			}
			__builder.OpenElement(426, "div");
			__builder.AddAttribute(427, "class", "minion-card " + (IsTargetable(minion.MinionId, minion.UniqueId) ? "targetable" : "") + " " + (IsTargeted(minion.MinionId, minion.UniqueId) ? "targeted" : ""));
			__builder.AddAttribute(428, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => HoverMinion(minion, e)));
			__builder.AddAttribute(429, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () => HoverEnd()));
			__builder.AddAttribute(430, "onclick", EventCallback.Factory.Create(this, (MouseEventArgs e) => ClickMinion(minion, e)));
			if (!string.IsNullOrEmpty(minion.ImageUrl))
			{
				__builder.OpenElement(431, "img");
				__builder.AddAttribute(432, "src", minion.ImageUrl);
				__builder.AddAttribute(433, "alt", minion.Name);
				__builder.AddAttribute(434, "class", "minion-image");
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(435, "div");
				__builder.AddAttribute(436, "class", "minion-fallback");
				__builder.OpenElement(437, "span");
				__builder.AddAttribute(438, "class", "minion-name");
				__builder.AddContent(439, minion.Name);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.OpenElement(440, "div");
			__builder.AddAttribute(441, "class", "minion-overlay");
			__builder.OpenElement(442, "span");
			__builder.AddAttribute(443, "class", "minion-health");
			__builder.AddAttribute(444, "title", "Hit points");
			__builder.OpenComponent<Icon>(445);
			__builder.AddComponentParameter(446, "Name", "heart");
			__builder.AddComponentParameter(447, "Size", RuntimeHelpers.TypeCheck(9));
			__builder.CloseComponent();
			__builder.AddContent(448, (minion.MaxHealth == int.MaxValue) ? "∞" : minion.Health.ToString());
			__builder.CloseElement();
			__builder.AddMarkupContent(449, "\n                                ");
			__builder.OpenElement(450, "span");
			__builder.AddAttribute(451, "class", "minion-scheme");
			__builder.AddAttribute(452, "title", "Scheme");
			__builder.OpenComponent<Icon>(453);
			__builder.AddComponentParameter(454, "Name", "crosshair");
			__builder.AddComponentParameter(455, "Size", RuntimeHelpers.TypeCheck(9));
			__builder.CloseComponent();
			__builder.AddContent(456, minion.Scheme);
			__builder.CloseElement();
			__builder.AddMarkupContent(457, "\n                                ");
			__builder.OpenElement(458, "span");
			__builder.AddAttribute(459, "class", "minion-attack");
			__builder.AddAttribute(460, "title", "Attack");
			__builder.OpenComponent<Icon>(461);
			__builder.AddComponentParameter(462, "Name", "swords");
			__builder.AddComponentParameter(463, "Size", RuntimeHelpers.TypeCheck(9));
			__builder.CloseComponent();
			__builder.AddContent(464, minion.Attack);
			__builder.CloseElement();
			if (minion.StunnedCount <= 0 && minion.ConfusedCount <= 0 && !minion.Tough && !minion.Weakened && !minion.Empowered && !minion.Cloaked && !minion.Dazed && minion.Retaliate <= 0 && minion.Threat <= 0)
			{
				List<string> activeKeywords2 = minion.ActiveKeywords;
				if (activeKeywords2 == null || activeKeywords2.Count <= 0)
				{
					goto IL_3e2d;
				}
			}
			__builder.OpenElement(465, "div");
			__builder.AddAttribute(466, "class", "minion-status-effects");
			if (minion.Threat > 0)
			{
				__builder.OpenComponent<StatusChip>(467);
				__builder.AddComponentParameter(468, "Type", "threat");
				__builder.AddComponentParameter(469, "Count", RuntimeHelpers.TypeCheck(minion.Threat));
				__builder.CloseComponent();
			}
			if (minion.StunnedCount > 0)
			{
				__builder.OpenComponent<StatusChip>(470);
				__builder.AddComponentParameter(471, "Type", "stunned");
				__builder.AddComponentParameter(472, "Count", RuntimeHelpers.TypeCheck(minion.StunnedCount));
				__builder.AddComponentParameter(473, "Active", RuntimeHelpers.TypeCheck(minion.Stunned));
				__builder.CloseComponent();
			}
			if (minion.ConfusedCount > 0)
			{
				__builder.OpenComponent<StatusChip>(474);
				__builder.AddComponentParameter(475, "Type", "confused");
				__builder.AddComponentParameter(476, "Count", RuntimeHelpers.TypeCheck(minion.ConfusedCount));
				__builder.AddComponentParameter(477, "Active", RuntimeHelpers.TypeCheck(minion.Confused));
				__builder.CloseComponent();
			}
			if (minion.Tough)
			{
				__builder.OpenComponent<StatusChip>(478);
				__builder.AddComponentParameter(479, "Type", "tough");
				__builder.AddComponentParameter(480, "Count", RuntimeHelpers.TypeCheck(minion.ToughCount));
				__builder.CloseComponent();
			}
			if (minion.Weakened)
			{
				__builder.OpenComponent<StatusChip>(481);
				__builder.AddComponentParameter(482, "Type", "weakened");
				__builder.CloseComponent();
			}
			if (minion.Empowered)
			{
				__builder.OpenComponent<StatusChip>(483);
				__builder.AddComponentParameter(484, "Type", "empowered");
				__builder.CloseComponent();
			}
			if (minion.Cloaked)
			{
				__builder.OpenComponent<StatusChip>(485);
				__builder.AddComponentParameter(486, "Type", "cloaked");
				__builder.CloseComponent();
			}
			if (minion.Dazed)
			{
				__builder.OpenComponent<StatusChip>(487);
				__builder.AddComponentParameter(488, "Type", "dazed");
				__builder.CloseComponent();
			}
			if (minion.Retaliate > 0)
			{
				__builder.OpenComponent<StatusChip>(489);
				__builder.AddComponentParameter(490, "Type", "retaliate");
				__builder.AddComponentParameter(491, "Count", RuntimeHelpers.TypeCheck(minion.Retaliate));
				__builder.CloseComponent();
			}
			__builder.OpenComponent<KeywordStrip>(492);
			__builder.AddComponentParameter(493, "Keywords", RuntimeHelpers.TypeCheck(minion.ActiveKeywords));
			__builder.AddComponentParameter(494, "MaxVisible", RuntimeHelpers.TypeCheck(4));
			__builder.CloseComponent();
			__builder.CloseElement();
			goto IL_3e2d;
			IL_3e2d:
			if (minion.AccelerationTokens > 0)
			{
				__builder.OpenComponent<TokenBadge>(495);
				__builder.AddComponentParameter(496, "Icon", "zap");
				__builder.AddComponentParameter(497, "Count", RuntimeHelpers.TypeCheck((int?)minion.AccelerationTokens));
				__builder.AddComponentParameter(498, "Variant", "acceleration");
				__builder.AddComponentParameter(499, "Tooltip", RuntimeHelpers.TypeCheck($"{minion.AccelerationTokens} acceleration token(s). Each adds threat to the main scheme during the villain phase"));
				__builder.CloseComponent();
			}
			if (minion.Tokens != null && minion.Tokens.Any((TokenDto t) => t.Count > 0))
			{
				__builder.OpenElement(500, "div");
				__builder.AddAttribute(501, "class", "minion-tokens");
				foreach (TokenDto item4 in minion.Tokens.Where((TokenDto t) => t.Count > 0))
				{
					__builder.OpenElement(502, "span");
					__builder.AddAttribute(503, "class", "token-badge " + GetTokenClass(item4.Type));
					__builder.AddAttribute(504, "title", $"{item4.Count} {item4.Type} counter(s)");
					__builder.OpenComponent<Icon>(505);
					__builder.AddComponentParameter(506, "Name", RuntimeHelpers.TypeCheck(GetTokenIconName(item4.Type)));
					__builder.AddComponentParameter(507, "Size", RuntimeHelpers.TypeCheck(11));
					__builder.CloseComponent();
					__builder.AddContent(508, " ");
					__builder.AddContent(509, item4.Count);
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			if (minion.BoostCardCount > 0)
			{
				__builder.OpenElement(510, "div");
				__builder.AddAttribute(511, "class", "minion-boost-tuck");
				__builder.AddAttribute(512, "title", $"{minion.BoostCardCount} facedown boost card(s), added to this minion's next attack or scheme");
				for (int num = 0; num < Math.Min(minion.BoostCardCount, 3); num++)
				{
					__builder.AddMarkupContent(513, "<span class=\"tuck-card\"></span>");
				}
				__builder.OpenElement(514, "span");
				__builder.AddAttribute(515, "class", "tuck-count");
				__builder.AddContent(516, minion.BoostCardCount);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			List<CardDto> attachments3 = minion.Attachments;
			if (attachments3 != null && attachments3.Count > 0)
			{
				__builder.OpenElement(517, "div");
				__builder.AddAttribute(518, "class", "minion-attachments");
				foreach (CardDto attachment5 in minion.Attachments)
				{
					__builder.OpenElement(519, "div");
					__builder.AddAttribute(520, "class", "attachment-card minion-attachment " + (attachment5.CanUseAbility ? "can-use-ability" : ""));
					__builder.AddAttribute(521, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => HoverAttachment(attachment5, e)));
					__builder.AddAttribute(522, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () => HoverEnd()));
					__builder.AddAttribute(523, "onclick", EventCallback.Factory.Create(this, (MouseEventArgs e) => ClickAttachment(attachment5, e)));
					__builder.AddAttribute(524, "title", attachment5.Name);
					if (!string.IsNullOrEmpty(attachment5.ImageUrl))
					{
						__builder.OpenElement(525, "img");
						__builder.AddAttribute(526, "src", attachment5.ImageUrl);
						__builder.AddAttribute(527, "alt", attachment5.Name);
						__builder.AddAttribute(528, "class", "attachment-image");
						__builder.CloseElement();
					}
					else
					{
						__builder.OpenElement(529, "span");
						__builder.AddAttribute(530, "class", "attachment-name");
						__builder.AddContent(531, attachment5.Name);
						__builder.CloseElement();
					}
					List<TokenDto> tokens2 = attachment5.Tokens;
					if (tokens2 != null && tokens2.Count > 0)
					{
						__builder.OpenElement(532, "div");
						__builder.AddAttribute(533, "class", "attachment-tokens");
						foreach (TokenDto token2 in attachment5.Tokens)
						{
							__builder.OpenElement(534, "span");
							__builder.AddAttribute(535, "class", "token-badge " + GetTokenClass(token2.Type));
							__builder.AddAttribute(536, "title", token2.Type);
							__builder.OpenComponent<Icon>(537);
							__builder.AddComponentParameter(538, "Name", RuntimeHelpers.TypeCheck(GetTokenIconName(token2.Type)));
							__builder.AddComponentParameter(539, "Size", RuntimeHelpers.TypeCheck(11));
							__builder.CloseComponent();
							__builder.AddContent(540, " ");
							__builder.AddContent(541, token2.Count);
							__builder.CloseElement();
						}
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		if (Minions.Count == 0)
		{
			__builder.AddMarkupContent(542, "<div class=\"empty-section\">No minions</div>");
		}
		__builder.CloseElement();
		__builder.CloseElement();
		if (Environments != null && Environments.Count > 0)
		{
			__builder.OpenElement(543, "div");
			__builder.AddAttribute(544, "class", "environments-section");
			__builder.OpenElement(545, "h6");
			__builder.AddAttribute(546, "class", "section-title");
			__builder.AddContent(547, "Environments (");
			__builder.AddContent(548, Environments.Count);
			__builder.AddContent(549, ")");
			__builder.CloseElement();
			__builder.AddMarkupContent(550, "\n                ");
			__builder.OpenElement(551, "div");
			__builder.AddAttribute(552, "class", "environments-grid");
			foreach (CardDto environment in Environments)
			{
				__builder.OpenElement(553, "div");
				__builder.AddAttribute(554, "class", "environment-card " + (environment.CanUseAbility ? "can-use-ability" : ""));
				__builder.AddAttribute(555, "title", string.IsNullOrEmpty(environment.OwnerName) ? null : (environment.Name + " (" + environment.OwnerName + "'s play area)"));
				__builder.AddAttribute(556, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => HoverCard(environment, e)));
				__builder.AddAttribute(557, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () => HoverEnd()));
				__builder.AddAttribute(558, "onclick", EventCallback.Factory.Create(this, (MouseEventArgs e) => ClickEnvironment(environment, e)));
				if (!string.IsNullOrEmpty(environment.ImageUrl))
				{
					__builder.OpenElement(559, "img");
					__builder.AddAttribute(560, "src", environment.ImageUrl);
					__builder.AddAttribute(561, "alt", environment.Name);
					__builder.AddAttribute(562, "class", "environment-image");
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(563, "div");
					__builder.AddAttribute(564, "class", "environment-fallback");
					__builder.OpenElement(565, "h6");
					__builder.AddContent(566, environment.Name);
					__builder.CloseElement();
					if (!string.IsNullOrEmpty(environment.AbilityText))
					{
						__builder.OpenElement(567, "small");
						__builder.AddContent(568, environment.AbilityText);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.OpenElement(569, "div");
				__builder.AddAttribute(570, "class", "environment-overlay");
				__builder.OpenElement(571, "span");
				__builder.AddAttribute(572, "class", "environment-name");
				__builder.AddContent(573, environment.Name);
				__builder.CloseElement();
				if (!environment.Ready)
				{
					__builder.AddMarkupContent(574, "<span class=\"exhausted-indicator\">EXHAUSTED</span>");
				}
				__builder.CloseElement();
				List<TokenDto> tokens3 = environment.Tokens;
				if (tokens3 != null && tokens3.Count > 0)
				{
					__builder.OpenElement(575, "div");
					__builder.AddAttribute(576, "class", "environment-tokens");
					foreach (TokenDto item5 in environment.Tokens.Where((TokenDto t) => t.Count > 0))
					{
						__builder.OpenElement(577, "span");
						__builder.AddAttribute(578, "class", "token-badge " + GetTokenClass(item5.Type));
						__builder.AddAttribute(579, "title", item5.Type);
						__builder.AddContent(580, item5.Count);
						__builder.AddContent(581, " ");
						__builder.AddContent(582, item5.Type);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				List<CardDto> attachedCards3 = environment.AttachedCards;
				if (attachedCards3 != null && attachedCards3.Count > 0)
				{
					__builder.OpenElement(583, "div");
					__builder.AddAttribute(584, "class", "environment-attachments");
					foreach (CardDto attachment6 in environment.AttachedCards)
					{
						__builder.OpenElement(585, "div");
						__builder.AddAttribute(586, "class", "attachment-card " + (attachment6.CanUseAbility ? "can-use-ability" : ""));
						__builder.AddAttribute(587, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => HoverCard(attachment6, e)));
						__builder.AddAttribute(588, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () => HoverEnd()));
						__builder.AddAttribute(589, "onclick", EventCallback.Factory.Create(this, (MouseEventArgs e) => ClickAttachment(attachment6, e)));
						__builder.AddAttribute(590, "title", string.IsNullOrEmpty(attachment6.OwnerName) ? attachment6.Name : (attachment6.Name + " (" + attachment6.OwnerName + "'s card)"));
						if (!string.IsNullOrEmpty(attachment6.ImageUrl))
						{
							__builder.OpenElement(591, "img");
							__builder.AddAttribute(592, "src", attachment6.ImageUrl);
							__builder.AddAttribute(593, "alt", attachment6.Name);
							__builder.AddAttribute(594, "class", "attachment-image");
							__builder.CloseElement();
						}
						else
						{
							__builder.OpenElement(595, "span");
							__builder.AddAttribute(596, "class", "attachment-name");
							__builder.AddContent(597, attachment6.Name);
							__builder.CloseElement();
						}
						List<TokenDto> tokens4 = attachment6.Tokens;
						if (tokens4 != null && tokens4.Count > 0)
						{
							__builder.OpenElement(598, "div");
							__builder.AddAttribute(599, "class", "attachment-tokens");
							foreach (TokenDto token3 in attachment6.Tokens)
							{
								__builder.OpenElement(600, "span");
								__builder.AddAttribute(601, "class", "token-badge " + GetTokenClass(token3.Type));
								__builder.AddAttribute(602, "title", token3.Type);
								__builder.OpenComponent<Icon>(603);
								__builder.AddComponentParameter(604, "Name", RuntimeHelpers.TypeCheck(GetTokenIconName(token3.Type)));
								__builder.AddComponentParameter(605, "Size", RuntimeHelpers.TypeCheck(11));
								__builder.CloseComponent();
								__builder.AddContent(606, " ");
								__builder.AddContent(607, token3.Count);
								__builder.CloseElement();
							}
							__builder.CloseElement();
						}
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
		}
		List<CardDto>? collection = Collection;
		if (collection != null && collection.Any())
		{
			__builder.OpenElement(608, "div");
			__builder.AddAttribute(609, "class", "collection-section");
			__builder.OpenElement(610, "h6");
			__builder.AddAttribute(611, "class", "section-title " + ((Collection.Count >= CollectionLimit - 1) ? "collection-critical" : ""));
			__builder.AddMarkupContent(612, "\n                    The Collection (");
			__builder.AddContent(613, Collection.Count);
			__builder.AddContent(614, " / ");
			__builder.AddContent(615, CollectionLimit);
			__builder.AddMarkupContent(616, ")\n");
			if (Collection.Count >= CollectionLimit - 1)
			{
				__builder.AddMarkupContent(617, "<span class=\"warning-badge\">DANGER!</span>");
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(618, "\n                ");
			__builder.OpenElement(619, "div");
			__builder.AddAttribute(620, "class", "collection-grid");
			foreach (CardDto card in Collection)
			{
				__builder.OpenElement(621, "div");
				__builder.AddAttribute(622, "class", "collection-card");
				__builder.AddAttribute(623, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => HoverCard(card, e)));
				__builder.AddAttribute(624, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () => HoverEnd()));
				if (!string.IsNullOrEmpty(card.ImageUrl))
				{
					__builder.OpenElement(625, "img");
					__builder.AddAttribute(626, "src", card.ImageUrl);
					__builder.AddAttribute(627, "alt", card.Name);
					__builder.AddAttribute(628, "class", "collection-image");
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(629, "div");
					__builder.AddAttribute(630, "class", "collection-fallback");
					__builder.OpenElement(631, "span");
					__builder.AddAttribute(632, "class", "collection-card-name");
					__builder.AddContent(633, card.Name);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.OpenElement(634, "div");
				__builder.AddAttribute(635, "class", "collection-overlay");
				__builder.OpenElement(636, "span");
				__builder.AddAttribute(637, "class", "collection-type");
				__builder.AddContent(638, card.Type);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(639, "\n                ");
			__builder.OpenElement(640, "div");
			__builder.AddAttribute(641, "class", "collection-warning");
			if (Collection.Count >= 4)
			{
				__builder.OpenElement(642, "span");
				__builder.AddAttribute(643, "class", "loss-imminent");
				__builder.OpenComponent<Icon>(644);
				__builder.AddComponentParameter(645, "Name", "alert-triangle");
				__builder.AddComponentParameter(646, "Size", RuntimeHelpers.TypeCheck(13));
				__builder.CloseComponent();
				__builder.AddContent(647, " One more card and you lose!");
				__builder.CloseElement();
			}
			else
			{
				__builder.AddMarkupContent(648, "<span class=\"loss-threshold\">5 cards = defeat</span>");
			}
			__builder.CloseElement();
			__builder.CloseElement();
		}
		List<CardDto>? obligations = Obligations;
		if (obligations != null && obligations.Any())
		{
			__builder.OpenElement(649, "div");
			__builder.AddAttribute(650, "class", "obligations-section");
			__builder.OpenElement(651, "h6");
			__builder.AddAttribute(652, "class", "section-title");
			__builder.AddContent(653, "Obligations (");
			__builder.AddContent(654, Obligations.Count);
			__builder.AddContent(655, ")");
			__builder.CloseElement();
			__builder.AddMarkupContent(656, "\n                ");
			__builder.OpenElement(657, "div");
			__builder.AddAttribute(658, "class", "obligations-grid");
			foreach (CardDto obligation in Obligations)
			{
				__builder.OpenElement(659, "div");
				__builder.AddAttribute(660, "class", "obligation-card-wrapper");
				__builder.OpenElement(661, "div");
				List<CardDto> attachedCards4 = obligation.AttachedCards;
				__builder.AddAttribute(662, "class", "obligation-card " + ((attachedCards4 != null && attachedCards4.Any()) ? "has-attached" : ""));
				__builder.AddAttribute(663, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => HoverCard(obligation, e)));
				__builder.AddAttribute(664, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () => HoverEnd()));
				__builder.AddAttribute(665, "onclick", EventCallback.Factory.Create(this, (MouseEventArgs e) => ClickObligation(obligation, e)));
				if (!string.IsNullOrEmpty(obligation.ImageUrl))
				{
					__builder.OpenElement(666, "img");
					__builder.AddAttribute(667, "src", obligation.ImageUrl);
					__builder.AddAttribute(668, "alt", obligation.Name);
					__builder.AddAttribute(669, "class", "obligation-image");
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(670, "div");
					__builder.AddAttribute(671, "class", "obligation-fallback");
					__builder.OpenElement(672, "span");
					__builder.AddAttribute(673, "class", "obligation-name");
					__builder.AddContent(674, obligation.Name);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.AddMarkupContent(675, "<div class=\"obligation-label\">OBLIGATION</div>");
				if (obligation.Threat > 0)
				{
					__builder.OpenElement(676, "div");
					__builder.AddAttribute(677, "class", "obligation-threat");
					__builder.AddAttribute(678, "title", $"{obligation.Threat} threat on {obligation.Name}");
					__builder.OpenComponent<Icon>(679);
					__builder.AddComponentParameter(680, "Name", "flag");
					__builder.AddComponentParameter(681, "Size", RuntimeHelpers.TypeCheck(10));
					__builder.CloseComponent();
					__builder.AddContent(682, obligation.Threat);
					__builder.CloseElement();
				}
				if (obligation.Tokens != null && obligation.Tokens.Any((TokenDto t) => t.Count > 0))
				{
					__builder.OpenElement(683, "div");
					__builder.AddAttribute(684, "class", "obligation-tokens");
					foreach (TokenDto item6 in obligation.Tokens.Where((TokenDto t) => t.Count > 0))
					{
						__builder.OpenElement(685, "span");
						__builder.AddAttribute(686, "class", "token-badge " + GetTokenClass(item6.Type));
						__builder.AddAttribute(687, "title", item6.Type);
						__builder.AddContent(688, item6.Count);
						__builder.AddContent(689, " ");
						__builder.AddContent(690, item6.Type);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				if (obligation.AttachedCards != null && obligation.AttachedCards.Any())
				{
					__builder.OpenElement(691, "div");
					__builder.AddAttribute(692, "class", "attached-cards-count");
					__builder.AddAttribute(693, "title", obligation.AttachedCards.Count + " attached: " + string.Join(", ", obligation.AttachedCards.Select((CardDto a) => a.Name)));
					__builder.AddContent(694, obligation.AttachedCards.Count);
					__builder.CloseElement();
				}
				__builder.CloseElement();
				if (obligation.AttachedCards != null && obligation.AttachedCards.Any())
				{
					__builder.OpenElement(695, "div");
					__builder.AddAttribute(696, "class", "attached-cards-stack");
					foreach (CardDto attached in obligation.AttachedCards)
					{
						__builder.OpenElement(697, "div");
						__builder.AddAttribute(698, "class", "attached-mini-card");
						__builder.AddAttribute(699, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => HoverCard(attached, e)));
						__builder.AddAttribute(700, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () => HoverEnd()));
						__builder.AddAttribute(701, "title", attached.Name);
						if (!string.IsNullOrEmpty(attached.ImageUrl))
						{
							__builder.OpenElement(702, "img");
							__builder.AddAttribute(703, "src", attached.ImageUrl);
							__builder.AddAttribute(704, "alt", attached.Name);
							__builder.AddAttribute(705, "class", "mini-card-image");
							__builder.CloseElement();
						}
						else
						{
							__builder.OpenElement(706, "div");
							__builder.AddAttribute(707, "class", "mini-card-fallback");
							string name = attached.Name;
							__builder.AddContent(708, (name != null && name.Length > 0) ? attached.Name.Substring(0, Math.Min(3, attached.Name.Length)) : "?");
							__builder.CloseElement();
						}
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.OpenElement(709, "div");
		__builder.AddAttribute(710, "class", "encounter-section");
		__builder.OpenElement(711, "div");
		__builder.AddAttribute(712, "class", "deck-info");
		__builder.OpenElement(713, "div");
		__builder.AddAttribute(714, "class", "deck encounter-deck " + (CanPeekEncounterTop ? "peek-active" : ""));
		__builder.AddAttribute(715, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnDeckClick.InvokeAsync("encounter")));
		__builder.AddAttribute(716, "style", "cursor: pointer;");
		__builder.AddAttribute(717, "title", CanPeekEncounterTop ? "Top encounter card is faceup (hover to zoom)" : "Click to view encounter deck");
		__builder.AddMarkupContent(718, "<span class=\"deck-label\">Deck</span>\n                    ");
		__builder.OpenElement(719, "span");
		__builder.AddAttribute(720, "class", "deck-count");
		__builder.AddContent(721, EncounterDeckCount);
		__builder.CloseElement();
		if (CanPeekEncounterTop && TopEncounterCard != null)
		{
			__builder.OpenElement(722, "div");
			__builder.AddAttribute(723, "class", "peek-overlay");
			__builder.AddAttribute(724, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => HoverPeekCard(e)));
			__builder.AddAttribute(725, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)HoverPeekEnd));
			__builder.AddEventStopPropagationAttribute(726, "onclick", value: true);
			__builder.AddAttribute(727, "onclick", EventCallback.Factory.Create(this, (MouseEventArgs e) => ClickPeekCard(e)));
			if (!string.IsNullOrEmpty(TopEncounterCard.ImageUrl))
			{
				__builder.OpenElement(728, "img");
				__builder.AddAttribute(729, "src", TopEncounterCard.ImageUrl);
				__builder.AddAttribute(730, "alt", TopEncounterCard.Name);
				__builder.AddAttribute(731, "class", "peek-image");
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(732, "div");
				__builder.AddAttribute(733, "class", "peek-fallback");
				__builder.AddContent(734, TopEncounterCard.Name);
				__builder.CloseElement();
			}
			__builder.AddMarkupContent(735, "<span class=\"peek-badge\" title=\"Top encounter card faceup\">\ud83d\udc41</span>");
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(736, "\n                ");
		__builder.OpenElement(737, "div");
		__builder.AddAttribute(738, "class", "deck discard-pile");
		__builder.AddAttribute(739, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnDeckClick.InvokeAsync("encounter-discard")));
		__builder.AddAttribute(740, "style", "cursor: pointer;");
		__builder.AddAttribute(741, "title", "Click to view encounter discard");
		__builder.AddMarkupContent(742, "<span class=\"deck-label\">Discard</span>\n                    ");
		__builder.OpenElement(743, "span");
		__builder.AddAttribute(744, "class", "deck-count");
		__builder.AddContent(745, EncounterDiscardCount);
		__builder.CloseElement();
		__builder.CloseElement();
		if (SetAsideCount > 0)
		{
			__builder.OpenElement(746, "div");
			__builder.AddAttribute(747, "class", "deck discard-pile");
			__builder.AddAttribute(748, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnDeckClick.InvokeAsync("set-aside")));
			__builder.AddAttribute(749, "style", "cursor: pointer;");
			__builder.AddAttribute(750, "title", "Click to view set-aside cards (nemesis set, villain stages, scenario cards)");
			__builder.AddMarkupContent(751, "<span class=\"deck-label\">Set aside</span>\n                        ");
			__builder.OpenElement(752, "span");
			__builder.AddAttribute(753, "class", "deck-count");
			__builder.AddContent(754, SetAsideCount);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		if (VictoryDisplayCount > 0)
		{
			__builder.OpenElement(755, "div");
			__builder.AddAttribute(756, "class", "deck discard-pile");
			__builder.AddAttribute(757, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnDeckClick.InvokeAsync("victory-display")));
			__builder.AddAttribute(758, "style", "cursor: pointer;");
			__builder.AddAttribute(759, "title", "Click to view the victory display (cards claimed via the Victory keyword)");
			__builder.AddMarkupContent(760, "<span class=\"deck-label\">Victory</span>\n                        ");
			__builder.OpenElement(761, "span");
			__builder.AddAttribute(762, "class", "deck-count");
			__builder.AddContent(763, VictoryDisplayCount);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		if (InfinityStoneDeckCount > 0 || InfinityStoneDiscardCount > 0)
		{
			__builder.OpenElement(764, "div");
			__builder.AddAttribute(765, "class", "deck");
			__builder.AddAttribute(766, "title", "Infinity Stones remaining in the deck");
			__builder.AddMarkupContent(767, "<span class=\"deck-label\">Stones</span>\n                        ");
			__builder.OpenElement(768, "span");
			__builder.AddAttribute(769, "class", "deck-count");
			__builder.AddContent(770, InfinityStoneDeckCount);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(771, "\n                    ");
			__builder.OpenElement(772, "div");
			__builder.AddAttribute(773, "class", "deck discard-pile");
			__builder.AddAttribute(774, "title", "Infinity Stones already resolved");
			__builder.AddMarkupContent(775, "<span class=\"deck-label\">Stones used</span>\n                        ");
			__builder.OpenElement(776, "span");
			__builder.AddAttribute(777, "class", "deck-count");
			__builder.AddContent(778, InfinityStoneDiscardCount);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		if (DealtEncounterCardsCount > 0)
		{
			__builder.OpenElement(779, "div");
			__builder.AddAttribute(780, "class", "dealt-encounters-indicator");
			__builder.AddAttribute(781, "title", DealtEncounterCardsCount + " encounter card(s) dealt to players");
			__builder.OpenComponent<Icon>(782);
			__builder.AddComponentParameter(783, "Name", "inbox");
			__builder.AddComponentParameter(784, "Size", RuntimeHelpers.TypeCheck(18));
			__builder.CloseComponent();
			__builder.AddMarkupContent(785, "\n                        ");
			__builder.AddMarkupContent(786, "<span class=\"dealt-label\">Dealt</span>\n                        ");
			__builder.OpenElement(787, "span");
			__builder.AddAttribute(788, "class", "dealt-count");
			__builder.AddContent(789, DealtEncounterCardsCount);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(790, "\n\n\n");
		__builder.AddMarkupContent(791, "<style>\n    .villain-area {\n        background: linear-gradient(180deg, rgba(218, 54, 51, 0.15) 0%, rgba(13, 17, 23, 0.95) 100%);\n        border: 1px solid rgba(218, 54, 51, 0.3);\n        border-radius: 10px;\n        /* Give the villain card breathing room from the red border so it\n         * stops looking like the art is bleeding into the panel edge. */\n        padding: 8px 14px;\n        margin-bottom: 4px;\n        min-height: 0;\n    }\n\n    .villain-grid {\n        display: grid;\n        /* Wider villain column for longer names (\"Green Goblin\", \"Mojo II\")\n         * and the extra row of stat icons. Bumped from 200px → 260px so the\n         * 96px villain thumb + stats fit without visually crowding into the\n         * main scheme slot.\n         * Col 3 is the side-scheme strip: side schemes sit to the RIGHT of the\n         * main scheme (player feedback — under the villain they got buried\n         * beneath villain attachments and were easy to miss). Col 1 is\n         * content-sized so villain attachments can sit beside the villain card\n         * (also feedback); .villain-section caps its own width, and the 260px\n         * floor stops the column collapsing under grid pressure (overflow:hidden\n         * was clipping the right edge of the villain's HP bar on narrow windows). */\n        grid-template-columns: minmax(260px, max-content) minmax(0, 380px) 1fr minmax(150px, max-content);\n        grid-template-rows: auto auto auto auto;\n        /* Was 16px — visually the villain and main-scheme slots still felt\n         * jammed together; 28px gives a clear gutter between the two dark\n         * featured-slot backgrounds. */\n        column-gap: 28px;\n        row-gap: 4px;\n        align-items: start;\n    }\n\n    /* Villain card with its attachments in a strip directly to its right\n     * (player feedback — stacked below they pushed everything else down).\n     * Width is capped so the auto grid column can't crowd the main scheme. */\n    .villain-section {\n        min-width: 0;\n        overflow: hidden;\n        display: flex;\n        gap: 8px;\n        align-items: stretch;\n        max-width: 400px;\n    }\n\n    .villain-section .featured-slot--villain {\n        /* Explicit width, NOT flex-basis: Firefox does not include a child's\n         * flex-basis in the parent's intrinsic (max-content) width, so with\n         * only a basis the section computed ~185px and overflow:hidden sliced\n         * the right side off the villain HP bar. An explicit width contributes\n         * to intrinsic sizing in every engine. */\n        flex: 0 0 auto;\n        width: 260px;\n        min-width: 0;\n    }\n\n    /* Multi-villain scenarios (e.g. The Four Horsemen) field 2-4 villains that\n       cannot fit in the single ~260px villain column — they used to clip and\n       overlap. Give them a full-width strip on row 1 and push every other\n       section down one row so each villain renders at full size. */\n    .multi-villain .villain-grid {\n        /* Col 3 is the deck rail. 120px fits one tile; the rail lays them out two per row\n         * (min 70px each + an 8px gap = 148px), so the second column of tiles hung over the\n         * panel edge and the Discard pile was sliced in half. */\n        grid-template-columns: 280px 1fr 160px;\n    }\n\n    .multi-villain.villain-area {\n        padding: 12px;\n    }\n\n    .multi-villain .villains-row {\n        grid-column: 1 / -1;\n        grid-row: 1;\n        flex-wrap: wrap;\n        gap: 14px;\n        justify-content: flex-start;\n    }\n\n    /* The single-villain layout hard-clips this section to its column; with the\n       full-width strip that clipping is what cut the extra villains off. */\n    .multi-villain .villain-section {\n        overflow: visible;\n    }\n\n    .multi-villain .scheme-section       { grid-column: 1 / 3; grid-row: 2; }\n    .multi-villain .encounter-section    { grid-column: 3;     grid-row: 2; }\n    .multi-villain .side-schemes-section { grid-column: 1 / 2; grid-row: 3; }\n    .multi-villain .minions-section      { grid-column: 2;     grid-row: 3; }\n    .multi-villain .environments-section { grid-column: 3;     grid-row: 3; }\n    .multi-villain .obligations-section  { grid-column: 1 / 4; grid-row: 4; }\n\n    .villains-row {\n        grid-column: 1;\n        grid-row: 1;\n        display: flex;\n        gap: 8px;\n    }\n\n    .villain-section {\n    }\n\n    /* Only applied in multi-villain mode (see markup). Size each card to the\n       villain art's natural width and let the row wrap, instead of squeezing\n       every villain into one shared flex column. */\n    .villain-pair {\n        display: flex;\n        flex-direction: column;\n        align-items: stretch;\n        position: relative;\n        flex: 0 0 auto;\n        width: clamp(230px, 22vw, 290px);\n    }\n\n    /* Float the \"Active\" badge over the active villain's top edge so it doesn't\n       shove that card down out of line with the rest of the row. */\n    .multi-villain .active-badge {\n        position: absolute;\n        top: -9px;\n        left: 50%;\n        transform: translateX(-50%);\n        margin: 0;\n        z-index: 3;\n    }\n\n    .active-badge {\n        font-size: 0.65rem;\n        font-weight: 700;\n        text-transform: uppercase;\n        letter-spacing: 0.08em;\n        color: #f0883e;\n        background: rgba(240, 136, 62, 0.15);\n        border: 1px solid rgba(240, 136, 62, 0.4);\n        border-radius: 8px;\n        padding: 2px 10px;\n        margin-bottom: 4px;\n    }\n\n    .inactive-villain {\n        opacity: 0.75;\n    }\n\n    .active-villain-badge {\n        display: inline-flex;\n        align-items: center;\n        gap: 4px;\n        margin-left: 8px;\n        padding: 1px 7px;\n        border-radius: 10px;\n        font-size: 0.62rem;\n        font-weight: 700;\n        letter-spacing: 0.04em;\n        white-space: nowrap;\n        color: var(--text-primary);\n        background: var(--surface-hover, rgba(255, 255, 255, 0.12));\n        border: 1px solid var(--border-prominent, rgba(255, 255, 255, 0.35));\n    }\n\n    .active-villain-badge.is-later {\n        color: var(--text-secondary, rgba(255, 255, 255, 0.7));\n        background: transparent;\n    }\n\n    .scheme-section {\n        grid-column: 2;\n        grid-row: 1;\n        /* 450px → 380px (player feedback): the threat slot dominated the row;\n         * slimming it frees space for the side-scheme strip. */\n        max-width: 380px;\n    }\n\n    /* Slimmer threat bar on the main scheme (player feedback) — the villain's\n     * HP bar keeps the full 16px height; the scheme reads fine at 11px. */\n    .scheme-section .featured-slot__hp {\n        height: 11px;\n        border-radius: 6px;\n    }\n\n    .scheme-section .featured-slot__hp-text {\n        font-size: var(--fs-10, 10px);\n    }\n\n    /* The deck rail spans rows 1-2 rather than sitting in row 1. Row heights are set by\n     * the tallest item in the row, so a scenario that stacks extra piles here (Thanos adds\n     * Stones and Stones used on top of Deck / Discard / Set aside / Victory) made row 1 as\n     * tall as the whole rail and dropped the minions row hundreds of pixels down the page,\n     * below an empty gap. Spanning lets the rail borrow row 2's height instead. */\n    .encounter-section {\n        grid-column: 4;\n        grid-row: 1 / span 2;\n    }\n\n    /* To the right of the main scheme, same row — always visible next to the\n     * threat that matters, never buried under villain attachments. Pushed all\n     * the way right so it hugs the encounter deck (player feedback). */\n    .side-schemes-section {\n        grid-column: 3;\n        grid-row: 1;\n        min-width: 0;\n        justify-self: end;\n        text-align: right;\n    }\n\n    .side-schemes-section .side-schemes-grid {\n        justify-content: flex-end;\n    }\n\n    /* The wide middle columns, directly under the villain row. */\n    .minions-section {\n        grid-column: 2 / 4;\n        grid-row: 2;\n        min-width: 0;\n    }\n\n    /* Under the minions, in the wide middle column - the right column is the deck rail's\n     * now that it spans two rows. */\n    .environments-section {\n        grid-column: 2 / 4;\n        grid-row: 3;\n        min-width: 0;\n    }\n\n    .obligations-section {\n        grid-column: 1 / 4;\n        grid-row: 4;\n        margin-top: 4px;\n    }\n\n    .obligations-grid {\n        display: flex;\n        flex-wrap: wrap;\n        gap: 8px;\n    }\n\n    .obligation-card {\n        width: var(--board-card-w, 68px);\n        height: var(--board-card-h, 96px);\n        border-radius: 6px;\n        overflow: hidden;\n        position: relative;\n        cursor: pointer;\n        border: 2px solid var(--color-purple);\n        background: linear-gradient(135deg, #2d1f3d 0%, #1a1a2e 100%);\n        transition: transform 0.2s, box-shadow 0.2s;\n    }\n\n    .obligation-card:hover {\n        transform: scale(1.1);\n        box-shadow: 0 4px 15px rgba(163, 113, 247, 0.5);\n    }\n\n    .obligation-image {\n        width: 100%;\n        height: 100%;\n        object-fit: cover;\n    }\n\n    .obligation-fallback {\n        height: 100%;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        padding: 8px;\n        text-align: center;\n    }\n\n    .obligation-name {\n        color: var(--color-purple);\n        font-size: 0.7rem;\n        font-weight: bold;\n    }\n\n    .obligation-tokens {\n        position: absolute;\n        top: 4px;\n        left: 4px;\n        display: flex;\n        flex-wrap: wrap;\n        gap: 4px;\n        z-index: 10;\n    }\n\n    /* Sits above the OBLIGATION strip at the card's foot, top-right of the art. */\n    .obligation-threat {\n        position: absolute;\n        top: 3px;\n        right: 3px;\n        display: inline-flex;\n        align-items: center;\n        gap: 2px;\n        padding: 1px 5px;\n        border-radius: 8px;\n        background: rgba(13, 17, 23, 0.9);\n        border: 1px solid var(--threat, #c77dff);\n        color: var(--threat, #c77dff);\n        font-size: 0.65rem;\n        font-weight: bold;\n        z-index: 3;\n    }\n\n    .obligation-label {\n        position: absolute;\n        bottom: 0;\n        left: 0;\n        right: 0;\n        background: rgba(163, 113, 247, 0.9);\n        color: white;\n        font-size: 0.55rem;\n        font-weight: bold;\n        text-align: center;\n        padding: 2px;\n        letter-spacing: 0.5px;\n    }\n\n    .obligation-card-wrapper {\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        gap: 3px;\n    }\n\n    .obligation-card-wrapper .attached-cards-stack {\n        display: flex;\n        flex-wrap: wrap;\n        gap: 2px;\n        justify-content: center;\n        max-width: 96px;\n    }\n\n    .obligation-card-wrapper .attached-mini-card {\n        width: 32px;\n        height: 44px;\n        border-radius: 4px;\n        overflow: hidden;\n        border: 1px solid var(--color-purple);\n        background: #1a1a2e;\n        cursor: pointer;\n    }\n\n    .obligation-card-wrapper .attached-mini-card:hover {\n        transform: scale(1.15);\n        box-shadow: 0 2px 8px rgba(163, 113, 247, 0.5);\n    }\n\n    .obligation-card-wrapper .mini-card-image {\n        width: 100%;\n        height: 100%;\n        object-fit: cover;\n    }\n\n    .obligation-card-wrapper .mini-card-fallback {\n        height: 100%;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        color: var(--color-purple);\n        font-size: 0.55rem;\n        font-weight: bold;\n    }\n\n    .obligation-card.has-attached {\n        border-color: #d4a3ff;\n        box-shadow: 0 0 6px rgba(212, 163, 255, 0.4);\n    }\n\n    .obligation-card .attached-cards-count {\n        position: absolute;\n        top: 2px;\n        right: 2px;\n        background: var(--color-purple);\n        color: white;\n        font-size: 0.6rem;\n        font-weight: bold;\n        border-radius: 50%;\n        width: 16px;\n        height: 16px;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        z-index: 2;\n    }\n\n    .section-title {\n        color: var(--text-secondary);\n        font-size: 0.7rem;\n        margin: 0 0 3px 0;\n        text-transform: uppercase;\n        letter-spacing: 0.5px;\n    }\n\n    .villain-card {\n        width: 175px;\n        /* Scale art with viewport — caps so short browsers still fit env underneath */\n        height: clamp(150px, 21vh, 220px);\n        border-radius: 10px;\n        overflow: hidden;\n        position: relative;\n        cursor: pointer;\n        border: 2px solid var(--health-villain);\n        transition: transform 0.2s, box-shadow 0.2s;\n    }\n\n    .villain-card:hover {\n        transform: scale(1.05);\n        box-shadow: 0 8px 30px rgba(218, 54, 51, 0.4);\n    }\n\n    .villain-image {\n        width: 100%;\n        height: 100%;\n        object-fit: cover;\n    }\n\n    .villain-fallback {\n        height: 100%;\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        justify-content: center;\n        background: linear-gradient(135deg, #2d1f1f 0%, var(--surface-base) 100%);\n        padding: 16px;\n        text-align: center;\n    }\n\n    .villain-fallback h4 {\n        color: var(--color-danger);\n        margin-bottom: 8px;\n    }\n\n    .stage-badge {\n        background: var(--health-villain);\n        padding: 4px 12px;\n        border-radius: 12px;\n        font-size: 0.75rem;\n        color: white;\n    }\n\n    .villain-overlay {\n        position: absolute;\n        bottom: 0;\n        left: 0;\n        right: 0;\n        background: linear-gradient(to top, rgba(0,0,0,0.9) 0%, transparent 100%);\n        padding: 40px 8px 8px;\n        pointer-events: none; /* Ensure overlay doesn't block interactions */\n    }\n    \n    .villain-overlay > * {\n        pointer-events: auto; /* But allow interactions with overlay content */\n    }\n\n    .health-bar, .threat-bar {\n        height: 20px;\n        background: var(--surface-input);\n        border-radius: 10px;\n        overflow: hidden;\n        position: relative;\n        margin-bottom: 6px;\n    }\n\n    .health-fill {\n        height: 100%;\n        background: linear-gradient(90deg, var(--health-villain) 0%, var(--color-danger) 100%);\n        transition: width 0.3s;\n    }\n\n    .threat-fill {\n        height: 100%;\n        background: linear-gradient(90deg, #8a4ec0 0%, var(--threat) 100%);\n        transition: width var(--dur-slow) var(--ease-out);\n        box-shadow: 0 0 6px var(--threat-glow);\n    }\n\n    .health-text, .threat-text {\n        position: absolute;\n        top: 50%;\n        left: 50%;\n        transform: translate(-50%, -50%);\n        font-size: 0.75rem;\n        font-weight: bold;\n        color: white;\n        text-shadow: 0 1px 2px rgba(0,0,0,0.5);\n    }\n\n    .villain-stats {\n        display: flex;\n        justify-content: center;\n        gap: 12px;\n    }\n\n    .stat {\n        font-size: 0.85rem;\n        color: white;\n        display: inline-flex;\n        align-items: center;\n        gap: 4px;\n    }\n\n    /* Hotfix: Phase 2's villain-overlay-row ate the entire villain card\n     * on mobile (72px ring + flex stats column = full card height). Reverted\n     * the structural change; only keeping the stat-color tint. */\n    .villain-stats .stat.scheme { color: var(--threat); }\n    .villain-stats .stat.attack { color: var(--health-villain); }\n\n    .status-effects {\n        display: flex;\n        justify-content: center;\n        gap: 6px;\n        margin-top: 6px;\n        position: relative;\n        z-index: 1;\n    }\n\n    .status {\n        padding: 4px 12px;\n        border-radius: 6px;\n        font-size: 0.8rem;\n        font-weight: bold;\n        letter-spacing: 0.5px;\n        text-transform: uppercase;\n        color: #fff;\n        text-shadow: 0 1px 2px rgba(0,0,0,0.3);\n        box-shadow: 0 2px 4px rgba(0,0,0,0.3);\n        animation: statusPulse 2s ease-in-out infinite;\n    }\n\n    @keyframes statusPulse {\n        0%, 100% { opacity: 1; }\n        50% { opacity: 0.8; }\n    }\n\n    .status.stunned { background: #2563eb; border: 1px solid #60a5fa; }\n    .status.confused { background: #7c3aed; border: 1px solid #a78bfa; }\n    .status.tough { background: #16a34a; border: 1px solid #4ade80; }\n    .status.weakened { background: #b91c1c; border: 1px solid var(--color-danger); }\n    .status.empowered { background: #b45309; border: 1px solid var(--color-warning); }\n\n    .acceleration-display {\n        position: absolute;\n        top: 8px;\n        left: 8px;\n        display: flex;\n        flex-direction: column;\n        align-items: flex-start;\n        gap: 4px;\n        z-index: 10;\n    }\n\n    .acceleration-badge {\n        background: var(--color-danger);\n        color: white;\n        padding: 6px 12px;\n        border-radius: 12px;\n        font-weight: bold;\n        font-size: 1rem;\n        box-shadow: 0 2px 12px rgba(248, 81, 73, 0.7);\n        display: flex;\n        align-items: center;\n        gap: 5px;\n        animation: pulse-glow 2s ease-in-out infinite;\n    }\n\n    .total-acceleration {\n        background: rgba(248, 81, 73, 0.95);\n        color: white;\n        padding: 4px 10px;\n        border-radius: 8px;\n        font-size: 0.85rem;\n        font-weight: bold;\n        display: flex;\n        align-items: center;\n        gap: 4px;\n        box-shadow: 0 2px 10px rgba(248, 81, 73, 0.6);\n    }\n\n    @keyframes pulse-glow {\n        0%, 100% {\n            box-shadow: 0 2px 12px rgba(248, 81, 73, 0.7);\n        }\n        50% {\n            box-shadow: 0 2px 20px rgba(248, 81, 73, 1.0);\n        }\n    }\n\n    .accel-label {\n        opacity: 0.9;\n        font-size: 0.8rem;\n    }\n\n    .accel-total {\n        font-weight: bold;\n        font-size: 1rem;\n    }\n\n    /* Villain Attachments (like Webbed Up) */\n    .villain-attachments {\n        /* Vertical strip beside the villain card; wraps into extra columns\n         * when there are more attachments than the card is tall. */\n        display: flex;\n        flex-direction: column;\n        flex-wrap: wrap;\n        align-content: flex-start;\n        gap: 4px;\n        max-height: 100%;\n    }\n\n    /* Multi-villain cards stack vertically (.villain-pair is a column), so\n     * their attachments keep the original below-the-card row layout. */\n    .villain-pair .villain-attachments {\n        flex-direction: row;\n        margin-top: 8px;\n        max-height: none;\n    }\n\n    .attachment-card {\n        width: 50px;\n        height: 70px;\n        border-radius: 4px;\n        overflow: visible;\n        border: 2px solid var(--color-success);\n        background: linear-gradient(135deg, #1f2d1f 0%, var(--surface-base) 100%);\n        cursor: pointer;\n        transition: transform 0.2s, box-shadow 0.2s;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        position: relative;\n    }\n\n    .attachment-card:hover {\n        transform: scale(1.15);\n        box-shadow: 0 4px 12px rgba(63, 185, 80, 0.5);\n    }\n\n    .attachment-card.can-use-ability {\n        border-color: var(--marvel-gold);\n        box-shadow: 0 0 6px rgba(255, 215, 0, 0.7);\n        animation: scheme-ability-pulse 2s ease-in-out infinite;\n    }\n\n    .attachment-card.can-use-ability:hover {\n        border-color: #ffec00;\n        box-shadow: 0 0 10px rgba(255, 215, 0, 0.9);\n    }\n\n    .attachment-image {\n        width: 100%;\n        height: 100%;\n        object-fit: cover;\n    }\n\n    .attachment-name {\n        color: var(--color-success);\n        font-size: 0.5rem;\n        text-align: center;\n        padding: 2px;\n        word-break: break-word;\n    }\n\n    .attachment-tokens {\n        position: absolute;\n        bottom: 2px;\n        left: 50%;\n        transform: translateX(-50%);\n        display: flex;\n        gap: 2px;\n    }\n\n    .token-badge {\n        font-size: 0.6rem;\n        padding: 1px 3px;\n        border-radius: 3px;\n        background: rgba(0, 0, 0, 0.8);\n        color: white;\n        font-weight: bold;\n        white-space: nowrap;\n    }\n\n    .token-damage {\n        background: rgba(218, 54, 51, 0.9);\n        border: 1px solid var(--health-villain);\n    }\n\n    .token-threat {\n        background: rgba(255, 193, 7, 0.9);\n        border: 1px solid var(--color-warning);\n        color: black;\n    }\n\n    .token-acceleration {\n        background: rgba(201, 108, 255, 0.9);\n        border: 1px solid #c96cff;\n    }\n\n    .token-default {\n        background: rgba(100, 100, 100, 0.9);\n        border: 1px solid #666;\n    }\n\n    .token-barrage {\n        background: rgba(255, 69, 0, 0.9);\n        border: 1px solid #ff4500;\n    }\n\n    /* Scheme Cards */\n    .scheme-card {\n        border-radius: 8px;\n        overflow: hidden;\n        position: relative;\n        cursor: pointer;\n        transition: transform 0.2s, box-shadow 0.2s;\n    }\n\n    .scheme-card:hover {\n        transform: scale(1.05);\n    }\n\n    .main-scheme {\n        height: 115px;\n        border: 2px solid var(--aspect-justice);\n        background: #1a1a2e;\n    }\n\n    .main-scheme:hover {\n        box-shadow: 0 6px 20px rgba(210, 153, 34, 0.4);\n    }\n\n    .main-scheme.can-use-ability {\n        border-color: var(--marvel-gold);\n        box-shadow: 0 0 8px rgba(255, 215, 0, 0.5);\n        animation: scheme-ability-pulse 2s ease-in-out infinite;\n    }\n\n    .main-scheme.can-use-ability:hover {\n        border-color: #ffec00;\n        box-shadow: 0 0 12px rgba(255, 215, 0, 0.8);\n    }\n\n    @keyframes scheme-ability-pulse {\n        0%, 100% { box-shadow: 0 0 8px rgba(255, 215, 0, 0.5); }\n        50% { box-shadow: 0 0 16px rgba(255, 215, 0, 0.8); }\n    }\n\n    .main-scheme .scheme-image {\n        object-fit: contain;\n        background: #1a1a2e;\n    }\n\n    .scheme-attachments {\n        display: flex;\n        gap: 4px;\n        margin-top: 4px;\n    }\n\n    .scheme-attachment-card {\n        width: 50px;\n        height: 70px;\n        border-radius: 4px;\n        overflow: hidden;\n        border: 1px solid var(--border-default);\n        cursor: pointer;\n        /* Anchors .scheme-attachment-hp, which sits inside the clipped card bounds. */\n        position: relative;\n    }\n\n    /* Remaining health for a character parked on a scheme (Robert Kelly on Find the\n       Senator, Odin on Hall of Nastrond). These are lose-the-game-if-they-die characters,\n       so the count has to be readable without opening the card. */\n    .scheme-attachment-hp {\n        position: absolute;\n        left: 0;\n        right: 0;\n        bottom: 0;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        gap: 2px;\n        padding: 1px 0;\n        font-size: 9px;\n        font-weight: 700;\n        line-height: 1.2;\n        color: #fff;\n        background: rgba(0, 0, 0, 0.8);\n    }\n\n    .scheme-attachment-hp.hurt {\n        color: var(--color-danger);\n        background: rgba(0, 0, 0, 0.88);\n    }\n\n    .scheme-attachment-card.can-use-ability {\n        border-color: var(--marvel-gold);\n        box-shadow: 0 0 6px rgba(255, 215, 0, 0.7);\n        animation: scheme-ability-pulse 2s ease-in-out infinite;\n    }\n\n    .scheme-attachment-card.can-use-ability:hover {\n        border-color: #ffec00;\n        box-shadow: 0 0 10px rgba(255, 215, 0, 0.9);\n    }\n\n    .scheme-attachment-image {\n        width: 100%;\n        height: 100%;\n        object-fit: cover;\n    }\n\n    .scheme-attachment-name {\n        font-size: 0.6rem;\n        color: var(--text-secondary);\n        padding: 2px;\n        display: block;\n        text-align: center;\n    }\n\n    .side-scheme {\n        height: 80px;\n        border: 2px solid var(--color-info);\n    }\n\n    .side-scheme:hover {\n        box-shadow: 0 4px 15px rgba(88, 166, 255, 0.4);\n    }\n\n    .scheme-image {\n        width: 100%;\n        height: 100%;\n        object-fit: cover;\n    }\n\n    .scheme-fallback {\n        height: 100%;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        background: linear-gradient(135deg, #2d2a1f 0%, var(--surface-base) 100%);\n        padding: 8px;\n    }\n\n    .scheme-name {\n        color: var(--aspect-justice);\n        font-weight: bold;\n        font-size: 0.85rem;\n        text-align: center;\n    }\n\n    .scheme-overlay {\n        position: absolute;\n        bottom: 0;\n        left: 0;\n        right: 0;\n        padding: 8px;\n        background: linear-gradient(to top, rgba(0,0,0,0.9) 0%, transparent 100%);\n    }\n\n    .scheme-tokens {\n        display: flex;\n        flex-wrap: wrap;\n        gap: 4px;\n        margin-top: 4px;\n        justify-content: center;\n    }\n\n    /* Hotfix: dropped Phase 2's scheme-overlay-row (threat ring +\n     * tokens flex row) — reverted to the linear threat-bar below. */\n\n    .token-badge {\n        background: rgba(75, 139, 190, 0.9);\n        color: white;\n        padding: 2px 6px;\n        border-radius: 6px;\n        font-size: 0.65rem;\n        font-weight: bold;\n        box-shadow: 0 2px 4px rgba(0,0,0,0.3);\n    }\n\n    .token-badge.delay {\n        background: rgba(255, 165, 0, 0.9);\n        color: #000;\n    }\n\n    .threat-badge {\n        position: absolute;\n        bottom: 4px;\n        right: 4px;\n        background: rgba(0,0,0,0.8);\n        color: var(--aspect-justice);\n        padding: 2px 8px;\n        border-radius: 8px;\n        font-size: 0.75rem;\n        font-weight: bold;\n    }\n\n    .accel-icons-badge {\n        position: absolute;\n        top: 4px;\n        left: 4px;\n        background: rgba(248, 81, 73, 0.9);\n        color: white;\n        padding: 2px 6px;\n        border-radius: 6px;\n        font-size: 0.65rem;\n        font-weight: bold;\n        box-shadow: 0 2px 4px rgba(0,0,0,0.3);\n    }\n\n    .crisis-badge {\n        position: absolute;\n        top: 4px;\n        right: 4px;\n        background: rgba(163, 113, 247, 0.9);\n        color: white;\n        padding: 2px 6px;\n        border-radius: 6px;\n        font-size: 0.55rem;\n        font-weight: bold;\n        letter-spacing: 0.5px;\n        box-shadow: 0 2px 4px rgba(0,0,0,0.3);\n    }\n\n    .side-schemes-grid {\n        display: flex;\n        flex-wrap: wrap;\n        gap: 8px;\n    }\n\n    /* Scheme Attachments (e.g., Mockingbird attached to Marked for Death) */\n    .scheme-attachments {\n        display: flex;\n        flex-wrap: wrap;\n        gap: 4px;\n        margin-top: 4px;\n        margin-left: 8px;\n    }\n\n    .scheme-attachment-card {\n        width: 50px;\n        height: 70px;\n        border-radius: 4px;\n        overflow: hidden;\n        cursor: pointer;\n        border: 2px solid var(--color-info);\n        transition: transform 0.2s, box-shadow 0.2s;\n        background: #1a1a2e;\n        /* Repeated from the main-scheme rule above: this later block re-declares the same\n           class, and losing the anchor here would drop the HP badge out of the card. */\n        position: relative;\n    }\n\n    .scheme-attachment-card:hover {\n        transform: scale(1.3);\n        box-shadow: 0 4px 12px rgba(88, 166, 255, 0.5);\n        z-index: 10;\n    }\n\n    .scheme-attachment-image {\n        width: 100%;\n        height: 100%;\n        object-fit: cover;\n    }\n\n    .scheme-attachment-name {\n        color: var(--color-info);\n        font-size: 8px;\n        font-weight: bold;\n        text-align: center;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        height: 100%;\n        padding: 2px;\n    }\n\n    /* Minion Cards */\n    .minions-grid {\n        display: flex;\n        flex-wrap: wrap;\n        gap: 8px;\n    }\n    \n    /* Environment Cards — no margin-top, env now lives in row 2 alongside minions */\n    .environments-section {\n        margin-top: 0;\n    }\n    \n    .environments-grid {\n        display: flex;\n        flex-wrap: wrap;\n        gap: 8px;\n    }\n    \n    .environment-card {\n        width: calc(var(--board-card-w, 68px) * 0.88);\n        min-height: calc(var(--board-card-w, 68px) * 1.15);\n        border-radius: 6px;\n        overflow: visible;\n        cursor: pointer;\n        position: relative;\n        border: 2px solid #333;\n        background: var(--surface-base);\n        transition: all 0.2s ease;\n        display: flex;\n        flex-direction: column;\n    }\n    \n    .environment-card:hover {\n        transform: translateY(-2px);\n        border-color: var(--color-info);\n        box-shadow: 0 4px 12px rgba(88, 166, 255, 0.3);\n    }\n\n    .environment-card.can-use-ability {\n        border-color: var(--marvel-gold);\n        box-shadow: 0 0 8px rgba(255, 215, 0, 0.5);\n        animation: environment-ability-pulse 2s ease-in-out infinite;\n    }\n\n    .environment-card.can-use-ability:hover {\n        border-color: #ffec00;\n        box-shadow: 0 0 12px rgba(255, 215, 0, 0.8);\n    }\n\n    @keyframes environment-ability-pulse {\n        0%, 100% { box-shadow: 0 0 8px rgba(255, 215, 0, 0.5); }\n        50% { box-shadow: 0 0 16px rgba(255, 215, 0, 0.8); }\n    }\n    \n    .environment-image {\n        width: 100%;\n        height: 78px;\n        object-fit: cover;\n    }\n    \n    .environment-fallback {\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        justify-content: center;\n        height: 100%;\n        padding: 8px;\n        text-align: center;\n    }\n    \n    .environment-overlay {\n        position: absolute;\n        bottom: 0;\n        left: 0;\n        right: 0;\n        background: linear-gradient(to top, rgba(0,0,0,0.9), transparent);\n        color: white;\n        padding: 4px;\n        font-size: 9px;\n        text-align: center;\n    }\n    \n    .environment-name {\n        font-weight: 500;\n    }\n    \n    .exhausted-indicator {\n        display: block;\n        background: var(--color-danger);\n        color: white;\n        font-size: 8px;\n        padding: 2px 4px;\n        border-radius: 3px;\n        margin-top: 2px;\n    }\n\n    .environment-tokens {\n        position: absolute;\n        top: 4px;\n        left: 4px;\n        display: flex;\n        flex-wrap: wrap;\n        gap: 4px;\n        z-index: 10;\n    }\n\n    .environment-attachments {\n        display: flex;\n        flex-wrap: wrap;\n        gap: 4px;\n        margin-top: 4px;\n    }\n\n    .minion-card {\n        width: var(--minion-card-w, var(--board-card-w, 68px));\n        height: calc(var(--minion-card-w, var(--board-card-w, 68px)) * 1.353);\n        border-radius: 8px;\n        overflow: hidden;\n        position: relative;\n        z-index: 1; /* sits in front of the tucked facedown-boost slivers */\n        cursor: pointer;\n        border: 2px solid var(--health-villain);\n        transition: transform 0.2s, box-shadow 0.2s;\n    }\n\n    .minion-card:hover {\n        transform: scale(1.1);\n        box-shadow: 0 4px 15px rgba(218, 54, 51, 0.4);\n    }\n\n    .minion-image {\n        width: 100%;\n        height: 100%;\n        object-fit: cover;\n    }\n\n    .minion-fallback {\n        height: 100%;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        background: linear-gradient(135deg, #2d1f1f 0%, var(--surface-base) 100%);\n        padding: 4px;\n    }\n\n    .minion-name {\n        color: var(--color-danger);\n        font-size: 0.8rem;\n        font-weight: bold;\n        text-align: center;\n    }\n\n    .minion-overlay {\n        position: absolute;\n        bottom: 0;\n        left: 0;\n        right: 0;\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        padding: 3px 5px;\n        background: rgba(0,0,0,0.85);\n        font-size: 0.65rem;\n        font-weight: 600;\n        line-height: 1;\n        flex-wrap: wrap;\n    }\n\n    .minion-overlay > span {\n        display: inline-flex;\n        align-items: center;\n        gap: 2px;\n        white-space: nowrap;\n    }\n\n    .minion-health { color: var(--color-danger); }\n    .minion-scheme { color: var(--threat); }\n    .minion-attack { color: var(--color-warning); }\n\n    .minion-status-effects {\n        /* In-flow second row inside the bottom overlay bar (which wraps) — absolute\n           positioning here overlapped the health/attack numbers. */\n        flex-basis: 100%;\n        display: flex;\n        justify-content: center;\n        flex-wrap: wrap;\n        gap: 3px;\n        margin-top: 3px;\n    }\n\n    .minion-status-effects .status {\n        padding: 2px 6px;\n        border-radius: 4px;\n        font-size: 0.6rem;\n        font-weight: bold;\n        min-width: 18px;\n        text-align: center;\n        animation: statusPulse 2s ease-in-out infinite;\n    }\n\n    /* Counters on the minion itself (Spot portals, Stilt-Man height). Same in-flow\n       wrapped row as the status chips so they never cover the health/attack numbers. */\n    .minion-tokens {\n        flex-basis: 100%;\n        display: flex;\n        justify-content: center;\n        flex-wrap: wrap;\n        gap: 3px;\n        margin-top: 3px;\n    }\n\n    /* Minion wrapper for attachments */\n    .minion-wrapper {\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        gap: 4px;\n        position: relative; /* anchor for the tucked facedown-boost slivers */\n    }\n\n    .minion-zone-badge {\n        font-size: 9px;\n        line-height: 1;\n        padding: 3px 6px;\n        border-radius: 8px;\n        background: rgba(80, 60, 140, 0.9);\n        border: 1px solid rgba(170, 150, 230, 0.6);\n        color: #e8e2ff;\n        white-space: nowrap;\n        max-width: 96px;\n        overflow: hidden;\n        text-overflow: ellipsis;\n    }\n\n    .minion-attachments {\n        display: flex;\n        flex-wrap: wrap;\n        gap: 2px;\n        justify-content: center;\n    }\n\n    .minion-attachment {\n        width: 35px;\n        height: 48px;\n    }\n\n    /* Encounter Deck */\n    .encounter-section {\n        display: flex;\n        flex-direction: column;\n        justify-content: center;\n    }\n\n    /* Two tiles per row. A single column ran Deck / Discard / Set aside / Victory / Stones /\n     * Stones used to roughly 450px, taller than everything else on the board. */\n    .deck-info {\n        display: grid;\n        grid-template-columns: repeat(2, minmax(0, 1fr));\n        gap: 8px;\n        align-content: start;\n    }\n\n    .deck {\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        padding: 8px 10px;\n        border-radius: 8px;\n        min-width: 70px;\n    }\n\n    .encounter-deck {\n        background: linear-gradient(180deg, var(--border-default), var(--surface-input));\n        border: 2px solid var(--border-prominent);\n        box-shadow: 0 2px 8px rgba(0, 0, 0, 0.3);\n        transition: all 0.3s ease;\n        cursor: pointer;\n        position: relative;\n    }\n\n    .encounter-deck:hover {\n        transform: translateY(-2px);\n        border-color: var(--color-danger);\n        box-shadow: 0 4px 12px rgba(220, 53, 69, 0.4);\n        background: linear-gradient(180deg, #3a424b, #262b33);\n    }\n\n    /* Sector Scan: highlight the deck to signal the peek effect is active */\n    .encounter-deck.peek-active {\n        border-color: var(--color-info);\n        box-shadow: 0 0 16px rgba(88, 166, 255, 0.55);\n    }\n    .encounter-deck.peek-active:hover {\n        border-color: #79c0ff;\n    }\n\n    /* Face-up overlay showing the actual top encounter card while peek is active.\n     * Sits to the LEFT of the deck face — the encounter deck is pinned to the screen's\n     * right edge, so placing it to the right would push the card off-screen. */\n    .peek-overlay {\n        position: absolute;\n        top: -6px;\n        right: 100%;\n        margin-right: 8px;\n        width: 60px;\n        height: 84px;\n        border-radius: 4px;\n        overflow: hidden;\n        border: 1.5px solid var(--color-info);\n        box-shadow: 0 4px 12px rgba(0, 0, 0, 0.5);\n        background: var(--surface-base);\n        cursor: zoom-in;\n        transition: transform 0.15s ease;\n    }\n    .peek-overlay:hover {\n        transform: scale(1.08);\n        z-index: 5;\n    }\n    .peek-image {\n        width: 100%;\n        height: 100%;\n        object-fit: cover;\n        display: block;\n    }\n    .peek-fallback {\n        width: 100%;\n        height: 100%;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        padding: 4px;\n        color: var(--text-primary);\n        font-size: 0.65rem;\n        text-align: center;\n    }\n    .peek-badge {\n        position: absolute;\n        top: -8px;\n        left: -8px;\n        background: var(--color-info);\n        color: var(--surface-base);\n        border-radius: 50%;\n        width: 18px;\n        height: 18px;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        font-size: 11px;\n        line-height: 1;\n        box-shadow: 0 2px 4px rgba(0, 0, 0, 0.5);\n        pointer-events: none;\n    }\n\n    .discard-pile {\n        background: linear-gradient(180deg, rgba(139, 148, 158, 0.1), rgba(0, 0, 0, 0.3));\n        border: 2px dashed var(--border-prominent);\n        transition: all 0.3s ease;\n        cursor: pointer;\n    }\n\n    .discard-pile:hover {\n        transform: translateY(-2px);\n        border-color: var(--color-danger);\n        border-style: solid;\n        box-shadow: 0 4px 12px rgba(220, 53, 69, 0.3);\n        background: linear-gradient(180deg, rgba(220, 53, 69, 0.15), rgba(0, 0, 0, 0.4));\n    }\n\n    .deck-label {\n        font-size: 0.7rem;\n        color: var(--text-secondary);\n        text-transform: uppercase;\n        transition: color 0.3s ease;\n    }\n\n    .deck-count {\n        font-size: 1.25rem;\n        font-weight: bold;\n        color: var(--text-primary);\n        transition: color 0.3s ease;\n    }\n\n    .encounter-deck:hover .deck-count,\n    .discard-pile:hover .deck-count {\n        color: var(--color-danger);\n    }\n\n    .encounter-deck:hover .deck-label,\n    .discard-pile:hover .deck-label {\n        color: var(--text-primary);\n    }\n\n    .empty-section {\n        color: var(--text-secondary);\n        font-size: 0.8rem;\n        font-style: italic;\n        padding: 12px;\n    }\n\n    /* Targeting Highlights */\n    .targetable {\n        animation: pulse-glow 1.5s ease-in-out infinite;\n        box-shadow: 0 0 20px rgba(58, 166, 255, 0.8);\n        border-color: var(--color-info) !important;\n    }\n\n    .targeted {\n        animation: none;\n        box-shadow: 0 0 30px rgba(63, 185, 80, 0.9);\n        border-color: var(--color-success) !important;\n        transform: scale(1.05);\n    }\n\n    @keyframes pulse-glow {\n        0%, 100% {\n            box-shadow: 0 0 10px rgba(58, 166, 255, 0.4);\n        }\n        50% {\n            box-shadow: 0 0 25px rgba(58, 166, 255, 0.9);\n        }\n    }\n    \n    /* Boost Cards Indicator */\n    .boost-cards-badge {\n        position: absolute;\n        top: -8px;\n        left: -8px;\n        background: linear-gradient(135deg, var(--color-danger), #c92a2a);\n        color: white;\n        padding: 6px 10px;\n        border-radius: 16px;\n        font-weight: bold;\n        font-size: 0.9rem;\n        box-shadow: 0 3px 10px rgba(201, 42, 42, 0.6);\n        display: flex;\n        align-items: center;\n        gap: 4px;\n        animation: boost-pulse 2s ease-in-out infinite;\n        z-index: 10;\n    }\n    \n    .boost-cards-badge .boost-icon {\n        font-size: 1rem;\n    }\n    \n    .boost-cards-badge .boost-count {\n        background: rgba(0, 0, 0, 0.3);\n        padding: 2px 6px;\n        border-radius: 8px;\n        min-width: 20px;\n        text-align: center;\n    }\n\n    .dealt-boost-badge {\n        position: absolute;\n        top: -8px;\n        right: -8px;\n        background: linear-gradient(135deg, var(--color-warning), #fab005);\n        color: #212529;\n        padding: 6px 10px;\n        border-radius: 16px;\n        font-weight: bold;\n        font-size: 0.85rem;\n        box-shadow: 0 3px 10px rgba(245, 159, 0, 0.6);\n        display: flex;\n        align-items: center;\n        gap: 4px;\n        animation: dealt-boost-pulse 2s ease-in-out infinite;\n        z-index: 10;\n    }\n\n    .dealt-boost-badge .boost-icon {\n        font-size: 1rem;\n    }\n\n    .dealt-boost-badge .boost-label {\n        font-weight: bold;\n    }\n\n    @keyframes dealt-boost-pulse {\n        0%, 100% {\n            box-shadow: 0 3px 10px rgba(245, 159, 0, 0.6);\n            transform: scale(1);\n        }\n        50% {\n            box-shadow: 0 5px 20px rgba(255, 212, 59, 0.8);\n            transform: scale(1.05);\n        }\n    }\n\n    /* Facedown boost cards on a minion, drawn as card-back slivers tucked under the\n       bottom edge (behind the minion card) with a count pill for the exact number.\n       Reads as \"there are hidden cards under this enemy\" rather than a damage counter. */\n    .minion-boost-tuck {\n        position: absolute;\n        /* Sit 22px above the card's bottom edge so ~12px of each 34px sliver peeks\n           below it. Derived from the card height rather than hard-coded, so the\n           slivers stay put as --minion-card-w scales with the viewport. */\n        top: calc(var(--minion-card-w, var(--board-card-w, 68px)) * 1.353 - 22px);\n        left: 50%;\n        transform: translateX(-50%);\n        z-index: 0;             /* behind .minion-card (z-index:1) so only the edges peek */\n        display: flex;\n        justify-content: center;\n        pointer-events: none;   /* never intercept clicks meant for the minion */\n        filter: drop-shadow(0 2px 3px rgba(0, 0, 0, 0.55));\n    }\n\n    .minion-boost-tuck .tuck-card {\n        width: 15px;\n        height: 34px;           /* ~12px peeks below the card, the rest hides behind it */\n        border-radius: 2px;\n        background: linear-gradient(150deg, #4b3b6b 0%, #2a1e40 55%, #1c1430 100%);\n        border: 1px solid rgba(150, 170, 230, 0.35);\n        margin-left: -6px;      /* fan the backs so multiple read as a stack */\n    }\n\n    .minion-boost-tuck .tuck-card:first-child {\n        margin-left: 0;\n    }\n\n    .minion-boost-tuck .tuck-count {\n        position: absolute;\n        right: -6px;\n        bottom: -3px;\n        min-width: 14px;\n        height: 14px;\n        padding: 0 3px;\n        border-radius: 7px;\n        background: #d4a24e;    /* boost gold, distinct from red damage counters */\n        color: #1a1512;\n        font-size: 0.6rem;\n        font-weight: 800;\n        line-height: 14px;\n        text-align: center;\n        box-shadow: 0 1px 3px rgba(0, 0, 0, 0.5);\n    }\n    \n    @keyframes boost-pulse {\n        0%, 100% {\n            transform: scale(1);\n        }\n        50% {\n            transform: scale(1.05);\n        }\n    }\n    \n    /* Dealt Encounter Cards Indicator */\n    .dealt-encounters-indicator {\n        background: linear-gradient(135deg, #ffa94d, #fd7e14);\n        border: 2px solid #e8590c;\n        padding: 8px 12px;\n        border-radius: 8px;\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        text-align: center;\n        min-width: 70px;\n        box-shadow: 0 3px 10px rgba(232, 89, 12, 0.4);\n        animation: dealt-pulse 3s ease-in-out infinite;\n    }\n    \n    .dealt-encounters-indicator .dealt-icon {\n        font-size: 1.2rem;\n        margin-bottom: 2px;\n    }\n    \n    .dealt-encounters-indicator .dealt-label {\n        font-size: 0.7rem;\n        text-transform: uppercase;\n        letter-spacing: 0.5px;\n        color: white;\n        font-weight: bold;\n        opacity: 0.9;\n    }\n    \n    .dealt-encounters-indicator .dealt-count {\n        font-size: 1.4rem;\n        font-weight: bold;\n        color: white;\n        text-shadow: 0 1px 3px rgba(0, 0, 0, 0.4);\n        background: rgba(0, 0, 0, 0.2);\n        padding: 2px 8px;\n        border-radius: 6px;\n        margin-top: 2px;\n    }\n    \n    @keyframes dealt-pulse {\n        0%, 100% {\n            box-shadow: 0 3px 10px rgba(232, 89, 12, 0.4);\n        }\n        50% {\n            box-shadow: 0 5px 20px rgba(255, 169, 77, 0.6);\n        }\n    }\n\n    @media (max-width: 1200px) {\n        .villain-grid {\n            grid-template-columns: 1fr 1fr;\n            grid-template-rows: auto auto auto auto;\n        }\n\n        .villain-section {\n            grid-column: 1;\n            grid-row: 1;\n        }\n\n        .scheme-section {\n            grid-column: 2;\n            grid-row: 1;\n            max-width: none;\n        }\n\n        .encounter-section {\n            grid-column: 1 / 3;\n            grid-row: 2;\n            justify-self: center;\n        }\n\n        .encounter-section .deck-info {\n            display: flex;\n            flex-direction: row;\n            flex-wrap: wrap;\n            justify-content: center;\n            gap: 16px;\n        }\n\n        .side-schemes-section {\n            grid-column: 1 / 3;\n            grid-row: 3;\n        }\n\n        .minions-section {\n            grid-column: 1 / 3;\n            grid-row: 4;\n        }\n\n        .environments-section {\n            grid-column: 1 / 3;\n            grid-row: 5;\n        }\n\n        .collection-section {\n            grid-column: 1 / 3;\n            grid-row: 6;\n        }\n    }\n\n    /* ===== Phone (≤767px) — single-column stack (mobile plan M1) =====\n     *\n     * The desktop grid pins 260px+ column floors that overflow a phone and\n     * forced the whole page to scroll sideways. Switching the grid to a flex\n     * column makes every grid-column/grid-row placement (single- AND\n     * multi-villain) inert, so sections stack in DOM order: villain →\n     * main scheme → side schemes → minions → environments → collection →\n     * obligations → encounter piles. Card grids become horizontal scroll\n     * rows of tiles; the page itself never scrolls sideways. */\n    @media (max-width: 767px) {\n        .villain-area,\n        .multi-villain.villain-area {\n            padding: 3px 6px;\n        }\n\n        /* Two-up wrap: villain strip full width, then scheme|side-schemes\n         * share a row, then minions|encounter share a row. Halves the\n         * zone's height vs a pure column. */\n        .villain-grid,\n        .multi-villain .villain-grid {\n            display: flex;\n            flex-flow: row wrap;\n            gap: 3px;\n        }\n\n        .villain-grid > .villains-row {\n            flex: 1 1 100%;\n        }\n\n        .villain-grid > .scheme-section {\n            flex: 1 1 55%;\n            min-width: 0;\n        }\n\n        .villain-grid > .side-schemes-section {\n            flex: 1 1 38%;\n            min-width: 0;\n        }\n\n        .villain-grid > .minions-section {\n            flex: 1 1 58%;\n            min-width: 0;\n        }\n\n        .villain-grid > .environments-section {\n            flex: 1 1 36%;\n            min-width: 0;\n        }\n\n        .villain-grid > .encounter-section {\n            flex: 1 1 36%;\n            min-width: 0;\n        }\n\n        .villain-grid > .obligations-section,\n        .villain-grid > .collection-section {\n            flex: 1 1 100%;\n        }\n\n        /* One-screen dashboard: section headers cost ~20px each × 5\n         * sections. The tiles' color coding carries the meaning; the tap\n         * sheet carries the detail. */\n        .villain-grid .section-title {\n            display: none;\n        }\n\n        /* Slim strips: small thumb, tight text, thin bars. */\n        .villain-grid .featured-slot {\n            padding: 3px 6px;\n            gap: 6px;\n        }\n\n        .villain-grid .featured-slot__thumb {\n            width: 34px;\n            min-width: 34px;\n            height: 46px;\n        }\n\n        .villain-grid .featured-slot__name {\n            font-size: 0.72rem;\n        }\n\n        .villain-grid .featured-slot__hp {\n            height: 9px !important;\n        }\n\n        .villain-grid .featured-slot__hp-text {\n            font-size: 8px;\n        }\n\n        .villain-grid .featured-slot__stats {\n            gap: 6px;\n            font-size: 0.68rem;\n        }\n\n        /* Villain strip: full width, attachments in a scroll row below. */\n        .villains-row {\n            flex-direction: column;\n            gap: 3px;\n        }\n\n        .villain-section {\n            flex-direction: column;\n            align-items: stretch;\n            overflow: visible;\n            max-width: none;\n        }\n\n        .villain-section .featured-slot--villain {\n            width: 100%;\n        }\n\n        .villain-pair {\n            width: 100%;\n        }\n\n        .villain-attachments,\n        .villain-pair .villain-attachments {\n            flex-direction: row;\n            flex-wrap: nowrap;\n            overflow-x: auto;\n            -webkit-overflow-scrolling: touch;\n            max-height: none;\n            padding-bottom: 2px;\n        }\n\n        .villain-attachments .attachment-card {\n            flex: 0 0 36px;\n            height: 50px;\n        }\n\n        .scheme-section {\n            max-width: none;\n        }\n\n        /* Desktop right-aligns this strip beside the encounter pile. */\n        .side-schemes-section {\n            justify-self: auto;\n            text-align: left;\n        }\n\n        .side-schemes-section .side-schemes-grid {\n            justify-content: flex-start;\n        }\n\n        /* Card grids → horizontal scroll rows of fixed-size tiles. */\n        .side-schemes-grid,\n        .minions-grid,\n        .environments-grid,\n        .obligations-grid,\n        .collection-grid {\n            flex-wrap: nowrap;\n            overflow-x: auto;\n            -webkit-overflow-scrolling: touch;\n            padding-bottom: 2px;\n            gap: 4px;\n        }\n\n        .minion-wrapper,\n        .environment-card,\n        .obligation-card-wrapper,\n        .collection-card {\n            flex: 0 0 auto;\n        }\n\n        /* Side schemes are wide strips on desktop; cap them so ~2 fit\n         * per screen width and the cut edge signals scrollability. */\n        .side-schemes-grid .featured-slot--scheme-small {\n            flex: 0 0 165px;\n            min-width: 0;\n        }\n\n        .side-schemes-grid .scheme-attachments {\n            flex: 0 0 auto;\n            flex-wrap: nowrap;\n            margin-left: 4px;\n        }\n\n        /* Encounter piles: compact horizontal strip at the end. */\n        .encounter-section .deck-info {\n            display: flex;\n            flex-direction: row;\n            flex-wrap: wrap;\n            justify-content: center;\n            gap: 12px;\n            font-size: 0.7rem;\n        }\n\n        .encounter-section .deck,\n        .encounter-section .deck-pile,\n        .encounter-section .discard-pile {\n            padding: 2px 8px;\n        }\n\n        /* Hover-scale wobbles tiles during scroll-drag on touch. */\n        .minion-card:hover {\n            transform: none;\n            box-shadow: none;\n        }\n    }\n\n    /* The Collection (Infiltrate the Museum) */\n    .collection-section {\n        grid-column: 1 / -1;\n        grid-row: 5;\n        margin-top: 12px;\n        background: linear-gradient(135deg, rgba(139, 69, 19, 0.2) 0%, rgba(13, 17, 23, 0.95) 100%);\n        border: 2px solid #cd853f;\n        border-radius: 8px;\n        padding: 12px;\n    }\n\n    .collection-section .section-title {\n        color: #cd853f;\n        display: flex;\n        align-items: center;\n        gap: 8px;\n    }\n\n    .collection-section .section-title.collection-critical {\n        color: var(--color-danger);\n        animation: criticalPulse 1s ease-in-out infinite;\n    }\n\n    .warning-badge {\n        background: linear-gradient(135deg, var(--color-danger), var(--health-villain));\n        color: white;\n        padding: 2px 8px;\n        border-radius: 4px;\n        font-size: 0.7rem;\n        font-weight: bold;\n        animation: warningPulse 0.5s ease-in-out infinite;\n    }\n\n    @keyframes warningPulse {\n        0%, 100% { opacity: 1; transform: scale(1); }\n        50% { opacity: 0.8; transform: scale(1.05); }\n    }\n\n    @keyframes criticalPulse {\n        0%, 100% { text-shadow: 0 0 5px rgba(248, 81, 73, 0.5); }\n        50% { text-shadow: 0 0 15px rgba(248, 81, 73, 0.9); }\n    }\n\n    .collection-grid {\n        display: flex;\n        flex-wrap: wrap;\n        gap: 8px;\n        margin-top: 8px;\n    }\n\n    .collection-card {\n        width: 70px;\n        height: 98px;\n        border-radius: 6px;\n        overflow: hidden;\n        position: relative;\n        cursor: pointer;\n        border: 2px solid #cd853f;\n        background: linear-gradient(135deg, #2d2510 0%, var(--surface-base) 100%);\n        transition: transform 0.2s, box-shadow 0.2s;\n    }\n\n    .collection-card:hover {\n        transform: scale(1.15);\n        box-shadow: 0 4px 15px rgba(205, 133, 63, 0.5);\n        z-index: 10;\n    }\n\n    .collection-image {\n        width: 100%;\n        height: 100%;\n        object-fit: cover;\n    }\n\n    .collection-fallback {\n        height: 100%;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        padding: 6px;\n        text-align: center;\n    }\n\n    .collection-card-name {\n        color: #cd853f;\n        font-size: 0.6rem;\n        font-weight: bold;\n        word-break: break-word;\n    }\n\n    .collection-overlay {\n        position: absolute;\n        bottom: 0;\n        left: 0;\n        right: 0;\n        background: linear-gradient(to top, rgba(0,0,0,0.9), transparent);\n        color: white;\n        padding: 4px;\n        font-size: 0.5rem;\n        text-align: center;\n    }\n\n    .collection-type {\n        font-weight: 500;\n        color: #cd853f;\n    }\n\n    .collection-warning {\n        margin-top: 8px;\n        text-align: center;\n        font-size: 0.75rem;\n    }\n\n    .loss-threshold {\n        color: var(--text-secondary);\n        font-style: italic;\n    }\n\n    .loss-imminent {\n        color: var(--color-danger);\n        font-weight: bold;\n        animation: lossWarning 1s ease-in-out infinite;\n    }\n\n    @keyframes lossWarning {\n        0%, 100% { opacity: 1; }\n        50% { opacity: 0.5; }\n    }\n</style>");
	}

	private double GetAdditionalVillainHealthPct(VillainStateDto v)
	{
		if (v.MaxHealth <= 0)
		{
			return 0.0;
		}
		return Math.Min(100.0, Math.Max(0.0, (double)v.Health / (double)v.MaxHealth * 100.0));
	}

	private async Task HoverAdditionalVillain(VillainStateDto v, MouseEventArgs e)
	{
		if (OnCardHover.HasDelegate)
		{
			await OnCardHover.InvokeAsync((new CardDto
			{
				Name = v.Name,
				ImageUrl = v.ImageUrl,
				Type = "Villain"
			}, e.ClientX, e.ClientY));
		}
	}

	private async Task HoverPeekCard(MouseEventArgs e)
	{
		if (TopEncounterCard != null && OnCardHover.HasDelegate)
		{
			await OnCardHover.InvokeAsync((TopEncounterCard, e.ClientX, e.ClientY));
		}
	}

	private async Task HoverPeekEnd()
	{
		if (OnCardHover.HasDelegate)
		{
			await OnCardHover.InvokeAsync((null, 0.0, 0.0));
		}
	}

	private async Task ClickPeekCard(MouseEventArgs e)
	{
		if (TopEncounterCard != null && OnCardClick.HasDelegate)
		{
			await OnCardClick.InvokeAsync((TopEncounterCard, e.ClientX, e.ClientY));
		}
	}

	private async Task ClickAdditionalVillain(VillainStateDto v, MouseEventArgs e)
	{
		if (OnCardClick.HasDelegate)
		{
			await OnCardClick.InvokeAsync((new CardDto
			{
				UniqueId = v.UniqueId,
				CardId = v.VillainId,
				Name = v.Name,
				ImageUrl = v.ImageUrl,
				Type = "Villain"
			}, e.ClientX, e.ClientY));
		}
	}

	private double GetThreatPercentage(SchemeStateDto scheme)
	{
		if (!scheme.ThreatLimit.HasValue || scheme.ThreatLimit.Value <= 0)
		{
			return 0.0;
		}
		return Math.Min(100.0, Math.Max(0.0, (double)scheme.Threat / (double)scheme.ThreatLimit.Value * 100.0));
	}

	private int GetTotalAcceleration()
	{
		return TotalAccelerationThreat;
	}

	private bool IsTargetable(string targetId, Guid? uniqueId = null)
	{
		if (TargetableIds == null)
		{
			return false;
		}
		if (TargetableIds.Contains(targetId))
		{
			return true;
		}
		if (uniqueId.HasValue && uniqueId.Value != Guid.Empty)
		{
			return TargetableIds.Contains(uniqueId.Value.ToString());
		}
		return false;
	}

	private bool IsTargeted(string targetId, Guid? uniqueId = null)
	{
		if (SelectedTargetId == targetId)
		{
			return true;
		}
		if (uniqueId.HasValue && uniqueId.Value != Guid.Empty)
		{
			return SelectedTargetId == uniqueId.Value.ToString();
		}
		return false;
	}

	private async Task HoverVillain(MouseEventArgs e)
	{
		if (OnCardHover.HasDelegate)
		{
			await OnCardHover.InvokeAsync((new CardDto
			{
				Name = Villain.Name,
				ImageUrl = Villain.ImageUrl,
				Type = "Villain"
			}, e.ClientX, e.ClientY));
		}
	}

	private async Task HoverScheme(SchemeStateDto scheme, MouseEventArgs e)
	{
		if (OnCardHover.HasDelegate)
		{
			await OnCardHover.InvokeAsync((new CardDto
			{
				UniqueId = scheme.UniqueId,
				Name = scheme.Name,
				ImageUrl = scheme.ImageUrl,
				Type = scheme.Type
			}, e.ClientX, e.ClientY));
		}
	}

	private async Task HoverMinion(MinionStateDto minion, MouseEventArgs e)
	{
		if (OnCardHover.HasDelegate)
		{
			await OnCardHover.InvokeAsync((new CardDto
			{
				UniqueId = minion.UniqueId,
				Name = minion.Name,
				ImageUrl = minion.ImageUrl,
				Type = "Minion",
				Attack = minion.Attack,
				Health = minion.Health
			}, e.ClientX, e.ClientY));
		}
	}

	private async Task HoverAttachment(CardDto attachment, MouseEventArgs e)
	{
		if (OnCardHover.HasDelegate)
		{
			await OnCardHover.InvokeAsync((attachment, e.ClientX, e.ClientY));
		}
	}

	private async Task HoverEnd()
	{
		if (OnCardHover.HasDelegate)
		{
			await OnCardHover.InvokeAsync((null, 0.0, 0.0));
		}
	}

	private async Task HoverCard(CardDto card, MouseEventArgs e)
	{
		if (OnCardHover.HasDelegate)
		{
			await OnCardHover.InvokeAsync((card, e.ClientX, e.ClientY));
		}
	}

	private async Task ClickVillain(MouseEventArgs e)
	{
		if (OnCardClick.HasDelegate)
		{
			await OnCardClick.InvokeAsync((new CardDto
			{
				UniqueId = Villain.UniqueId,
				CardId = Villain.VillainId,
				Name = Villain.Name,
				ImageUrl = Villain.ImageUrl,
				Type = "Villain"
			}, e.ClientX, e.ClientY));
		}
	}

	private async Task ClickScheme(SchemeStateDto scheme, MouseEventArgs e)
	{
		if (OnCardClick.HasDelegate)
		{
			await OnCardClick.InvokeAsync((new CardDto
			{
				UniqueId = scheme.UniqueId,
				CardId = scheme.SchemeId,
				Name = scheme.Name,
				ImageUrl = scheme.ImageUrl,
				Type = scheme.Type,
				CanUseAbility = scheme.CanUseAbility
			}, e.ClientX, e.ClientY));
		}
	}

	private async Task ClickMinion(MinionStateDto minion, MouseEventArgs e)
	{
		if (OnCardClick.HasDelegate)
		{
			await OnCardClick.InvokeAsync((new CardDto
			{
				UniqueId = minion.UniqueId,
				CardId = minion.MinionId,
				Name = minion.Name,
				ImageUrl = minion.ImageUrl,
				Type = "Minion"
			}, e.ClientX, e.ClientY));
		}
	}

	private async Task ClickAttachment(CardDto attachment, MouseEventArgs e)
	{
		if (OnCardClick.HasDelegate)
		{
			await OnCardClick.InvokeAsync((attachment, e.ClientX, e.ClientY));
		}
	}

	private async Task ClickObligation(CardDto obligation, MouseEventArgs e)
	{
		if (OnCardClick.HasDelegate)
		{
			await OnCardClick.InvokeAsync((obligation, e.ClientX, e.ClientY));
		}
	}

	private async Task ClickEnvironment(CardDto environment, MouseEventArgs e)
	{
		if (OnCardClick.HasDelegate)
		{
			await OnCardClick.InvokeAsync((environment, e.ClientX, e.ClientY));
		}
	}

	private string GetTokenClass(string tokenType)
	{
		return tokenType?.ToLower() switch
		{
			"damage" => "token-damage",
			"threat" => "token-threat",
			"acceleration" => "token-acceleration",
			"barrage" => "token-barrage",
			_ => "token-default",
		};
	}

	private string GetTokenIconName(string tokenType)
	{
		return tokenType?.ToLower() switch
		{
			"damage" => "zap-off",
			"threat" => "alert-triangle",
			"acceleration" => "zap",
			"barrage" => "swords",
			"momentum" => "trending-up",
			_ => "more-horizontal",
		};
	}

	private string GetSchemeTokenVariant(string tokenType)
	{
		return tokenType?.ToLower() switch
		{
			"damage" => "damage",
			"threat" => "threat",
			"acceleration" => "acceleration",
			"barrage" => "warning",
			"momentum" => "warning",
			_ => "generic",
		};
	}

	private string GetVillainTokenTooltip(TokenDto token)
	{
		if (!(token.Type?.ToLower() == "momentum"))
		{
			return $"{token.Count} {token.Type} counter(s)";
		}
		return $"{token.Count} momentum counter(s). Juggernaut gets +1 ATK for each";
	}
}
