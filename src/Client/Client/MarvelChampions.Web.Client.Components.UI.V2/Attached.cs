using System;
using System.Collections.Generic;
using System.Linq;
using MarvelChampions.Web.Client.Components.Game.V2;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public class Attached : ComponentBase
{
	private static readonly HashSet<string> PlayerTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Upgrade", "Support", "Ally", "Event", "Resource" };

	[Parameter]
	public List<CardDto>? Cards { get; set; }

	[Parameter]
	public BoardTargeting Targeting { get; set; } = BoardTargeting.None;

	[Parameter]
	public EventCallback<CardDto> OnUseAbility { get; set; }

	[Parameter]
	public IReadOnlySet<string>? UsableIds { get; set; }

	[Parameter]
	public EventCallback OnHostPick { get; set; }

	[Parameter]
	public EventCallback OnHostUse { get; set; }

	[Parameter]
	public string Owner { get; set; } = "auto";

	[CascadingParameter]
	public CardPeek? Peek { get; set; }

	[CascadingParameter(Name = "TextBlanked")]
	public HashSet<Guid>? TextBlanked { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		List<CardDto> cards = Cards;
		if (cards == null || cards.Count <= 0)
		{
			return;
		}
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "attached");
		foreach (CardDto c in Cards)
		{
			string[] ids = new string[2]
			{
				c.UniqueId.ToString(),
				c.CardId
			};
			bool flag = Targeting.IsTargetable(ids);
			bool flag2 = Targeting.IsChosen(ids);
			bool flag3 = !flag && OnHostPick.HasDelegate;
			bool flag4 = !flag && !flag3 && OnUseAbility.HasDelegate && ((UsableIds != null) ? UsableIds.Contains(c.UniqueId.ToString()) : c.CanUseAbility);
			bool flag5 = !flag && !flag3 && !flag4 && OnHostUse.HasDelegate;
			__builder.OpenElement(2, "div");
			__builder.AddAttribute(3, "data-uid", c.UniqueId);
			__builder.AddAttribute(4, "class", "attached__item " + (IsMine(c) ? "attached__item--mine" : "") + " " + (flag ? "is-targetable" : "") + " " + (flag2 ? "is-targeted" : "") + " " + ((flag4 | flag5) ? "is-usable" : "") + " " + (flag3 ? "is-host-pick" : ""));
			__builder.AddAttribute(5, "title", Tooltip(c));
			__builder.AddAttribute(6, "role", (flag | flag4 | flag5) ? "button" : null);
			RenderTreeBuilder renderTreeBuilder = __builder;
			EventCallbackFactory factory = EventCallback.Factory;
			Attached receiver = this;
			EventCallback callback;
			if (flag)
			{
				callback = EventCallback.Factory.Create(this, () => Targeting.Pick(ids));
			}
			else if (flag4)
			{
				callback = EventCallback.Factory.Create(this, () => OnUseAbility.InvokeAsync(c));
			}
			else if (flag3)
			{
				callback = OnHostPick;
			}
			else
			{
				callback = (flag5 ? OnHostUse : EventCallback.Factory.Create(this, () =>
				{
					Read(c);
				}));
			}
			renderTreeBuilder.AddAttribute(7, "onclick", factory.Create<MouseEventArgs>(receiver, callback));
			__builder.AddEventStopPropagationAttribute(8, "onclick", value: true);
			__builder.AddAttribute(9, "data-peek");
			__builder.AddAttribute(10, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => Peek?.HoverAt(JS, e.ClientX, e.ClientY, c.ImageUrl, c.Name, wide: false)));
			__builder.AddAttribute(11, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				Peek?.Clear();
			}));
			__builder.AddAttribute(12, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs e) => Peek?.BeginPress(c.ImageUrl, c.Name, wide: false, e.PointerType)));
			__builder.AddAttribute(13, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
			{
				Peek?.EndPress();
			}));
			__builder.AddAttribute(14, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
			{
				Peek?.EndPress();
			}));
			if (!string.IsNullOrEmpty(c.ImageUrl))
			{
				__builder.OpenElement(15, "img");
				__builder.AddAttribute(16, "class", "attached__art");
				__builder.AddAttribute(17, "src", c.ImageUrl);
				__builder.AddAttribute(18, "alt");
				__builder.AddAttribute(19, "loading", "lazy");
				__builder.CloseElement();
			}
			__builder.OpenElement(20, "span");
			__builder.AddAttribute(21, "class", "attached__name");
			__builder.AddContent(22, c.Name);
			__builder.CloseElement();
			HashSet<Guid>? textBlanked = TextBlanked;
			if (textBlanked != null && textBlanked.Contains(c.UniqueId))
			{
				__builder.AddMarkupContent(23, "<span class=\"kw kw--blank attached__blank\" title=\"This card's text box is blank: its abilities don't work until the effect ends\">Blank</span>");
			}
			if (!string.IsNullOrEmpty(c.OwnerName))
			{
				__builder.OpenElement(24, "span");
				__builder.AddAttribute(25, "class", "attached__owner");
				__builder.AddContent(26, c.OwnerName);
				__builder.CloseElement();
			}
			int? maxHealth = c.MaxHealth;
			if (maxHealth.HasValue && maxHealth.GetValueOrDefault() > 0)
			{
				__builder.OpenElement(27, "span");
				__builder.AddAttribute(28, "class", "attached__hp " + ((c.Health < c.MaxHealth) ? "is-hurt" : ""));
				__builder.AddContent(29, c.Health);
				__builder.CloseElement();
			}
			int num = Counters(c);
			if (num > 0)
			{
				__builder.OpenElement(30, "span");
				__builder.AddAttribute(31, "class", "attached__n");
				__builder.AddContent(32, num);
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
	}

	private bool IsMine(CardDto c)
	{
		string owner = Owner;
		if (!(owner == "mine"))
		{
			if (owner == "encounter")
			{
				return false;
			}
			return PlayerTypes.Contains(c.Type ?? c.CardType ?? "");
		}
		return true;
	}

	private static int Counters(CardDto c)
	{
		return c.Tokens?.Sum((TokenDto t) => t.Count) ?? 0;
	}

	private static string Tooltip(CardDto c)
	{
		List<string> list = (from t in c.Tokens ?? new List<TokenDto>()
			where t.Count > 0
			select $"{t.Count} {t.Type} counter{((t.Count == 1) ? "" : "s")}").ToList();
		string text = ((list.Count > 0) ? (" (" + string.Join(", ", list) + ")") : "");
		int? maxHealth = c.MaxHealth;
		string text2 = ((maxHealth.HasValue && maxHealth.GetValueOrDefault() > 0) ? $" [{c.Health}/{c.MaxHealth} health]" : "");
		string text3 = (string.IsNullOrEmpty(c.OwnerName) ? "" : (" (" + c.OwnerName + "'s card)"));
		if (!string.IsNullOrEmpty(c.AbilityText))
		{
			return $"{c.Name}{text3}{text2}{text}: {c.AbilityText}";
		}
		return c.Name + text3 + text2 + text;
	}

	private void Read(CardDto c)
	{
		if (Peek != null && !string.IsNullOrEmpty(c.ImageUrl))
		{
			Peek.SetFace(c.ImageUrl, hideFlip: false, null, thirdSide: false);
			Peek.Pin(c.ImageUrl, c.Name, wide: false);
		}
	}
}
