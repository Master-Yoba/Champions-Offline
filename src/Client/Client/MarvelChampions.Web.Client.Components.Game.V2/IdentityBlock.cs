using System;
using System.Collections.Generic;
using System.Linq;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class IdentityBlock : ComponentBase
{
	private const string HellboundToken = "Discard types";

	[Parameter]
	[EditorRequired]
	public PlayerStateDto Player { get; set; } = new PlayerStateDto();

	[CascadingParameter(Name = "Responders")]
	public HashSet<Guid>? Responders { get; set; }

	[Parameter]
	public BoardTargeting Targeting { get; set; } = BoardTargeting.None;

	[Parameter]
	public bool Actionable { get; set; }

	private string?[] Ids => new string[2]
	{
		Player.IdentityCardId,
		(Player.IdentityUniqueId == Guid.Empty) ? null : Player.IdentityUniqueId.ToString()
	};

	private bool Targetable => Targeting.IsTargetable(Ids);

	private string? Art
	{
		get
		{
			if (!Player.IsHeroForm)
			{
				return Player.AlterEgoImageUrl;
			}
			return Player.HeroImageUrl;
		}
	}

	private string BoostTip => ((Player.BoostCardCount == 1) ? "1 facedown boost card" : $"{Player.BoostCardCount} facedown boost cards") + ": turned face up the next time you use a basic power, each adding its boost icons to it.";

	private string Incoming => $"{Player.DealtEncounterCount} facedown encounter card{((Player.DealtEncounterCount == 1) ? "" : "s")} dealt to {Player.HeroName}, revealed in the villain phase";

	private string Label
	{
		get
		{
			string value = (Player.IsHeroForm ? "hero" : "alter-ego");
			string value2 = (Player.IsHeroForm ? $"thwart {Player.Thwart}, attack {Player.Attack}, defense {Player.Defense}" : $"recovery {Player.Recovery}");
			string value3 = (string.IsNullOrEmpty(Player.IdentityModeLabel) ? "" : (", " + Player.IdentityModeLabel));
			return $"{Player.HeroName}, {value}{value3}, {((Player.MaxHealth == int.MaxValue) ? "unlimited" : $"{Player.Health} of {Player.MaxHealth}")} health, {value2}";
		}
	}

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "identity");
		__builder.OpenElement(2, "div");
		__builder.AddAttribute(3, "data-uid", Player.IdentityUniqueId);
		HashSet<Guid>? responders = Responders;
		__builder.AddAttribute(4, "class", "identity__card " + ((responders != null && responders.Contains(Player.IdentityUniqueId)) ? "is-responder" : ""));
		__builder.OpenComponent<Card>(5);
		__builder.AddComponentParameter(6, "Art", RuntimeHelpers.TypeCheck(Art));
		__builder.AddComponentParameter(7, "Size", "board");
		__builder.AddComponentParameter(8, "Wide", RuntimeHelpers.TypeCheck(CardShape.IsWideArt(Player.IdentityCardId, Art)));
		__builder.AddComponentParameter(9, "AriaLabel", RuntimeHelpers.TypeCheck(Label));
		__builder.AddComponentParameter(10, "Exhausted", RuntimeHelpers.TypeCheck(!Player.Ready));
		__builder.AddComponentParameter(11, "Stunned", RuntimeHelpers.TypeCheck(Player.Stunned));
		__builder.AddComponentParameter(12, "Confused", RuntimeHelpers.TypeCheck(Player.Confused));
		__builder.AddComponentParameter(13, "Tough", RuntimeHelpers.TypeCheck(Player.Tough));
		__builder.AddComponentParameter(14, "ThirdSide", RuntimeHelpers.TypeCheck(Player.IdentityHasThirdForm));
		__builder.AddComponentParameter(15, "Targetable", RuntimeHelpers.TypeCheck(Targetable));
		__builder.AddComponentParameter(16, "Targeted", RuntimeHelpers.TypeCheck(Targeting.IsChosen(Ids)));
		__builder.AddComponentParameter(17, "Actionable", RuntimeHelpers.TypeCheck(Actionable && !Targetable));
		__builder.AddComponentParameter(18, "Grabbable", RuntimeHelpers.TypeCheck(Targetable));
		__builder.AddComponentParameter(19, "Menu", RuntimeHelpers.TypeCheck(!Targetable));
		__builder.AddComponentParameter(20, "MenuFill", new Action<CardMenuRequest>(FillMenu));
		__builder.AddComponentParameter(21, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, Targetable ? EventCallback.Factory.Create(this, () => Targeting.Pick(Ids)) : default(EventCallback))));
		__builder.AddAttribute(22, "Badge", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.OpenElement(23, "span");
			renderTreeBuilder.AddAttribute(24, "class", "identity__hp float-host " + ((Player.Health < Player.MaxHealth) ? "is-hurt" : ""));
			renderTreeBuilder.AddContent(25, HitPoints(Player.Health));
			renderTreeBuilder.OpenComponent<FloatNum>(26);
			renderTreeBuilder.AddComponentParameter(27, "Id", RuntimeHelpers.TypeCheck("identity:" + Player.PlayerId));
			renderTreeBuilder.CloseComponent();
			renderTreeBuilder.CloseElement();
		}));
		__builder.AddAttribute(28, "Foot", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.OpenElement(29, "div");
			renderTreeBuilder.AddAttribute(30, "class", "statbar");
			if (Player.IsHeroForm)
			{
				renderTreeBuilder.OpenElement(31, "div");
				renderTreeBuilder.AddAttribute(32, "class", "st st--thw");
				renderTreeBuilder.AddContent(33, Player.Thwart);
				renderTreeBuilder.AddMarkupContent(34, "<small>THW</small>");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(35, "\n                    ");
				renderTreeBuilder.OpenElement(36, "div");
				renderTreeBuilder.AddAttribute(37, "class", "st st--atk");
				renderTreeBuilder.AddContent(38, Player.Attack);
				renderTreeBuilder.AddMarkupContent(39, "<small>ATK</small>");
				renderTreeBuilder.CloseElement();
				renderTreeBuilder.AddMarkupContent(40, "\n                    ");
				renderTreeBuilder.OpenElement(41, "div");
				renderTreeBuilder.AddAttribute(42, "class", "st st--def");
				renderTreeBuilder.AddContent(43, Player.Defense);
				renderTreeBuilder.AddMarkupContent(44, "<small>DEF</small>");
				renderTreeBuilder.CloseElement();
			}
			else
			{
				renderTreeBuilder.OpenElement(45, "div");
				renderTreeBuilder.AddAttribute(46, "class", "st st--rec");
				renderTreeBuilder.AddContent(47, Player.Recovery);
				renderTreeBuilder.AddMarkupContent(48, "<small>REC</small>");
				renderTreeBuilder.CloseElement();
			}
			renderTreeBuilder.OpenElement(49, "div");
			renderTreeBuilder.AddAttribute(50, "class", "st st--hp");
			renderTreeBuilder.AddContent(51, HitPoints(Player.MaxHealth));
			renderTreeBuilder.AddMarkupContent(52, "<small>HP</small>");
			renderTreeBuilder.CloseElement();
			renderTreeBuilder.CloseElement();
		}));
		__builder.AddAttribute(53, "Markers", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			if (Player.Threat > 0)
			{
				renderTreeBuilder.OpenComponent<Token>(54);
				renderTreeBuilder.AddComponentParameter(55, "Icon", "threat");
				renderTreeBuilder.AddComponentParameter(56, "Count", RuntimeHelpers.TypeCheck(Player.Threat));
				renderTreeBuilder.AddComponentParameter(57, "Label", "Threat");
				renderTreeBuilder.AddComponentParameter(58, "Tooltip", RuntimeHelpers.TypeCheck($"{Player.Threat} threat on your identity"));
				renderTreeBuilder.CloseComponent();
			}
			if (Player.BoostCardCount > 0)
			{
				renderTreeBuilder.OpenComponent<Token>(59);
				renderTreeBuilder.AddComponentParameter(60, "Icon", "boost");
				renderTreeBuilder.AddComponentParameter(61, "Count", RuntimeHelpers.TypeCheck(Player.BoostCardCount));
				renderTreeBuilder.AddComponentParameter(62, "Variant", "boost");
				renderTreeBuilder.AddComponentParameter(63, "Label", "boost");
				renderTreeBuilder.AddComponentParameter(64, "ShowLabel", RuntimeHelpers.TypeCheck(value: true));
				renderTreeBuilder.AddComponentParameter(65, "Tooltip", RuntimeHelpers.TypeCheck(BoostTip));
				renderTreeBuilder.CloseComponent();
			}
			foreach (TokenDto item in Player.Tokens.Where((TokenDto t) => t.Count > 0 && t.Type != "Discard types"))
			{
				renderTreeBuilder.OpenComponent<Token>(66);
				renderTreeBuilder.AddComponentParameter(67, "Icon", "acceleration");
				renderTreeBuilder.AddComponentParameter(68, "Count", RuntimeHelpers.TypeCheck(item.Count));
				renderTreeBuilder.AddComponentParameter(69, "Label", RuntimeHelpers.TypeCheck(item.Type));
				renderTreeBuilder.AddComponentParameter(70, "Tooltip", RuntimeHelpers.TypeCheck($"{item.Count} {item.Type}"));
				renderTreeBuilder.CloseComponent();
			}
			if (Player.StunnedCount > 0)
			{
				renderTreeBuilder.OpenComponent<StatusMarker>(71);
				renderTreeBuilder.AddComponentParameter(72, "Named", RuntimeHelpers.TypeCheck(value: true));
				renderTreeBuilder.AddComponentParameter(73, "Type", "stunned");
				renderTreeBuilder.AddComponentParameter(74, "Count", RuntimeHelpers.TypeCheck(Player.StunnedCount));
				renderTreeBuilder.AddComponentParameter(75, "Active", RuntimeHelpers.TypeCheck(Player.Stunned));
				renderTreeBuilder.AddComponentParameter(76, "Large", RuntimeHelpers.TypeCheck(value: true));
				renderTreeBuilder.CloseComponent();
			}
			if (Player.ConfusedCount > 0)
			{
				renderTreeBuilder.OpenComponent<StatusMarker>(77);
				renderTreeBuilder.AddComponentParameter(78, "Named", RuntimeHelpers.TypeCheck(value: true));
				renderTreeBuilder.AddComponentParameter(79, "Type", "confused");
				renderTreeBuilder.AddComponentParameter(80, "Count", RuntimeHelpers.TypeCheck(Player.ConfusedCount));
				renderTreeBuilder.AddComponentParameter(81, "Active", RuntimeHelpers.TypeCheck(Player.Confused));
				renderTreeBuilder.AddComponentParameter(82, "Large", RuntimeHelpers.TypeCheck(value: true));
				renderTreeBuilder.CloseComponent();
			}
			if (Player.Tough)
			{
				renderTreeBuilder.OpenComponent<StatusMarker>(83);
				renderTreeBuilder.AddComponentParameter(84, "Named", RuntimeHelpers.TypeCheck(value: true));
				renderTreeBuilder.AddComponentParameter(85, "Type", "tough");
				renderTreeBuilder.AddComponentParameter(86, "Count", RuntimeHelpers.TypeCheck(Math.Max(1, Player.ToughCount)));
				renderTreeBuilder.AddComponentParameter(87, "AlwaysCount", RuntimeHelpers.TypeCheck(Player.ToughStacks));
				renderTreeBuilder.AddComponentParameter(88, "Large", RuntimeHelpers.TypeCheck(value: true));
				renderTreeBuilder.CloseComponent();
			}
			if (Player.Weakened)
			{
				renderTreeBuilder.OpenComponent<StatusMarker>(89);
				renderTreeBuilder.AddComponentParameter(90, "Named", RuntimeHelpers.TypeCheck(value: true));
				renderTreeBuilder.AddComponentParameter(91, "Type", "weakened");
				renderTreeBuilder.AddComponentParameter(92, "Large", RuntimeHelpers.TypeCheck(value: true));
				renderTreeBuilder.CloseComponent();
			}
			if (Player.Empowered)
			{
				renderTreeBuilder.OpenComponent<StatusMarker>(93);
				renderTreeBuilder.AddComponentParameter(94, "Named", RuntimeHelpers.TypeCheck(value: true));
				renderTreeBuilder.AddComponentParameter(95, "Type", "empowered");
				renderTreeBuilder.AddComponentParameter(96, "Large", RuntimeHelpers.TypeCheck(value: true));
				renderTreeBuilder.CloseComponent();
			}
			if (Player.Cloaked)
			{
				renderTreeBuilder.OpenComponent<StatusMarker>(97);
				renderTreeBuilder.AddComponentParameter(98, "Named", RuntimeHelpers.TypeCheck(value: true));
				renderTreeBuilder.AddComponentParameter(99, "Type", "cloaked");
				renderTreeBuilder.AddComponentParameter(100, "Large", RuntimeHelpers.TypeCheck(value: true));
				renderTreeBuilder.CloseComponent();
			}
			if (Player.Dazed)
			{
				renderTreeBuilder.OpenComponent<StatusMarker>(101);
				renderTreeBuilder.AddComponentParameter(102, "Named", RuntimeHelpers.TypeCheck(value: true));
				renderTreeBuilder.AddComponentParameter(103, "Type", "dazed");
				renderTreeBuilder.AddComponentParameter(104, "Large", RuntimeHelpers.TypeCheck(value: true));
				renderTreeBuilder.CloseComponent();
			}
			if (Player.Retaliate > 0)
			{
				renderTreeBuilder.OpenComponent<StatusMarker>(105);
				renderTreeBuilder.AddComponentParameter(106, "Named", RuntimeHelpers.TypeCheck(value: true));
				renderTreeBuilder.AddComponentParameter(107, "Type", "retaliate");
				renderTreeBuilder.AddComponentParameter(108, "Count", RuntimeHelpers.TypeCheck(Player.Retaliate));
				renderTreeBuilder.AddComponentParameter(109, "Large", RuntimeHelpers.TypeCheck(value: true));
				renderTreeBuilder.CloseComponent();
			}
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(110, "\n\n    ");
		__builder.OpenElement(111, "div");
		__builder.AddAttribute(112, "class", "identity__form");
		__builder.OpenElement(113, "span");
		__builder.AddContent(114, Player.IsHeroForm ? "Hero" : "Alter-ego");
		__builder.CloseElement();
		if (!string.IsNullOrEmpty(Player.IdentityModeLabel))
		{
			__builder.OpenElement(115, "span");
			__builder.AddAttribute(116, "class", "kw");
			__builder.AddContent(117, Player.IdentityModeLabel);
			__builder.CloseElement();
		}
		__builder.OpenComponent<KeywordChip>(118);
		__builder.AddComponentParameter(119, "Keywords", RuntimeHelpers.TypeCheck(Player.ActiveKeywords));
		__builder.AddComponentParameter(120, "Class", "identity__kw");
		__builder.CloseComponent();
		TokenDto tokenDto = Player.Tokens.FirstOrDefault((TokenDto t) => t.Type == "Discard types");
		if (tokenDto != null)
		{
			bool flag = tokenDto.Count >= 3;
			__builder.OpenElement(121, "span");
			__builder.AddAttribute(122, "class", "kw kw--hellbound " + (flag ? "is-on" : ""));
			__builder.AddAttribute(123, "title", HellboundTip(tokenDto.Count));
			__builder.AddContent(124, "Hellbound ");
			__builder.AddContent(125, flag ? "on" : $"{tokenDto.Count}/3");
			__builder.CloseElement();
		}
		if (Player.IsTextBoxBlanked)
		{
			__builder.AddMarkupContent(126, "<span class=\"kw kw--blank\" title=\"This identity's text box is blank: its abilities don't work until the effect ends\">Blank</span>");
		}
		if (!string.IsNullOrEmpty(Player.AltArtCaption))
		{
			__builder.OpenElement(127, "span");
			__builder.AddAttribute(128, "class", "kw kw--alt");
			__builder.AddAttribute(129, "title", "Alternate art, earned: " + Player.AltArtCaption);
			__builder.AddContent(130, "Alt");
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		if (Player.DealtEncounterCount > 0)
		{
			__builder.OpenElement(131, "div");
			__builder.AddAttribute(132, "class", "identity__incoming");
			__builder.AddAttribute(133, "title", Incoming);
			__builder.OpenComponent<CardBack>(134);
			__builder.AddComponentParameter(135, "Kind", "encounter");
			__builder.AddComponentParameter(136, "Count", RuntimeHelpers.TypeCheck(Player.DealtEncounterCount));
			__builder.AddComponentParameter(137, "Label", "Incoming");
			__builder.AddComponentParameter(138, "Size", "mini");
			__builder.AddComponentParameter(139, "ShowLabel", RuntimeHelpers.TypeCheck(value: false));
			__builder.CloseComponent();
			__builder.CloseElement();
		}
		__builder.CloseElement();
	}

	private static string HitPoints(int value)
	{
		if (value != int.MaxValue)
		{
			return value.ToString();
		}
		return "∞";
	}

	private static string HellboundTip(int types)
	{
		return $"Hellbound is {((types >= 3) ? "on" : "off")}: {types} different card {((types == 1) ? "type" : "types")} in the encounter discard pile. " + "With 3 or more, each Hellbound effect also happens, right after the card's main effect.";
	}

	private void FillMenu(CardMenuRequest m)
	{
		m.Name = Player.HeroName;
		m.Subtitle = (Player.IsHeroForm ? "Hero" : "Alter-ego");
		if (Player.MaxHealth > 0)
		{
			m.Health = Player.Health;
			m.MaxHealth = Player.MaxHealth;
		}
	}
}
