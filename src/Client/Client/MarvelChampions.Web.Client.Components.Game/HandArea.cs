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
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Components.Game;

public class HandArea : ComponentBase
{
	private readonly List<Guid> _order = new List<Guid>();

	private Guid? _draggingId;

	[Parameter]
	public List<CardDto> Cards { get; set; } = new List<CardDto>();

	[Parameter]
	public string? OwnerName { get; set; }

	[Parameter]
	public bool IsDiscardPhase { get; set; }

	[Parameter]
	public int HandSizeLimit { get; set; } = 6;

	[Parameter]
	public EventCallback<(CardDto? card, double x, double y)> OnCardHover { get; set; }

	[Parameter]
	public EventCallback<(CardDto card, double x, double y)> OnCardClick { get; set; }

	private IEnumerable<CardDto> OrderedCards
	{
		get
		{
			Dictionary<Guid, CardDto> byId = new Dictionary<Guid, CardDto>();
			foreach (CardDto card in Cards)
			{
				byId[card.UniqueId] = card;
			}
			foreach (Guid item in _order)
			{
				if (byId.TryGetValue(item, out CardDto value))
				{
					yield return value;
				}
			}
			foreach (CardDto card2 in Cards)
			{
				if (!_order.Contains(card2.UniqueId))
				{
					yield return card2;
				}
			}
		}
	}

