using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Shared.Contracts;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class SeatBar : ComponentBase
{
	[Parameter]
	public List<PlayerStateDto> Players { get; set; } = new List<PlayerStateDto>();

	[Parameter]
	public string? MyPlayerId { get; set; }

	[Parameter]
	public string? ViewingId { get; set; }

	[Parameter]
	public EventCallback<string> OnView { get; set; }

	[Parameter]
	public int FirstPlayerNumber { get; set; } = 1;

	[Parameter]
	public bool PlayerPhase { get; set; } = true;

	[Parameter]
	public bool Online { get; set; }

	[Parameter]
	public bool WaitForAbsent { get; set; }

	[Parameter]
	public HashSet<string>? CanActByRequest { get; set; }

	[Parameter]
	public int AttackedSeat { get; set; }

	[Parameter]
	public int AskedSeat { get; set; }

	[Parameter]
	public List<GameAreaDto>? Areas { get; set; }

	[Parameter]
	public bool ShowAreaChips { get; set; } = true;

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (Players.Count <= 1)
		{
			return;
		}
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "seats");
		__builder.AddAttribute(2, "role", "tablist");
		__builder.AddAttribute(3, "aria-label", "Players");
		foreach (PlayerStateDto p in Players)
		{
			bool flag = p.PlayerId == MyPlayerId;
			bool flag2 = p.PlayerId == ViewingId;
			HashSet<string>? canActByRequest = CanActByRequest;
			bool flag3 = canActByRequest != null && canActByRequest.Contains(p.PlayerId) && !p.IsActivePlayer;
			bool flag4 = AttackedSeat > 0 && p.PlayerNumber == AttackedSeat;
			bool flag5 = AskedSeat > 0 && p.PlayerNumber == AskedSeat;
			__builder.OpenElement(4, "button");
			__builder.AddAttribute(5, "type", "button");
			__builder.AddAttribute(6, "role", "tab");
			__builder.AddAttribute(7, "data-peek-through");
			__builder.AddAttribute(8, "aria-selected", flag2);
			__builder.AddAttribute(9, "class", "seat " + SeatHue.Css(p.Aspect) + " " + (flag2 ? "is-shown" : "") + " " + ((p.IsActivePlayer && PlayerPhase) ? "is-acting" : "") + " " + (flag4 ? "is-attacked" : "") + " " + (flag5 ? "is-asked" : "") + " " + ((p.HeroRingTier > 0) ? ("seat--ring seat--ring-" + NameplateTiers.Css(p.HeroRingTier)) : ""));
			__builder.AddAttribute(10, "title", Title(p, flag));
			__builder.AddAttribute(11, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnView.InvokeAsync(p.PlayerId)));
			string text = (p.IsHeroForm ? p.HeroImageUrl : p.AlterEgoImageUrl);
			if (text != null && text.Length > 0)
			{
				__builder.OpenElement(12, "img");
				__builder.AddAttribute(13, "class", "seat__face");
				__builder.AddAttribute(14, "src", text);
				__builder.AddAttribute(15, "alt");
				__builder.CloseElement();
			}
			__builder.OpenElement(16, "span");
			__builder.AddAttribute(17, "class", "seat__who");
			__builder.OpenElement(18, "span");
			__builder.AddAttribute(19, "class", "seat__name");
			__builder.AddMarkupContent(20, "<i class=\"seat__hue\" aria-hidden=\"true\"></i>");
			__builder.AddContent(21, Hero(p.HeroName));
			__builder.CloseElement();
			__builder.AddMarkupContent(22, "\n                    ");
			__builder.OpenElement(23, "span");
			__builder.AddAttribute(24, "class", "seat__tags");
			if (flag)
			{
				__builder.AddMarkupContent(25, "<span class=\"seat__tag seat__tag--you\">You</span>");
			}
			if (p.PlayerNumber == FirstPlayerNumber)
			{
				__builder.AddMarkupContent(26, "<span class=\"seat__tag\" title=\"First player\">1st</span>");
			}
			__builder.CloseElement();
			if (p.IsActivePlayer && PlayerPhase)
			{
				__builder.OpenElement(27, "span");
				__builder.AddAttribute(28, "class", "seat__turn " + (flag ? "seat__turn--mine" : ""));
				__builder.AddContent(29, flag ? "your turn" : "turn");
				__builder.CloseElement();
			}
			if (flag3)
			{
				__builder.AddMarkupContent(30, "<span class=\"seat__offer\" title=\"Can act now: an ability or an event\">can act</span>");
			}
			if (flag4)
			{
				__builder.AddMarkupContent(31, "<span class=\"seat__hit\" title=\"Being attacked\">attacked</span>");
			}
			__builder.CloseElement();
			if (Online && (!string.IsNullOrWhiteSpace(p.PlayerName) || p.PlayerTitle != null))
			{
				__builder.OpenElement(32, "span");
				__builder.AddAttribute(33, "class", "seat__player");
				if (!string.IsNullOrWhiteSpace(p.PlayerName))
				{
					__builder.OpenElement(34, "span");
					__builder.AddAttribute(35, "class", "seat__player-name");
					__builder.AddContent(36, p.PlayerName);
					__builder.CloseElement();
				}
				NameplateDto playerTitle = p.PlayerTitle;
				if (playerTitle != null)
				{
					string title = playerTitle.Title;
					if (title != null && title.Length > 0)
					{
						__builder.OpenElement(37, "span");
						__builder.AddAttribute(38, "class", "seat__title np-tier--" + NameplateTiers.Css(playerTitle.Tier));
						__builder.AddContent(39, playerTitle.Title);
						__builder.CloseElement();
					}
				}
				__builder.CloseElement();
			}
			__builder.OpenElement(40, "span");
			__builder.AddAttribute(41, "class", "seat__row");
			__builder.OpenElement(42, "span");
			__builder.AddAttribute(43, "class", "seat__hp t-num");
			__builder.AddContent(44, (p.Health == int.MaxValue) ? "∞" : p.Health.ToString());
			if (p.MaxHealth != int.MaxValue)
			{
				__builder.OpenElement(45, "span");
				__builder.AddAttribute(46, "class", "t-num__of");
				__builder.AddContent(47, "/");
				__builder.AddContent(48, p.MaxHealth);
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(49, "\n                    ");
			__builder.OpenElement(50, "span");
			__builder.AddAttribute(51, "class", "seat__tags seat__tags--row");
			if (flag)
			{
				__builder.AddMarkupContent(52, "<span class=\"seat__tag seat__tag--you\">You</span>");
			}
			if (p.PlayerNumber == FirstPlayerNumber)
			{
				__builder.AddMarkupContent(53, "<span class=\"seat__tag\" title=\"First player\">1st</span>");
			}
			__builder.CloseElement();
			__builder.AddMarkupContent(54, "\n                    ");
			__builder.OpenElement(55, "span");
			__builder.AddAttribute(56, "class", "t-tiny t-ink-3");
			__builder.AddContent(57, p.IsHeroForm ? "Hero" : "Alter-ego");
			string identityModeLabel = p.IdentityModeLabel;
			__builder.AddContent(58, (identityModeLabel != null && identityModeLabel.Length > 0) ? (", " + identityModeLabel) : "");
			__builder.CloseElement();
			string text2 = AreaLabel(p);
			if (text2 != null)
			{
				__builder.OpenElement(59, "span");
				__builder.AddAttribute(60, "class", "seat__area");
				__builder.AddAttribute(61, "title", "Game area");
				__builder.AddContent(62, text2);
				__builder.CloseElement();
			}
			__builder.OpenElement(63, "span");
			__builder.AddAttribute(64, "class", "seat__marks");
			if (p.StunnedCount > 0)
			{
				__builder.OpenComponent<StatusMarker>(65);
				__builder.AddComponentParameter(66, "Type", "stunned");
				__builder.AddComponentParameter(67, "Count", RuntimeHelpers.TypeCheck(p.StunnedCount));
				__builder.AddComponentParameter(68, "Active", RuntimeHelpers.TypeCheck(p.Stunned));
				__builder.CloseComponent();
			}
			if (p.ConfusedCount > 0)
			{
				__builder.OpenComponent<StatusMarker>(69);
				__builder.AddComponentParameter(70, "Type", "confused");
				__builder.AddComponentParameter(71, "Count", RuntimeHelpers.TypeCheck(p.ConfusedCount));
				__builder.AddComponentParameter(72, "Active", RuntimeHelpers.TypeCheck(p.Confused));
				__builder.CloseComponent();
			}
			if (p.Tough)
			{
				__builder.OpenComponent<StatusMarker>(73);
				__builder.AddComponentParameter(74, "Type", "tough");
				__builder.AddComponentParameter(75, "Count", RuntimeHelpers.TypeCheck(Math.Max(1, p.ToughCount)));
				__builder.AddComponentParameter(76, "AlwaysCount", RuntimeHelpers.TypeCheck(p.ToughStacks));
				__builder.CloseComponent();
			}
			if (p.Weakened)
			{
				__builder.OpenComponent<StatusMarker>(77);
				__builder.AddComponentParameter(78, "Type", "weakened");
				__builder.CloseComponent();
			}
			if (p.Cloaked)
			{
				__builder.OpenComponent<StatusMarker>(79);
				__builder.AddComponentParameter(80, "Type", "cloaked");
				__builder.CloseComponent();
			}
			if (p.Dazed)
			{
				__builder.OpenComponent<StatusMarker>(81);
				__builder.AddComponentParameter(82, "Type", "dazed");
				__builder.CloseComponent();
			}
			if (p.Threat > 0)
			{
				__builder.OpenComponent<Token>(83);
				__builder.AddComponentParameter(84, "Icon", "threat");
				__builder.AddComponentParameter(85, "Count", RuntimeHelpers.TypeCheck(p.Threat));
				__builder.AddComponentParameter(86, "Tooltip", RuntimeHelpers.TypeCheck(ThreatTip(p.Threat)));
				__builder.CloseComponent();
			}
			if (!p.Ready)
			{
				__builder.AddMarkupContent(87, "<span class=\"t-tiny t-ink-3\">exhausted</span>");
			}
			if (Online && !p.IsConnected)
			{
				__builder.OpenElement(88, "span");
				__builder.AddAttribute(89, "class", "seat__off");
				__builder.AddAttribute(90, "title", WaitForAbsent ? "Not here. The table waits for them." : "Lost connection. Their turn is passed after 2 minutes away.");
				__builder.AddContent(91, "offline");
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		if (ShowAreaChips)
		{
			List<GameAreaDto> areas = Areas;
			if (areas != null && areas.Count > 0)
			{
				__builder.OpenComponent<GameAreaStrip>(92);
				__builder.AddComponentParameter(93, "Areas", RuntimeHelpers.TypeCheck(Areas));
				__builder.AddComponentParameter(94, "Players", RuntimeHelpers.TypeCheck(Players));
				__builder.AddComponentParameter(95, "ViewedAreaId", RuntimeHelpers.TypeCheck(Players.FirstOrDefault((PlayerStateDto s) => s.PlayerId == ViewingId)?.GameAreaId));
				__builder.AddComponentParameter(96, "OnView", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnView)));
				__builder.CloseComponent();
			}
		}
		__builder.CloseElement();
	}

	private static string ThreatTip(int threat)
	{
		return $"{threat} threat on this identity";
	}

	private string? AreaLabel(PlayerStateDto p)
	{
		List<GameAreaDto> areas = Areas;
		if (areas == null || areas.Count <= 0)
		{
			return null;
		}
		return Areas.FirstOrDefault((GameAreaDto a) => a.Id == p.GameAreaId)?.Label;
	}

	private string Title(PlayerStateDto p, bool mine)
	{
		string value = (mine ? "your board" : (p.PlayerName + "'s board"));
		string value2 = (p.IsActivePlayer ? ", taking their turn" : "");
		string value3 = ((p.PlayerNumber == FirstPlayerNumber) ? ", first player" : "");
		string value4 = (string.IsNullOrEmpty(p.Aspect) ? "" : (" " + p.Aspect + ","));
		string text = $"Show {value}: {Hero(p.HeroName)},{value4}{((p.MaxHealth == int.MaxValue) ? "unlimited" : $"{p.Health} of {p.MaxHealth}")} health{value2}{value3}";
		if (p.HeroRingTier > 0)
		{
			text = text + "\n" + NameplateTiers.Name(p.HeroRingTier) + " nameplate with " + Hero(p.HeroName);
		}
		NameplateDto playerTitle = p.PlayerTitle;
		if (playerTitle != null)
		{
			if (!string.IsNullOrEmpty(playerTitle.Title))
			{
				text = text + "\n" + playerTitle.Title + ": " + playerTitle.Describe();
			}
			if (playerTitle.BadgeCount > 0)
			{
				text = text + "\n" + playerTitle.BadgeText;
			}
		}
		return text;
	}

	private static string Hero(string name)
	{
		return Regex.Replace(name ?? "", "\\s*\\((Hero|Alter-?Ego)\\)$", "", RegexOptions.IgnoreCase);
	}
}
