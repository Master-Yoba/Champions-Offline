using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class GalactusStrip : ComponentBase
{
	[Parameter]
	public GalactusMapDto? Map { get; set; }

	[Parameter]
	public List<PlayerStateDto> Players { get; set; } = new List<PlayerStateDto>();

	[Parameter]
	public int MyPlayerNumber { get; set; }

	[Parameter]
	public int ActingPlayerNumber { get; set; }

	[Parameter]
	public BoardTargeting Targeting { get; set; } = BoardTargeting.None;

	[Parameter]
	public bool CanAct { get; set; }

	[Parameter]
	public EventCallback<(string CardId, int AbilityIndex)> OnUseBoots { get; set; }

	private int DownCount => Map?.Parts.Count((GalactusPartDto p) => p.Incapacitated) ?? 0;

	private string HeadTitle => $"Galactus has {Map?.GalactusDamage} damage on him. Abilities that heal damage from Galactus spend it. " + "Click a part next to yours to move there with Mag-Boots (exhaust). Your own Incapacitated arm or torso uses its Hero Action. 4 or more parts down at stage 3 wins the game.";

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (Map == null || Map.Parts.Count <= 0)
		{
			return;
		}
		__builder.OpenElement(0, "section");
		__builder.AddAttribute(1, "class", "citymap galmap");
		__builder.AddAttribute(2, "aria-label", "Galactus");
		__builder.OpenElement(3, "div");
		__builder.AddAttribute(4, "class", "citymap__head");
		__builder.AddAttribute(5, "title", HeadTitle);
		__builder.AddMarkupContent(6, "<span class=\"citymap__title t-label\">Galactus</span>\n            ");
		__builder.OpenElement(7, "span");
		__builder.AddAttribute(8, "class", "citymap__leads");
		__builder.AddContent(9, Map.GalactusDamage);
		__builder.AddContent(10, " damage");
		__builder.CloseElement();
		if (Map.ForceField)
		{
			__builder.AddMarkupContent(11, "<span class=\"citymap__deck t-label\" title=\"Annihilating Force Field is attached to Galactus\">Force field</span>");
		}
		__builder.OpenElement(12, "span");
		__builder.AddAttribute(13, "class", "citymap__deck t-label");
		__builder.AddContent(14, DownCount);
		__builder.AddContent(15, " of 6 down");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(16, "\n\n        ");
		__builder.OpenElement(17, "div");
		__builder.AddAttribute(18, "class", "galmap__grid");
		foreach (GalactusPartDto part in Map.Parts)
		{
			string[] ids = new string[2]
			{
				part.UniqueId,
				PrintedId(part)
			};
			bool targetable = Targeting.IsTargetable(ids);
			bool actionable = CanAct && !Targeting.Active && part.ActionIndex.HasValue && Map.BootsCardId != null && MyPlayerNumber == ActingPlayerNumber;
			bool flag = part.SeatNumbers.Contains(MyPlayerNumber);
			__builder.OpenElement(19, "div");
			__builder.AddAttribute(20, "class", "galmap__cell galmap__cell--" + part.PartId + " " + (flag ? "is-mine" : ""));
			__builder.OpenComponent<Card>(21);
			__builder.AddComponentParameter(22, "Art", RuntimeHelpers.TypeCheck(part.ImageUrl));
			__builder.AddComponentParameter(23, "Name", RuntimeHelpers.TypeCheck(part.Name));
			__builder.AddComponentParameter(24, "Size", "mini");
			__builder.AddComponentParameter(25, "Class", RuntimeHelpers.TypeCheck(part.Incapacitated ? "galmap__part is-down" : "galmap__part"));
			__builder.AddComponentParameter(26, "Stunned", RuntimeHelpers.TypeCheck(part.Stunned));
			__builder.AddComponentParameter(27, "Confused", RuntimeHelpers.TypeCheck(part.Confused));
			__builder.AddComponentParameter(28, "Tough", RuntimeHelpers.TypeCheck(part.Tough));
			__builder.AddComponentParameter(29, "Actionable", RuntimeHelpers.TypeCheck(actionable));
			__builder.AddComponentParameter(30, "Targetable", RuntimeHelpers.TypeCheck(targetable));
			__builder.AddComponentParameter(31, "AriaLabel", RuntimeHelpers.TypeCheck(PartLabel(part, flag, actionable)));
			__builder.AddComponentParameter(32, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Clicked(part, ids, targetable, actionable))));
			__builder.AddAttribute(33, "Badge", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.OpenElement(34, "span");
				renderTreeBuilder.AddAttribute(35, "class", "citymap__pawns");
				renderTreeBuilder.OpenElement(36, "span");
				renderTreeBuilder.AddAttribute(37, "class", "citymap__hp");
				renderTreeBuilder.AddAttribute(38, "title", HpTitle(part));
				renderTreeBuilder.AddContent(39, part.Incapacitated ? "Down" : part.HitPoints.ToString());
				renderTreeBuilder.CloseElement();
				foreach (int seat in part.SeatNumbers)
				{
					PlayerStateDto p = Players.FirstOrDefault((PlayerStateDto x) => x.PlayerNumber == seat);
					renderTreeBuilder.OpenElement(40, "span");
					renderTreeBuilder.AddAttribute(41, "class", "citymap__pawn " + ((seat == MyPlayerNumber) ? "is-me" : ""));
					renderTreeBuilder.AddAttribute(42, "title", PawnTitle(p, seat));
					renderTreeBuilder.AddContent(43, PawnText(p, seat));
					renderTreeBuilder.CloseElement();
				}
				renderTreeBuilder.CloseElement();
			}));
			__builder.AddAttribute(44, "Markers", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				if (part.Empowered)
				{
					renderTreeBuilder.AddMarkupContent(45, "<span class=\"citymap__token\" title=\"Empowered\">E</span>");
				}
				if (part.Weakened)
				{
					renderTreeBuilder.AddMarkupContent(46, "<span class=\"citymap__token\" title=\"Weakened\">W</span>");
				}
			}));
			__builder.CloseComponent();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private static string PrintedId(GalactusPartDto part)
	{
		int num = part.ImageUrl.LastIndexOf('/');
		string text;
		if (num < 0)
		{
			text = part.ImageUrl;
		}
		else
		{
			string imageUrl = part.ImageUrl;
			int num2 = num + 1;
			text = imageUrl.Substring(num2, imageUrl.Length - num2);
		}
		string text2 = text;
		int num3 = text2.LastIndexOf('.');
		if (num3 <= 0)
		{
			return text2;
		}
		return text2.Substring(0, num3);
	}

	private Task Clicked(GalactusPartDto part, string[] ids, bool targetable, bool actionable)
	{
		if (targetable)
		{
			Targeting.Pick(ids);
			return Task.CompletedTask;
		}
		if (actionable)
		{
			string text = Map?.BootsCardId;
			if (text != null)
			{
				int? actionIndex = part.ActionIndex;
				if (actionIndex.HasValue)
				{
					int valueOrDefault = actionIndex.GetValueOrDefault();
					return OnUseBoots.InvokeAsync((text, valueOrDefault));
				}
			}
		}
		return Task.CompletedTask;
	}

	private static string HpTitle(GalactusPartDto part)
	{
		if (part.Incapacitated)
		{
			return $"Incapacitated with {part.Damage} damage. Damage dealt to it goes to Galactus.";
		}
		return $"{part.HitPoints} hit points left ({part.Damage} damage). Damage past 0 goes to Galactus.";
	}

	private static string PawnText(PlayerStateDto? p, int seat)
	{
		string text = p?.HeroName;
		if (string.IsNullOrWhiteSpace(text))
		{
			return "P" + seat;
		}
		int num = text.IndexOf(" (", StringComparison.Ordinal);
		if (num <= 0)
		{
			return text;
		}
		return text.Substring(0, num);
	}

	private static string PawnTitle(PlayerStateDto? p, int seat)
	{
		if (string.IsNullOrWhiteSpace(p?.HeroName))
		{
			return $"Player {seat}";
		}
		return $"{p.HeroName} (player {seat})";
	}

	private static string PartLabel(GalactusPartDto part, bool here, bool actionable)
	{
		string value = (part.Incapacitated ? "Incapacitated" : $"{part.HitPoints} hit points left");
		string value2 = (here ? ", you are here" : "");
		string value3 = ((actionable && !string.IsNullOrEmpty(part.ActionLabel)) ? (". Click: " + part.ActionLabel) : "");
		return $"{part.Name}, {value}{value2}{value3}";
	}
}