	[Inject]
	private IJSRuntime JSRuntime { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "hand-area");
		__builder.OpenElement(2, "div");
		__builder.AddAttribute(3, "class", "hand-header");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "hand-info");
		__builder.OpenElement(6, "h6");
		__builder.AddContent(7, string.IsNullOrEmpty(OwnerName) ? "Your Hand" : (OwnerName + "'s Hand"));
		__builder.AddContent(8, " (");
		__builder.AddContent(9, Cards.Count);
		__builder.AddContent(10, " cards)");
		__builder.CloseElement();
		if (HandSizeLimit > 0)
		{
			__builder.OpenElement(11, "div");
			__builder.AddAttribute(12, "class", "hand-limit-indicator " + GetHandLimitClass());
			__builder.OpenElement(13, "span");
			__builder.AddAttribute(14, "class", "limit-bar");
			__builder.OpenElement(15, "span");
			__builder.AddAttribute(16, "class", "limit-fill");
			__builder.AddAttribute(17, "style", "width: " + GetHandLimitPercentage() + "%");
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(18, "\n                    ");
			__builder.OpenElement(19, "span");
			__builder.AddAttribute(20, "class", "limit-text");
			__builder.AddContent(21, Cards.Count);
			__builder.AddContent(22, " / ");
			__builder.AddContent(23, HandSizeLimit);
			__builder.CloseElement();
			if (Cards.Count > HandSizeLimit)
			{
				__builder.OpenElement(24, "span");
				__builder.AddAttribute(25, "class", "limit-warning");
				__builder.OpenComponent<Icon>(26);
				__builder.AddComponentParameter(27, "Name", "alert-triangle");
				__builder.AddComponentParameter(28, "Size", RuntimeHelpers.TypeCheck(12));
				__builder.CloseComponent();
				__builder.AddContent(29, " Over limit!");
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(30, "\n\n    ");
		__builder.OpenElement(31, "div");
		__builder.AddAttribute(32, "class", "hand-cards");
		foreach (CardDto card in OrderedCards)
		{
			__builder.OpenElement(33, "div");
			__builder.AddAttribute(34, "class", "hand-card-wrapper " + (card.CanPlay ? "playable" : "not-playable") + " " + (card.IsPhantom ? "phantom" : "") + " " + ((_draggingId == card.UniqueId) ? "dragging" : ""));
			__builder.AddAttribute(35, "draggable", "true");
			__builder.AddAttribute(36, "ondragstart", EventCallback.Factory.Create<DragEventArgs>(this, () =>
			{
				StartDrag(card);
			}));
			__builder.AddAttribute(37, "ondragend", EventCallback.Factory.Create<DragEventArgs>((object)this, (Action)EndDrag));
			__builder.AddAttribute(38, "ondragover", EventCallback.Factory.Create<DragEventArgs>(this, () =>
			{
				DragOver(card);
			}));
			__builder.AddEventPreventDefaultAttribute(39, "ondragover", value: true);
			__builder.AddAttribute(40, "ondrop", EventCallback.Factory.Create<DragEventArgs>((object)this, (Action)EndDrag));
			__builder.AddEventPreventDefaultAttribute(41, "ondrop", value: true);
			__builder.AddAttribute(42, "onmouseenter", EventCallback.Factory.Create(this, (MouseEventArgs e) => HoverCard(card, e)));
			__builder.AddAttribute(43, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () => ClearHover()));
			__builder.AddAttribute(44, "onclick", EventCallback.Factory.Create(this, (MouseEventArgs e) => HandleCardClick(card, e)));
			__builder.AddEventStopPropagationAttribute(45, "onclick", value: true);
			__builder.SetKey(card.UniqueId);
			__builder.OpenElement(46, "div");
			__builder.AddAttribute(47, "id", "card-" + (card.CardId ?? card.Name.Replace(" ", "-")));
			__builder.AddAttribute(48, "class", "hand-card " + GetCardTypeClass(card) + " " + (card.CanPlay ? "card-playable" : "card-not-playable"));
			if (!string.IsNullOrEmpty(card.ImageUrl))
			{
				__builder.OpenElement(49, "img");
				__builder.AddAttribute(50, "src", card.ImageUrl);
				__builder.AddAttribute(51, "alt", card.Name);
				__builder.AddAttribute(52, "class", "card-image");
				__builder.AddAttribute(53, "draggable", "false");
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(54, "div");
				__builder.AddAttribute(55, "class", "card-fallback");
				__builder.OpenElement(56, "div");
				__builder.AddAttribute(57, "class", "cost-badge");
				__builder.AddContent(58, card.Cost);
				__builder.CloseElement();
				__builder.AddMarkupContent(59, "\n                            ");
				__builder.OpenElement(60, "div");
				__builder.AddAttribute(61, "class", "card-name");
				__builder.AddContent(62, card.Name);
				__builder.CloseElement();
				__builder.AddMarkupContent(63, "\n                            ");
				__builder.OpenElement(64, "div");
				__builder.AddAttribute(65, "class", "card-type");
				__builder.AddContent(66, card.Type);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.OpenElement(67, "div");
			__builder.AddAttribute(68, "class", "card-cost-overlay");
			__builder.AddContent(69, card.Cost);
			__builder.CloseElement();
			if (card.Resources.Count > 0)
			{
				__builder.OpenElement(70, "div");
				__builder.AddAttribute(71, "class", "resource-circles");
				foreach (CardResourceDto resource in card.Resources)
				{
					for (int num = 0; num < resource.Amount; num++)
					{
						__builder.OpenElement(72, "span");
						__builder.AddAttribute(73, "class", "resource-circle " + GetResourceClass(resource.Symbol));
						__builder.CloseElement();
					}
				}
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
		}
		if (Cards.Count == 0)
		{
			__builder.AddMarkupContent(74, "<div class=\"empty-hand\">No cards in hand</div>");
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(75, "\n\n\n");
		__builder.AddMarkupContent(76, "<style>\n    .hand-area {\n        background: var(--surface-base);\n        padding: 4px 12px 8px;\n        min-height: calc(var(--hand-card-h, 133px) - 3px);\n        max-height: calc(var(--hand-card-h, 133px) + 37px);\n        overflow-y: auto;\n        flex: 1;\n    }\n\n    .hand-header {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        margin-bottom: 6px;\n    }\n\n    .hand-info {\n        display: flex;\n        align-items: center;\n        gap: 10px;\n    }\n\n    .hand-header h6 {\n        margin: 0;\n        color: var(--text-tertiary);\n        font-size: 0.8rem;\n        font-weight: 500;\n    }\n\n    .hand-limit-indicator {\n        display: flex;\n        align-items: center;\n        gap: 6px;\n        padding: 2px 8px;\n        background: var(--surface-input);\n        border-radius: 4px;\n        transition: all 0.2s ease;\n    }\n\n    .limit-bar {\n        display: none;\n    }\n\n    .limit-fill {\n        display: none;\n    }\n\n    .hand-limit-indicator.near-limit .limit-text {\n        color: var(--color-warning);\n    }\n\n    .hand-limit-indicator.at-limit .limit-text {\n        color: #f0883e;\n    }\n\n    .hand-limit-indicator.over-limit .limit-text {\n        color: var(--color-danger);\n    }\n\n    .limit-text {\n        font-size: 0.75rem;\n        color: var(--text-secondary);\n        font-weight: 600;\n    }\n\n    .limit-warning {\n        color: var(--color-danger);\n        font-size: 0.75rem;\n        font-weight: bold;\n        animation: blink 1s ease-in-out infinite;\n    }\n\n    @keyframes blink {\n        0%, 100% { opacity: 1; }\n        50% { opacity: 0.5; }\n    }\n\n    .discard-required {\n        display: flex;\n        align-items: center;\n    }\n\n    .hand-cards {\n        display: flex;\n        justify-content: center;\n        gap: 6px;\n        flex-wrap: wrap;\n        min-height: var(--hand-card-h, 130px);\n    }\n\n    .hand-card-wrapper {\n        transition: all 0.2s ease;\n        cursor: pointer;\n    }\n\n    .hand-card-wrapper:hover {\n        transform: translateY(-20px) scale(1.08);\n        z-index: 10;\n    }\n\n    /* Drag-to-reorder. The card being carried stays dimmed and flat so the gap it would\n       land in is readable; suppress the hover lift so it doesn't fight the drag image. */\n    .hand-card-wrapper.dragging {\n        opacity: 0.4;\n    }\n\n    .hand-card-wrapper.dragging:hover {\n        transform: none;\n    }\n\n    .hand-card-wrapper.discard-selected {\n        transform: translateY(-30px);\n    }\n\n    .hand-card-wrapper.discard-selected .hand-card {\n        border-color: var(--color-danger) !important;\n        box-shadow: 0 0 20px rgba(248, 81, 73, 0.5);\n    }\n\n    .hand-card {\n        width: var(--hand-card-w, 95px);\n        height: var(--hand-card-h, 133px);\n        border-radius: 8px;\n        overflow: hidden;\n        position: relative;\n        border: 2px solid var(--border-default);\n        background: var(--surface-input);\n        transition: border-color 0.2s, box-shadow 0.2s;\n    }\n\n    .hand-card:hover {\n        border-color: var(--color-info);\n        box-shadow: 0 4px 20px rgba(88, 166, 255, 0.3);\n    }\n\n    .card-event { border-color: var(--color-info); }\n    .card-ally { border-color: var(--aspect-justice); }\n    .card-support { border-color: var(--color-success); }\n    .card-upgrade { border-color: var(--color-purple); }\n    .card-resource { border-color: var(--text-secondary); }\n\n    .card-image {\n        width: 100%;\n        height: 100%;\n        object-fit: cover;\n    }\n\n    .card-fallback {\n        height: 100%;\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        justify-content: center;\n        padding: 10px;\n        text-align: center;\n    }\n\n    .card-fallback .cost-badge {\n        width: 30px;\n        height: 30px;\n        background: var(--surface-base);\n        border: 2px solid var(--border-default);\n        border-radius: 50%;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        font-weight: bold;\n        font-size: 1rem;\n        color: white;\n        margin-bottom: 10px;\n    }\n\n    .card-fallback .card-name {\n        font-weight: bold;\n        font-size: 0.85rem;\n        color: var(--text-primary);\n        line-height: 1.2;\n    }\n\n    .card-fallback .card-type {\n        font-size: 0.75rem;\n        color: var(--text-secondary);\n        margin-top: 6px;\n    }\n\n    .card-cost-overlay {\n        position: absolute;\n        top: 5px;\n        left: 5px;\n        width: 28px;\n        height: 28px;\n        background: rgba(0, 0, 0, 0.85);\n        border: 2px solid var(--border-default);\n        border-radius: 50%;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        font-weight: bold;\n        font-size: 0.9rem;\n        color: white;\n    }\n\n    .resource-circles {\n        position: absolute;\n        top: 4px;\n        right: 4px;\n        display: flex;\n        flex-direction: column;\n        gap: 2px;\n    }\n\n    .resource-circle {\n        width: 14px;\n        height: 14px;\n        border-radius: 50%;\n        border: 1px solid rgba(0, 0, 0, 0.7);\n    }\n\n    .resource-physical { background: #e53935; }\n    .resource-mental { background: #1e88e5; }\n    .resource-energy { background: #fdd835; }\n    .resource-wild { background: #43a047; }\n    .resource-basic { background: #757575; }\n\n    body.hide-hand-overlays .card-cost-overlay,\n    body.hide-hand-overlays .resource-circles {\n        display: none;\n    }\n\n    .empty-hand {\n        color: var(--text-secondary);\n        font-style: italic;\n        padding: 40px;\n    }\n\n    .discard-info {\n        display: flex;\n        align-items: center;\n    }\n\n    /* Playable card glow effect */\n    .hand-card-wrapper.playable .hand-card {\n        animation: playable-glow 2s ease-in-out infinite;\n    }\n\n    @keyframes playable-glow {\n        0%, 100% {\n            box-shadow: 0 0 5px rgba(63, 185, 80, 0.4),\n                        0 0 10px rgba(63, 185, 80, 0.2);\n        }\n        50% {\n            box-shadow: 0 0 15px rgba(63, 185, 80, 0.6),\n                        0 0 25px rgba(63, 185, 80, 0.4),\n                        0 0 35px rgba(63, 185, 80, 0.2);\n        }\n    }\n\n    .hand-card.card-playable {\n        border-color: var(--color-success);\n    }\n\n    /* Not playable cards appear dimmed */\n    .hand-card-wrapper.not-playable .hand-card {\n        opacity: 0.6;\n        filter: saturate(0.5);\n    }\n\n    .hand-card.card-not-playable {\n        border-color: var(--border-prominent);\n    }\n\n    .hand-card-wrapper.not-playable:hover .hand-card {\n        opacity: 0.8;\n        filter: saturate(0.7);\n    }\n\n    /* Phantom cards (playable from discard pile) - ghostly appearance */\n    .hand-card-wrapper.phantom .hand-card {\n        opacity: 0.7;\n        filter: saturate(0.8) brightness(1.2);\n        border-color: var(--color-info);\n        border-style: dashed;\n    }\n\n    .hand-card-wrapper.phantom .hand-card::before {\n        content: '';\n        position: absolute;\n        top: 0;\n        left: 0;\n        right: 0;\n        bottom: 0;\n        background: linear-gradient(135deg, rgba(88, 166, 255, 0.15) 0%, transparent 50%, rgba(88, 166, 255, 0.1) 100%);\n        pointer-events: none;\n        z-index: 1;\n    }\n\n    .hand-card-wrapper.phantom:hover .hand-card {\n        opacity: 0.85;\n        border-color: #79c0ff;\n        box-shadow: 0 0 20px rgba(88, 166, 255, 0.5),\n                    0 0 40px rgba(88, 166, 255, 0.2);\n    }\n\n    /* Phantom playable glow animation */\n    .hand-card-wrapper.phantom.playable .hand-card {\n        animation: phantom-glow 2s ease-in-out infinite;\n    }\n\n    @keyframes phantom-glow {\n        0%, 100% {\n            box-shadow: 0 0 10px rgba(88, 166, 255, 0.4),\n                        0 0 20px rgba(88, 166, 255, 0.2);\n        }\n        50% {\n            box-shadow: 0 0 20px rgba(88, 166, 255, 0.6),\n                        0 0 35px rgba(88, 166, 255, 0.4),\n                        0 0 50px rgba(88, 166, 255, 0.2);\n        }\n    }\n\n    /* Add phantom badge */\n    .hand-card-wrapper.phantom .hand-card::after {\n        content: 'DISCARD';\n        position: absolute;\n        top: 50%;\n        left: 50%;\n        transform: translate(-50%, -50%) rotate(-15deg);\n        font-size: 0.6rem;\n        font-weight: bold;\n        color: rgba(88, 166, 255, 0.8);\n        text-shadow: 0 0 10px rgba(0, 0, 0, 0.8);\n        pointer-events: none;\n        z-index: 2;\n        letter-spacing: 2px;\n    }\n</style>");
	}

	protected override void OnParametersSet()
	{
		HashSet<Guid> present = new HashSet<Guid>(Cards.Select((CardDto c) => c.UniqueId));
		_order.RemoveAll((Guid id) => !present.Contains(id));
		foreach (CardDto card in Cards)
		{
			if (!_order.Contains(card.UniqueId))
			{
				_order.Add(card.UniqueId);
			}
		}
	}

	private void StartDrag(CardDto card)
	{
		_draggingId = card.UniqueId;
	}

	private void DragOver(CardDto target)
	{
		if (_draggingId.HasValue && !(_draggingId == target.UniqueId))
		{
			int num = _order.IndexOf(_draggingId.Value);
			int num2 = _order.IndexOf(target.UniqueId);
			if (num >= 0 && num2 >= 0)
			{
				_order.RemoveAt(num);
				_order.Insert(num2, _draggingId.Value);
				StateHasChanged();
			}
		}
	}

	private void EndDrag()
	{
		_draggingId = null;
	}

	private async Task HoverCard(CardDto? card, MouseEventArgs e)
	{
		if (!_draggingId.HasValue && OnCardHover.HasDelegate)
		{
			await OnCardHover.InvokeAsync((card, e.ClientX, e.ClientY));
		}
	}

	private async Task ClearHover()
	{
		if (OnCardHover.HasDelegate)
		{
			await OnCardHover.InvokeAsync((null, 0.0, 0.0));
		}
	}

	private async Task HandleCardClick(CardDto card, MouseEventArgs e)
	{
		if (!IsDiscardPhase && OnCardClick.HasDelegate)
		{
			await OnCardClick.InvokeAsync((card, e.ClientX, e.ClientY));
		}
	}

	private string GetCardTypeClass(CardDto card)
	{
		return card.Type switch
		{
			"Event" => "card-event",
			"Ally" => "card-ally",
			"Support" => "card-support",
			"Upgrade" => "card-upgrade",
			"Resource" => "card-resource",
			_ => "",
		};
	}

	private string GetResourceClass(string symbol)
	{
		return symbol switch
		{
			"Physical" => "resource-physical",
			"Mental" => "resource-mental",
			"Energy" => "resource-energy",
			"Wild" => "resource-wild",
			_ => "resource-basic",
		};
	}

	private string GetHandLimitClass()
	{
		if (Cards.Count > HandSizeLimit)
		{
			return "over-limit";
		}
		if (Cards.Count == HandSizeLimit)
		{
			return "at-limit";
		}
		if (Cards.Count >= HandSizeLimit - 1)
		{
			return "near-limit";
		}
		return "under-limit";
	}

	private int GetHandLimitPercentage()
	{
		if (HandSizeLimit <= 0)
		{
			return 0;
		}
		return Math.Min(100, Cards.Count * 100 / HandSizeLimit);
	}
}
