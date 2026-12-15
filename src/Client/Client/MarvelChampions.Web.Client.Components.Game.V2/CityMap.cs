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

public class CityMap : ComponentBase
{
	[Parameter]
	public CityMapDto? Map { get; set; }

	[Parameter]
	public List<PlayerStateDto> Players { get; set; } = new List<PlayerStateDto>();

	[Parameter]
	public int MyPlayerNumber { get; set; }

	[Parameter]
	public int ActingPlayerNumber { get; set; }

	[Parameter]
	public BoardTargeting Targeting { get; set; } = BoardTargeting.None;

	[Parameter]
	public EventCallback<CardDto> OnUseAbility { get; set; }

	private int MyLocation => Players.FirstOrDefault((PlayerStateDto p) => p.PlayerNumber == MyPlayerNumber)?.LocationNumber ?? 0;

	private string HeadTitle
	{
		get
		{
			CityMapDto? map = Map;
			return ((map != null && map.LeadsNeeded > 0) ? $"Gang War advances when {Map.LeadsNeeded} leads are solved. " : "") + $"{Map?.LeadsDeckCount} cards left in the Leads deck. " + "Click a neighbouring location to move there (exhaust a character or spend 1 resource); click your own to use it.";
		}
	}

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (Map == null || Map.Rows.Count <= 0)
		{
			return;
		}
		__builder.OpenElement(0, "section");
		__builder.AddAttribute(1, "class", "citymap");
		__builder.AddAttribute(2, "aria-label", "The city");
		__builder.OpenElement(3, "div");
		__builder.AddAttribute(4, "class", "citymap__head");
		__builder.AddAttribute(5, "title", HeadTitle);
		__builder.AddMarkupContent(6, "<span class=\"citymap__title t-label\">The city</span>");
		if (Map.LeadsNeeded > 0)
		{
			__builder.OpenElement(7, "span");
			__builder.AddAttribute(8, "class", "citymap__leads");
			__builder.AddContent(9, "Leads ");
			__builder.AddContent(10, Map.LeadsCompleted);
			__builder.AddContent(11, "/");
			__builder.AddContent(12, Map.LeadsNeeded);
			__builder.CloseElement();
		}
		else if (Map.LeadsCompleted > 0)
		{
			__builder.OpenElement(13, "span");
			__builder.AddAttribute(14, "class", "citymap__leads");
			__builder.AddContent(15, "Leads ");
			__builder.AddContent(16, Map.LeadsCompleted);
			__builder.CloseElement();
		}
		__builder.OpenElement(17, "span");
		__builder.AddAttribute(18, "class", "citymap__deck t-label");
		__builder.AddContent(19, "Deck ");
		__builder.AddContent(20, Map.LeadsDeckCount);
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(21, "\n\n        ");
		__builder.OpenElement(22, "div");
		__builder.AddAttribute(23, "class", "citymap__grid");
		foreach (CityRowDto row in Map.Rows)
		{
			bool flag = row.Cells.Any((CityCellDto c) => c.Number == MyLocation);
			__builder.OpenElement(24, "div");
			__builder.AddAttribute(25, "class", "citymap__row " + (flag ? "is-mine" : ""));
			foreach (CityCellDto cell in row.Cells)
			{
				CardDto card = cell.Card;
				if (card == null)
				{
					continue;
				}
				string[] ids = new string[2]
				{
					card.UniqueId.ToString(),
					card.CardId
				};
				bool targetable = Targeting.IsTargetable(ids);
				bool actionable = !Targeting.Active && card.CanUseAbility && MyPlayerNumber == ActingPlayerNumber;
				bool flag2 = cell.Number == MyLocation;
				__builder.OpenElement(26, "div");
				__builder.AddAttribute(27, "class", "citymap__cell");
				__builder.OpenComponent<Card>(28);
				__builder.AddComponentParameter(29, "Art", RuntimeHelpers.TypeCheck(card.ImageUrl));
				__builder.AddComponentParameter(30, "Name", RuntimeHelpers.TypeCheck(card.Name));
				__builder.AddComponentParameter(31, "Size", "mini");
				__builder.AddComponentParameter(32, "Class", RuntimeHelpers.TypeCheck(flag2 ? "citymap__loc is-here" : "citymap__loc"));
				__builder.AddComponentParameter(33, "Actionable", RuntimeHelpers.TypeCheck(actionable));
				__builder.AddComponentParameter(34, "Targetable", RuntimeHelpers.TypeCheck(targetable));
				__builder.AddComponentParameter(35, "AriaLabel", RuntimeHelpers.TypeCheck(CellLabel(cell, flag2, actionable)));
				__builder.AddComponentParameter(36, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Clicked(card, ids, targetable, actionable))));
				__builder.AddAttribute(37, "Badge", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					if (cell.SeatNumbers.Count > 0)
					{
						renderTreeBuilder.OpenElement(38, "span");
						renderTreeBuilder.AddAttribute(39, "class", "citymap__pawns");
						foreach (int seat in cell.SeatNumbers)
						{
							PlayerStateDto p = Players.FirstOrDefault((PlayerStateDto x) => x.PlayerNumber == seat);
							renderTreeBuilder.OpenElement(40, "span");
							renderTreeBuilder.AddAttribute(41, "class", "citymap__pawn " + ((seat == MyPlayerNumber) ? "is-me" : ""));
							renderTreeBuilder.AddAttribute(42, "title", PawnTitle(p, seat));
							renderTreeBuilder.AddContent(43, PawnText(p, seat));
							renderTreeBuilder.CloseElement();
						}
						renderTreeBuilder.CloseElement();
					}
				}));
				__builder.AddAttribute(44, "Markers", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					foreach (TokenDto item in card.Tokens.Where((TokenDto t) => t.Count > 0))
					{
						renderTreeBuilder.OpenElement(45, "span");
						renderTreeBuilder.AddAttribute(46, "class", "citymap__token");
						renderTreeBuilder.AddAttribute(47, "title", item.Type);
						renderTreeBuilder.AddContent(48, item.Count);
						renderTreeBuilder.CloseElement();
					}
				}));
				__builder.CloseComponent();
				List<CardDto> attachedCards = card.AttachedCards;
				if (attachedCards != null && attachedCards.Count > 0)
				{
					__builder.OpenElement(49, "div");
					__builder.AddAttribute(50, "class", "citymap__atts");
					foreach (CardDto att in card.AttachedCards)
					{
						__builder.OpenComponent<Card>(51);
						__builder.AddComponentParameter(52, "Art", RuntimeHelpers.TypeCheck(att.ImageUrl));
						__builder.AddComponentParameter(53, "Name", RuntimeHelpers.TypeCheck(att.Name));
						__builder.AddComponentParameter(54, "Size", "mini");
						__builder.AddComponentParameter(55, "Class", RuntimeHelpers.TypeCheck((att.Type == "Minion") ? "citymap__att citymap__att--enemy" : "citymap__att"));
						__builder.AddComponentParameter(56, "Actionable", RuntimeHelpers.TypeCheck(att.CanUseAbility && MyPlayerNumber == ActingPlayerNumber && !Targeting.Active));
						__builder.AddComponentParameter(57, "AriaLabel", RuntimeHelpers.TypeCheck((att.Type == "Minion") ? (att.Name + ", an enemy waiting at " + card.Name + " (engages whoever enters)") : (att.Name + ", on " + card.Name)));
						__builder.AddComponentParameter(58, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Clicked(att, new string[2]
						{
							att.UniqueId.ToString(),
							att.CardId
						}, Targeting.IsTargetable(att.UniqueId.ToString(), att.CardId), att.CanUseAbility && MyPlayerNumber == ActingPlayerNumber && !Targeting.Active))));
						__builder.CloseComponent();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			VillainStateDto capo = row.Capo;
			if (capo != null)
			{
				__builder.OpenComponent<Card>(59);
				__builder.AddComponentParameter(60, "Art", RuntimeHelpers.TypeCheck(capo.ImageUrl));
				__builder.AddComponentParameter(61, "Name", RuntimeHelpers.TypeCheck(capo.Name));
				__builder.AddComponentParameter(62, "Size", "mini");
				__builder.AddComponentParameter(63, "Class", "citymap__capo");
				__builder.AddComponentParameter(64, "Stunned", RuntimeHelpers.TypeCheck(capo.Stunned));
				__builder.AddComponentParameter(65, "Confused", RuntimeHelpers.TypeCheck(capo.Confused));
				__builder.AddComponentParameter(66, "Tough", RuntimeHelpers.TypeCheck(capo.Tough));
				__builder.AddComponentParameter(67, "AriaLabel", RuntimeHelpers.TypeCheck(CapoLabel(row, flag)));
				__builder.AddAttribute(68, "Badge", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					renderTreeBuilder.OpenElement(69, "span");
					renderTreeBuilder.AddAttribute(70, "class", "citymap__hp");
					renderTreeBuilder.AddAttribute(71, "title", "Hit points");
					renderTreeBuilder.AddContent(72, capo.Health);
					renderTreeBuilder.CloseElement();
				}));
				__builder.AddAttribute(73, "Markers", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
				{
					if (row.QuellCounters > 0)
					{
						renderTreeBuilder.OpenElement(74, "span");
						renderTreeBuilder.AddAttribute(75, "class", "citymap__token");
						renderTreeBuilder.AddAttribute(76, "title", "Quell counters");
						renderTreeBuilder.AddContent(77, "Q");
						renderTreeBuilder.AddContent(78, row.QuellCounters);
						renderTreeBuilder.CloseElement();
					}
				}));
				__builder.CloseComponent();
			}
			else
			{
				__builder.AddMarkupContent(79, "<div class=\"card card--mini citymap__nocapo\" aria-label=\"No capo in this turf\"></div>");
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private Task Clicked(CardDto card, string[] ids, bool targetable, bool actionable)
	{
		if (targetable)
		{
			Targeting.Pick(ids);
			return Task.CompletedTask;
		}
		if (!actionable)
		{
			return Task.CompletedTask;
		}
		return OnUseAbility.InvokeAsync(card);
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

	private static string CapoLabel(CityRowDto row, bool myTurf)
	{
		if (row.Capo != null)
		{
			return $"{row.Capo.Name}'s turf, {row.Capo.Health} of {row.Capo.MaxHealth} hit points" + ((row.QuellCounters > 0) ? $", {row.QuellCounters} quell counter{((row.QuellCounters == 1) ? "" : "s")}" : "") + (myTurf ? ". Your turf: this capo is your villain." : ".");
		}
		return "No capo in this turf";
	}

	private string CellLabel(CityCellDto cell, bool here, bool actionable)
	{
		string text = string.Join(", ", cell.SeatNumbers.Select((int s) => PawnTitle(Players.FirstOrDefault((PlayerStateDto p) => p.PlayerNumber == s), s)));
		return "Location " + cell.Label + ", " + cell.Card?.Name + (here ? ", you are here" : "") + ((text.Length > 0) ? (", occupied by " + text) : "") + ((!actionable) ? "" : (here ? ", ability available" : ", you can move here"));
	}
}
