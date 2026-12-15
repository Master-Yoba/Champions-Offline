using System;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class VillainLedger : ComponentBase
{
	private ElementReference listEl;

	private int lastEntryCount = -1;

	[Parameter]
	public VillainLedgerDto? Ledger { get; set; }

	[Parameter]
	public bool Compact { get; set; }

	[CascadingParameter]
	public CardPeek? Peek { get; set; }

	[Inject]
	private IJSRuntime JS { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (Ledger == null || Ledger.Entries.Count <= 0)
		{
			return;
		}
		__builder.OpenElement(0, "section");
		__builder.AddAttribute(1, "class", "ledger " + (Compact ? "ledger--compact" : ""));
		__builder.AddAttribute(2, "aria-label", "What the villain phase did");
		__builder.OpenElement(3, "header");
		__builder.AddAttribute(4, "class", "ledger__head");
		__builder.AddMarkupContent(5, "<span class=\"ledger__title t-label\">Villain phase</span>\n            ");
		__builder.OpenElement(6, "span");
		__builder.AddAttribute(7, "class", "ledger__turn t-label");
		__builder.AddContent(8, "Turn ");
		__builder.AddContent(9, Ledger.Turn);
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(10, "\n\n        ");
		__builder.OpenElement(11, "ol");
		__builder.AddAttribute(12, "class", "ledger__list");
		__builder.AddElementReferenceCapture(13, (ElementReference __value) =>
		{
			listEl = __value;
		});
		int num = 0;
		foreach (VillainLedgerEntryDto entry in Ledger.Entries)
		{
			string stepType = entry.StepType;
			bool flag = ((stepType == "Forced" || stepType == "Note") ? true : false);
			bool flag2 = flag;
			if (!flag2)
			{
				num++;
			}
			int num2 = num;
			__builder.OpenElement(14, "li");
			__builder.AddAttribute(15, "class", "ledger__row " + (flag2 ? "ledger__row--note" : ""));
			__builder.OpenElement(16, "span");
			__builder.AddAttribute(17, "class", "ledger__n");
			__builder.AddContent(18, flag2 ? "▸" : num2.ToString());
			__builder.CloseElement();
			__builder.AddMarkupContent(19, "\n                    ");
			__builder.OpenElement(20, "div");
			__builder.AddAttribute(21, "class", "ledger__body");
			__builder.OpenElement(22, "div");
			__builder.AddAttribute(23, "class", "ledger__beat");
			if (!string.IsNullOrEmpty(entry.ImageUrl))
			{
				__builder.OpenElement(24, "img");
				__builder.AddAttribute(25, "class", "ledger__thumb");
				__builder.AddAttribute(26, "src", entry.ImageUrl);
				__builder.AddAttribute(27, "alt", entry.Title);
				__builder.AddAttribute(28, "data-peek");
				__builder.AddAttribute(29, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs ev) => Peek?.HoverAt(JS, ev.ClientX, ev.ClientY, entry.ImageUrl, entry.Title, wide: false)));
				__builder.AddAttribute(30, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					Peek?.Clear();
				}));
				__builder.AddAttribute(31, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs ev) => Peek?.BeginPress(entry.ImageUrl, entry.Title, wide: false, ev.PointerType)));
				__builder.AddAttribute(32, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
				{
					Peek?.EndPress();
				}));
				__builder.AddAttribute(33, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
				{
					Peek?.EndPress();
				}));
				__builder.CloseElement();
			}
			__builder.OpenElement(34, "span");
			__builder.AddAttribute(35, "class", "ledger__label");
			__builder.AddContent(36, entry.Title);
			__builder.CloseElement();
			if (!string.IsNullOrEmpty(entry.SeatName))
			{
				__builder.OpenElement(37, "span");
				__builder.AddAttribute(38, "class", "ledger__seat t-label");
				__builder.AddContent(39, SeatLabel(entry));
				__builder.CloseElement();
			}
			if (flag2)
			{
				__builder.AddMarkupContent(40, "<span class=\"ledger__forced t-label\">forced</span>");
			}
			__builder.CloseElement();
			foreach (string line in entry.Lines)
			{
				__builder.OpenElement(41, "div");
				__builder.AddAttribute(42, "class", "ledger__line");
				__builder.AddContent(43, line);
				__builder.CloseElement();
			}
			if (entry.Cards.Count > 0)
			{
				__builder.OpenElement(44, "div");
				__builder.AddAttribute(45, "class", "ledger__cards");
				foreach (VillainLedgerCardDto card in entry.Cards)
				{
					__builder.OpenElement(46, "div");
					__builder.AddAttribute(47, "class", "ledger__card");
					if (!string.IsNullOrEmpty(card.ImageUrl))
					{
						bool wide = CardShape.IsWide(card.Type);
						__builder.OpenElement(48, "img");
						__builder.AddAttribute(49, "class", "ledger__art " + (wide ? "ledger__art--wide" : ""));
						__builder.AddAttribute(50, "src", card.ImageUrl);
						__builder.AddAttribute(51, "alt", card.Name);
						__builder.AddAttribute(52, "onload", wide ? "mcUpright(this)" : null);
						__builder.AddAttribute(53, "data-peek");
						__builder.AddAttribute(54, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs ev) => Peek?.HoverAt(JS, ev.ClientX, ev.ClientY, card.ImageUrl, card.Name, wide)));
						__builder.AddAttribute(55, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
						{
							Peek?.Clear();
						}));
						__builder.AddAttribute(56, "onpointerdown", EventCallback.Factory.Create(this, (PointerEventArgs ev) => Peek?.BeginPress(card.ImageUrl, card.Name, wide, ev.PointerType)));
						__builder.AddAttribute(57, "onpointerup", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
						{
							Peek?.EndPress();
						}));
						__builder.AddAttribute(58, "onpointercancel", EventCallback.Factory.Create<PointerEventArgs>(this, () =>
						{
							Peek?.EndPress();
						}));
						__builder.CloseElement();
					}
					__builder.OpenElement(59, "div");
					__builder.AddAttribute(60, "class", "ledger__cardmeta");
					__builder.OpenElement(61, "div");
					__builder.AddAttribute(62, "class", "ledger__cardname");
					__builder.AddContent(63, card.Name);
					__builder.CloseElement();
					__builder.AddMarkupContent(64, "\n                                            ");
					__builder.OpenElement(65, "div");
					__builder.AddAttribute(66, "class", "ledger__cardnote t-label");
					if (card.Role == "boost")
					{
						__builder.OpenElement(67, "span");
						__builder.AddContent(68, BoostLabel(card.BoostIcons));
						__builder.CloseElement();
					}
					if (card.Surge)
					{
						__builder.AddMarkupContent(69, "<span class=\"ledger__surge\">surge</span>");
					}
					if (card.Cancelled)
					{
						__builder.AddMarkupContent(70, "<span class=\"ledger__cancelled\">cancelled</span>");
					}
					if (!string.IsNullOrEmpty(card.Source))
					{
						__builder.OpenElement(71, "span");
						__builder.AddAttribute(72, "class", "ledger__source");
						__builder.AddContent(73, card.Source);
						__builder.CloseElement();
					}
					__builder.CloseElement();
					if (!string.IsNullOrEmpty(card.AbilityText))
					{
						__builder.OpenElement(74, "div");
						__builder.AddAttribute(75, "class", "ledger__ability");
						__builder.AddContent(76, card.AbilityText);
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			if (entry.Outcome.Count > 0)
			{
				__builder.OpenElement(77, "div");
				__builder.AddAttribute(78, "class", "ledger__outcome");
				foreach (string item in entry.Outcome)
				{
					__builder.OpenElement(79, "div");
					__builder.AddAttribute(80, "class", "ledger__outcome-line");
					__builder.AddContent(81, item);
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		if (Ledger.Live)
		{
			__builder.AddMarkupContent(82, "<div class=\"ledger__more\" aria-hidden=\"true\">&#8943;</div>");
		}
		__builder.CloseElement();
	}

	protected override async Task OnAfterRenderAsync(bool firstRender)
	{
		int num = ((Ledger != null) ? (Ledger.Entries.Count + Ledger.Entries.Sum((VillainLedgerEntryDto e) => e.Cards.Count + e.Lines.Count + e.Outcome.Count)) : 0);
		VillainLedgerDto? ledger = Ledger;
		if (ledger == null || !ledger.Live || num == lastEntryCount)
		{
			return;
		}
		bool flag = lastEntryCount < 0;
		lastEntryCount = num;
		if (Ledger.Entries.Count == 0)
		{
			return;
		}
		try
		{
			await JS.InvokeVoidAsync("stickToBottom", listEl, flag);
		}
		catch (JSException)
		{
		}
		catch (InvalidOperationException)
		{
		}
	}

	private static string SeatLabel(VillainLedgerEntryDto entry)
	{
		switch (entry.StepType)
		{
		case "VillainActivates":
		case "MinionActivates":
			return "against " + entry.SeatName;
		case "PlayerDraws":
			return entry.SeatName + " draws";
		default:
			return entry.SeatName + "'s card";
		}
	}

	private static string BoostLabel(int icons)
	{
		return icons switch
		{
			0 => "boost · no icons",
			1 => "boost · 1 icon",
			_ => $"boost · {icons} icons",
		};
	}
}
