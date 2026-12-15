using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Game;

public class DeckViewerModal : ComponentBase
{
	private enum DeckTab
	{
		PlayerDiscard,
		EncounterDiscard,
		SetAside,
		SenseDeck,
		VictoryDisplay,
		InvocationDiscard
	}

	[Parameter]
	public bool IsVisible { get; set; }

	[Parameter]
	public List<CardDto> PlayerDeck { get; set; } = new List<CardDto>();

	[Parameter]
	public List<CardDto> PlayerDiscard { get; set; } = new List<CardDto>();

	[Parameter]
	public List<CardDto> EncounterDeck { get; set; } = new List<CardDto>();

	[Parameter]
	public List<CardDto> EncounterDiscard { get; set; } = new List<CardDto>();

	[Parameter]
	public List<SetAsideGroupDto> SetAside { get; set; } = new List<SetAsideGroupDto>();

	[Parameter]
	public List<CardDto> SenseDeck { get; set; } = new List<CardDto>();

	[Parameter]
	public List<CardDto> VictoryDisplay { get; set; } = new List<CardDto>();

	[Parameter]
	public List<CardDto> InvocationDiscard { get; set; } = new List<CardDto>();

	[Parameter]
	public EventCallback OnClose { get; set; }

	[Parameter]
	public EventCallback<CardDto> OnCardSelected { get; set; }

	[Parameter]
	public string? InitialTab { get; set; }

	private DeckTab ActiveTab { get; set; }

	private string SearchTerm { get; set; } = "";

	private string ViewMode { get; set; } = "grid";

	private CardDto? HoveredCard { get; set; }

	private string HoverX { get; set; } = "0px";

	private string HoverY { get; set; } = "0px";

	private int PlayerDeckCount => PlayerDeck?.Count ?? 0;

	private int PlayerDiscardCount => PlayerDiscard?.Count ?? 0;

	private int EncounterDeckCount => EncounterDeck?.Count ?? 0;

	private int EncounterDiscardCount => EncounterDiscard?.Count ?? 0;

	private bool ShowSpoilers { get; set; }

	private int SetAsideVisibleCount => SetAside?.Sum((SetAsideGroupDto g) => g.Cards.Count) ?? 0;

	private int SenseDeckCount => SenseDeck?.Count ?? 0;

	private int VictoryDisplayCount => VictoryDisplay?.Count ?? 0;

	private int InvocationDiscardCount => InvocationDiscard?.Count ?? 0;

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "deck-viewer-modal " + (IsVisible ? "active" : ""));
		__builder.AddAttribute(2, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)HandleBackdropClick));
		__builder.OpenElement(3, "div");
		__builder.AddAttribute(4, "class", "modal-content");
		__builder.AddEventStopPropagationAttribute(5, "onclick", value: true);
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "modal-header");
		__builder.AddMarkupContent(8, "<h3>Discard Pile</h3>\n            ");
		__builder.OpenElement(9, "button");
		__builder.AddAttribute(10, "class", "close-btn");
		__builder.AddAttribute(11, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Close));
		__builder.AddAttribute(12, "title", "Close (ESC)");
		__builder.AddMarkupContent(13, "<svg width=\"14\" height=\"14\" viewBox=\"0 0 14 14\" fill=\"none\"><path d=\"M1 1L13 13M1 13L13 1\" stroke=\"currentColor\" stroke-width=\"1.8\" stroke-linecap=\"round\"></path></svg>");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(14, "\n\n        ");
		__builder.OpenElement(15, "div");
		__builder.AddAttribute(16, "class", "modal-tabs");
		__builder.OpenElement(17, "div");
		__builder.AddAttribute(18, "class", "tab-group");
		__builder.OpenElement(19, "button");
		__builder.AddAttribute(20, "class", "tab " + ((ActiveTab == DeckTab.PlayerDiscard) ? "active" : ""));
		__builder.AddAttribute(21, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			SetTab(DeckTab.PlayerDiscard);
		}));
		__builder.AddMarkupContent(22, "\n                    Player ");
		__builder.OpenElement(23, "span");
		__builder.AddAttribute(24, "class", "tab-count");
		__builder.AddContent(25, PlayerDiscardCount);
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(26, "\n                ");
		__builder.OpenElement(27, "button");
		__builder.AddAttribute(28, "class", "tab " + ((ActiveTab == DeckTab.EncounterDiscard) ? "active" : ""));
		__builder.AddAttribute(29, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			SetTab(DeckTab.EncounterDiscard);
		}));
		__builder.AddMarkupContent(30, "\n                    Encounter ");
		__builder.OpenElement(31, "span");
		__builder.AddAttribute(32, "class", "tab-count");
		__builder.AddContent(33, EncounterDiscardCount);
		__builder.CloseElement();
		__builder.CloseElement();
		if (SetAsideVisibleCount > 0)
		{
			__builder.OpenElement(34, "button");
			__builder.AddAttribute(35, "class", "tab " + ((ActiveTab == DeckTab.SetAside) ? "active" : ""));
			__builder.AddAttribute(36, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				SetTab(DeckTab.SetAside);
			}));
			__builder.AddMarkupContent(37, "\n                        Set aside ");
			__builder.OpenElement(38, "span");
			__builder.AddAttribute(39, "class", "tab-count");
			__builder.AddContent(40, SetAsideVisibleCount);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		if (SenseDeckCount > 0)
		{
			__builder.OpenElement(41, "button");
			__builder.AddAttribute(42, "class", "tab " + ((ActiveTab == DeckTab.SenseDeck) ? "active" : ""));
			__builder.AddAttribute(43, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				SetTab(DeckTab.SenseDeck);
			}));
			__builder.AddMarkupContent(44, "\n                        Sense ");
			__builder.OpenElement(45, "span");
			__builder.AddAttribute(46, "class", "tab-count");
			__builder.AddContent(47, SenseDeckCount);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		if (InvocationDiscardCount > 0)
		{
			__builder.OpenElement(48, "button");
			__builder.AddAttribute(49, "class", "tab " + ((ActiveTab == DeckTab.InvocationDiscard) ? "active" : ""));
			__builder.AddAttribute(50, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				SetTab(DeckTab.InvocationDiscard);
			}));
			__builder.AddMarkupContent(51, "\n                        Invocations ");
			__builder.OpenElement(52, "span");
			__builder.AddAttribute(53, "class", "tab-count");
			__builder.AddContent(54, InvocationDiscardCount);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		if (VictoryDisplayCount > 0)
		{
			__builder.OpenElement(55, "button");
			__builder.AddAttribute(56, "class", "tab " + ((ActiveTab == DeckTab.VictoryDisplay) ? "active" : ""));
			__builder.AddAttribute(57, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				SetTab(DeckTab.VictoryDisplay);
			}));
			__builder.AddMarkupContent(58, "\n                        Victory ");
			__builder.OpenElement(59, "span");
			__builder.AddAttribute(60, "class", "tab-count");
			__builder.AddContent(61, VictoryDisplayCount);
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		if (ActiveTab == DeckTab.SetAside && SetAside.Any((SetAsideGroupDto g) => g.IsSpoiler))
		{
			__builder.OpenElement(62, "div");
			__builder.AddAttribute(63, "class", "spoiler-toggle");
			__builder.OpenElement(64, "label");
			__builder.OpenElement(65, "input");
			__builder.AddAttribute(66, "type", "checkbox");
			__builder.AddAttribute(67, "checked", BindConverter.FormatValue(ShowSpoilers));
			__builder.AddAttribute(68, "onchange", EventCallback.Factory.CreateBinder(this, (bool __value) =>
			{
				ShowSpoilers = __value;
			}, ShowSpoilers));
			__builder.SetUpdatesAttributeName("checked");
			__builder.CloseElement();
			__builder.AddMarkupContent(69, "\n                    Show later main scheme stages (spoilers)\n                ");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.OpenElement(70, "div");
		__builder.AddAttribute(71, "class", "modal-controls");
		__builder.OpenElement(72, "div");
		__builder.AddAttribute(73, "class", "search-box");
		__builder.AddMarkupContent(74, "<svg class=\"search-icon\" width=\"16\" height=\"16\" viewBox=\"0 0 16 16\" fill=\"none\"><circle cx=\"6.5\" cy=\"6.5\" r=\"5.5\" stroke=\"currentColor\" stroke-width=\"1.5\"></circle>\n                    <path d=\"M11 11L15 15\" stroke=\"currentColor\" stroke-width=\"1.5\" stroke-linecap=\"round\"></path></svg>\n                ");
		__builder.OpenElement(75, "input");
		__builder.AddAttribute(76, "type", "text");
		__builder.AddAttribute(77, "placeholder", "Search");
		__builder.AddAttribute(78, "value", BindConverter.FormatValue(SearchTerm));
		__builder.AddAttribute(79, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
		{
			SearchTerm = __value;
		}, SearchTerm));
		__builder.SetUpdatesAttributeName("value");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(80, "\n\n            ");
		__builder.OpenElement(81, "div");
		__builder.AddAttribute(82, "class", "view-controls");
		__builder.OpenElement(83, "button");
		__builder.AddAttribute(84, "class", "view-btn " + ((ViewMode == "grid") ? "active" : ""));
		__builder.AddAttribute(85, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			SetViewMode("grid");
		}));
		__builder.AddAttribute(86, "title", "Grid View");
		__builder.AddMarkupContent(87, "<svg width=\"16\" height=\"16\" viewBox=\"0 0 16 16\" fill=\"none\"><rect x=\"1\" y=\"1\" width=\"6\" height=\"6\" rx=\"1.5\" stroke=\"currentColor\" stroke-width=\"1.3\"></rect>\n                        <rect x=\"9\" y=\"1\" width=\"6\" height=\"6\" rx=\"1.5\" stroke=\"currentColor\" stroke-width=\"1.3\"></rect>\n                        <rect x=\"1\" y=\"9\" width=\"6\" height=\"6\" rx=\"1.5\" stroke=\"currentColor\" stroke-width=\"1.3\"></rect>\n                        <rect x=\"9\" y=\"9\" width=\"6\" height=\"6\" rx=\"1.5\" stroke=\"currentColor\" stroke-width=\"1.3\"></rect></svg>");
		__builder.CloseElement();
		__builder.AddMarkupContent(88, "\n                ");
		__builder.OpenElement(89, "button");
		__builder.AddAttribute(90, "class", "view-btn " + ((ViewMode == "list") ? "active" : ""));
		__builder.AddAttribute(91, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			SetViewMode("list");
		}));
		__builder.AddAttribute(92, "title", "List View");
		__builder.AddMarkupContent(93, "<svg width=\"16\" height=\"16\" viewBox=\"0 0 16 16\" fill=\"none\"><path d=\"M1 3h14M1 8h14M1 13h14\" stroke=\"currentColor\" stroke-width=\"1.3\" stroke-linecap=\"round\"></path></svg>");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(94, "\n\n        ");
		__builder.OpenElement(95, "div");
		__builder.AddAttribute(96, "class", "modal-body");
		if (ViewMode == "grid")
		{
			__builder.OpenElement(97, "div");
			__builder.AddAttribute(98, "class", "card-grid");
			int num = 0;
			foreach (CardDto card in GetFilteredCards())
			{
				int num2 = num;
				__builder.OpenElement(99, "div");
				__builder.AddAttribute(100, "class", "grid-card");
				__builder.AddAttribute(101, "style", "animation-delay: " + (double)num2 * 0.02 + "s");
				__builder.AddAttribute(102, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					HoverCard(card);
				}));
				__builder.AddAttribute(103, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					HoverEnd();
				}));
				__builder.AddAttribute(104, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SelectCard(card)));
				if (!string.IsNullOrEmpty(card.ImageUrl))
				{
					__builder.OpenElement(105, "img");
					__builder.AddAttribute(106, "src", card.ImageUrl);
					__builder.AddAttribute(107, "alt", card.Name);
					__builder.AddAttribute(108, "class", "card-image");
					__builder.AddAttribute(109, "loading", "lazy");
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(110, "div");
					__builder.AddAttribute(111, "class", "card-placeholder");
					__builder.OpenElement(112, "div");
					__builder.AddAttribute(113, "class", "card-name");
					__builder.AddContent(114, card.Name);
					__builder.CloseElement();
					__builder.AddMarkupContent(115, "\n                                    ");
					__builder.OpenElement(116, "div");
					__builder.AddAttribute(117, "class", "card-type");
					__builder.AddContent(118, card.Type);
					__builder.CloseElement();
					if (card.Cost > 0)
					{
						__builder.OpenElement(119, "div");
						__builder.AddAttribute(120, "class", "card-cost");
						__builder.AddContent(121, card.Cost);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				__builder.CloseElement();
				num++;
			}
			__builder.CloseElement();
		}
		else
		{
			__builder.OpenElement(122, "div");
			__builder.AddAttribute(123, "class", "card-list");
			__builder.OpenElement(124, "table");
			__builder.AddAttribute(125, "class", "list-table");
			__builder.AddMarkupContent(126, "<thead><tr><th class=\"col-order\">#</th>\n                                <th class=\"col-name\">Name</th>\n                                <th class=\"col-type\">Type</th>\n                                <th class=\"col-cost\">Cost</th>\n                                <th class=\"col-aspect\">Aspect</th></tr></thead>\n                        ");
			__builder.OpenElement(127, "tbody");
			int num3 = 0;
			foreach (CardDto card2 in GetFilteredCards())
			{
				int num4 = num3;
				__builder.OpenElement(128, "tr");
				__builder.AddAttribute(129, "class", "list-row");
				__builder.AddAttribute(130, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					HoverCard(card2);
				}));
				__builder.AddAttribute(131, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
				{
					HoverEnd();
				}));
				__builder.AddAttribute(132, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SelectCard(card2)));
				__builder.OpenElement(133, "td");
				__builder.AddAttribute(134, "class", "col-order");
				__builder.AddContent(135, num4 + 1);
				__builder.CloseElement();
				__builder.AddMarkupContent(136, "\n                                    ");
				__builder.OpenElement(137, "td");
				__builder.AddAttribute(138, "class", "card-name-cell");
				if (!string.IsNullOrEmpty(card2.ImageUrl))
				{
					__builder.OpenElement(139, "img");
					__builder.AddAttribute(140, "src", card2.ImageUrl);
					__builder.AddAttribute(141, "alt");
					__builder.AddAttribute(142, "class", "mini-image");
					__builder.CloseElement();
				}
				__builder.AddContent(143, card2.Name);
				__builder.CloseElement();
				__builder.AddMarkupContent(144, "\n                                    ");
				__builder.OpenElement(145, "td");
				__builder.AddAttribute(146, "class", "col-type");
				__builder.AddContent(147, card2.Type);
				__builder.CloseElement();
				__builder.AddMarkupContent(148, "\n                                    ");
				__builder.OpenElement(149, "td");
				__builder.AddAttribute(150, "class", "col-cost");
				__builder.AddContent(151, (card2.Cost > 0) ? card2.Cost.ToString() : "—");
				__builder.CloseElement();
				__builder.AddMarkupContent(152, "\n                                    ");
				__builder.OpenElement(153, "td");
				__builder.AddAttribute(154, "class", "col-aspect");
				__builder.OpenElement(155, "span");
				__builder.AddAttribute(156, "class", "aspect-badge " + GetAspectClass(card2.Aspect));
				__builder.AddContent(157, card2.Aspect ?? "Basic");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
				num3++;
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		if (!GetFilteredCards().Any())
		{
			__builder.OpenElement(158, "div");
			__builder.AddAttribute(159, "class", "empty-state");
			if (!string.IsNullOrEmpty(SearchTerm))
			{
				__builder.OpenElement(160, "p");
				__builder.AddContent(161, "No results for \"");
				__builder.AddContent(162, SearchTerm);
				__builder.AddContent(163, "\"");
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(164, "p");
				__builder.AddContent(165, "No cards in ");
				__builder.AddContent(166, GetTabName());
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(167, "\n\n        ");
		__builder.OpenElement(168, "div");
		__builder.AddAttribute(169, "class", "modal-footer");
		__builder.OpenElement(170, "span");
		__builder.AddAttribute(171, "class", "card-stats");
		int num5 = GetFilteredCards().Count();
		int num6 = GetCurrentCards().Count();
		if (num5 < num6)
		{
			__builder.AddContent(172, num5);
			__builder.AddContent(173, " of ");
			__builder.AddContent(174, num6);
			__builder.AddContent(175, " cards");
		}
		else
		{
			__builder.AddContent(176, num6);
			__builder.AddContent(177, " cards");
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		if (HoveredCard != null)
		{
			__builder.OpenElement(178, "div");
			__builder.AddAttribute(179, "class", "hover-preview");
			__builder.AddAttribute(180, "style", "left: " + HoverX + "; top: " + HoverY + ";");
			if (!string.IsNullOrEmpty(HoveredCard.ImageUrl))
			{
				__builder.OpenElement(181, "img");
				__builder.AddAttribute(182, "src", HoveredCard.ImageUrl);
				__builder.AddAttribute(183, "alt", HoveredCard.Name);
				__builder.AddAttribute(184, "class", "preview-image");
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(185, "\n\n");
		__builder.AddMarkupContent(186, "<style>\n    .deck-viewer-modal {\n        display: none;\n        position: fixed;\n        top: 0;\n        left: 0;\n        right: 0;\n        bottom: 0;\n        background: rgba(0, 0, 0, 0.6);\n        backdrop-filter: blur(20px);\n        -webkit-backdrop-filter: blur(20px);\n        z-index: 2000;\n        animation: modalFadeIn 0.25s ease-out;\n    }\n\n    .deck-viewer-modal.active {\n        display: flex;\n        align-items: center;\n        justify-content: center;\n    }\n\n    .modal-content {\n        background: rgba(30, 30, 32, 0.95);\n        border-radius: 16px;\n        width: 90%;\n        max-width: 1100px;\n        height: 82vh;\n        display: flex;\n        flex-direction: column;\n        box-shadow: 0 24px 80px rgba(0, 0, 0, 0.5), 0 0 0 0.5px rgba(255, 255, 255, 0.08);\n        overflow: hidden;\n        animation: modalSlideUp 0.3s ease-out;\n    }\n\n    /* Header */\n    .modal-header {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        padding: 18px 22px 14px;\n        border-bottom: 0.5px solid rgba(255, 255, 255, 0.08);\n    }\n\n    .modal-header h3 {\n        margin: 0;\n        color: rgba(255, 255, 255, 0.92);\n        font-size: 1.15rem;\n        font-weight: 600;\n        letter-spacing: -0.01em;\n        font-family: -apple-system, BlinkMacSystemFont, 'SF Pro Display', 'Segoe UI', system-ui, sans-serif;\n    }\n\n    .close-btn {\n        background: rgba(255, 255, 255, 0.08);\n        border: none;\n        color: rgba(255, 255, 255, 0.55);\n        width: 30px;\n        height: 30px;\n        border-radius: 50%;\n        cursor: pointer;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        transition: all 0.15s ease;\n    }\n\n    .close-btn:hover {\n        background: rgba(255, 255, 255, 0.14);\n        color: rgba(255, 255, 255, 0.85);\n    }\n\n    /* Segmented Tab Control */\n    .modal-tabs {\n        display: flex;\n        justify-content: center;\n        padding: 14px 22px 0;\n    }\n\n    .tab-group {\n        display: flex;\n        background: rgba(255, 255, 255, 0.06);\n        border-radius: 9px;\n        padding: 2px;\n        gap: 2px;\n    }\n\n    .tab {\n        background: transparent;\n        border: none;\n        color: rgba(255, 255, 255, 0.55);\n        padding: 7px 20px;\n        border-radius: 7px;\n        cursor: pointer;\n        font-size: 0.835rem;\n        font-weight: 500;\n        transition: all 0.2s ease;\n        font-family: -apple-system, BlinkMacSystemFont, 'SF Pro Text', 'Segoe UI', system-ui, sans-serif;\n        letter-spacing: -0.005em;\n    }\n\n    .tab.active {\n        background: rgba(255, 255, 255, 0.12);\n        color: rgba(255, 255, 255, 0.95);\n        box-shadow: 0 1px 3px rgba(0, 0, 0, 0.15);\n    }\n\n    .tab:hover:not(.active) {\n        color: rgba(255, 255, 255, 0.75);\n    }\n\n    .tab-count {\n        display: inline-block;\n        background: rgba(255, 255, 255, 0.08);\n        color: rgba(255, 255, 255, 0.5);\n        padding: 1px 7px;\n        border-radius: 10px;\n        font-size: 0.75rem;\n        margin-left: 6px;\n        font-weight: 500;\n    }\n\n    .tab.active .tab-count {\n        background: rgba(255, 255, 255, 0.1);\n        color: rgba(255, 255, 255, 0.7);\n    }\n\n    /* Controls Bar */\n    .modal-controls {\n        display: flex;\n        gap: 12px;\n        padding: 14px 22px;\n        align-items: center;\n    }\n\n    .search-box {\n        position: relative;\n        flex: 1;\n    }\n\n    .search-icon {\n        position: absolute;\n        left: 10px;\n        top: 50%;\n        transform: translateY(-50%);\n        color: rgba(255, 255, 255, 0.3);\n        pointer-events: none;\n    }\n\n    .search-box input {\n        background: rgba(255, 255, 255, 0.06);\n        border: 0.5px solid rgba(255, 255, 255, 0.08);\n        color: rgba(255, 255, 255, 0.9);\n        padding: 8px 12px 8px 34px;\n        border-radius: 9px;\n        width: 100%;\n        max-width: 300px;\n        font-size: 0.85rem;\n        font-family: -apple-system, BlinkMacSystemFont, 'SF Pro Text', 'Segoe UI', system-ui, sans-serif;\n        transition: all 0.15s ease;\n        outline: none;\n    }\n\n    .search-box input::placeholder {\n        color: rgba(255, 255, 255, 0.3);\n    }\n\n    .search-box input:focus {\n        background: rgba(255, 255, 255, 0.09);\n        border-color: rgba(100, 160, 255, 0.4);\n        box-shadow: 0 0 0 3px rgba(100, 160, 255, 0.1);\n    }\n\n    .view-controls {\n        display: flex;\n        background: rgba(255, 255, 255, 0.06);\n        border-radius: 8px;\n        padding: 2px;\n        gap: 2px;\n        margin-left: auto;\n    }\n\n    .view-btn {\n        background: transparent;\n        border: none;\n        color: rgba(255, 255, 255, 0.35);\n        padding: 6px 10px;\n        border-radius: 6px;\n        cursor: pointer;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n        transition: all 0.15s ease;\n    }\n\n    .view-btn.active {\n        background: rgba(255, 255, 255, 0.12);\n        color: rgba(255, 255, 255, 0.85);\n    }\n\n    .view-btn:hover:not(.active) {\n        color: rgba(255, 255, 255, 0.6);\n    }\n\n    /* Body */\n    .modal-body {\n        flex: 1;\n        overflow-y: auto;\n        padding: 6px 22px 22px;\n        scrollbar-width: thin;\n        scrollbar-color: rgba(255, 255, 255, 0.1) transparent;\n    }\n\n    .modal-body::-webkit-scrollbar {\n        width: 6px;\n    }\n\n    .modal-body::-webkit-scrollbar-track {\n        background: transparent;\n    }\n\n    .modal-body::-webkit-scrollbar-thumb {\n        background: rgba(255, 255, 255, 0.1);\n        border-radius: 3px;\n    }\n\n    .modal-body::-webkit-scrollbar-thumb:hover {\n        background: rgba(255, 255, 255, 0.18);\n    }\n\n    /* Grid View */\n    .card-grid {\n        display: grid;\n        grid-template-columns: repeat(auto-fill, minmax(148px, 1fr));\n        gap: 12px;\n    }\n\n    .grid-card {\n        position: relative;\n        cursor: pointer;\n        border-radius: 10px;\n        overflow: hidden;\n        transition: transform 0.2s ease, box-shadow 0.2s ease;\n        animation: cardFadeIn 0.3s ease-out both;\n    }\n\n    .grid-card:hover {\n        transform: translateY(-4px) scale(1.02);\n        box-shadow: 0 8px 30px rgba(0, 0, 0, 0.4);\n    }\n\n    .card-image {\n        width: 100%;\n        height: auto;\n        display: block;\n    }\n\n    .card-placeholder {\n        aspect-ratio: 5/7;\n        background: rgba(255, 255, 255, 0.04);\n        border: 0.5px solid rgba(255, 255, 255, 0.08);\n        border-radius: 10px;\n        display: flex;\n        flex-direction: column;\n        align-items: center;\n        justify-content: center;\n        gap: 6px;\n        padding: 16px;\n    }\n\n    .card-placeholder .card-name {\n        color: rgba(255, 255, 255, 0.85);\n        font-weight: 600;\n        font-size: 0.8rem;\n        text-align: center;\n        font-family: -apple-system, BlinkMacSystemFont, 'SF Pro Text', 'Segoe UI', system-ui, sans-serif;\n    }\n\n    .card-placeholder .card-type {\n        color: rgba(255, 255, 255, 0.4);\n        font-size: 0.72rem;\n        text-transform: uppercase;\n        letter-spacing: 0.04em;\n        font-weight: 500;\n    }\n\n    .card-placeholder .card-cost {\n        color: rgba(255, 255, 255, 0.5);\n        font-size: 0.75rem;\n        font-weight: 500;\n    }\n\n    /* List View */\n    .list-table {\n        width: 100%;\n        border-collapse: separate;\n        border-spacing: 0;\n        font-family: -apple-system, BlinkMacSystemFont, 'SF Pro Text', 'Segoe UI', system-ui, sans-serif;\n    }\n\n    .list-table thead th {\n        color: rgba(255, 255, 255, 0.4);\n        font-size: 0.72rem;\n        font-weight: 500;\n        text-transform: uppercase;\n        letter-spacing: 0.05em;\n        padding: 8px 12px;\n        text-align: left;\n        border-bottom: 0.5px solid rgba(255, 255, 255, 0.06);\n        position: sticky;\n        top: 0;\n        background: rgba(30, 30, 32, 0.98);\n        backdrop-filter: blur(10px);\n        -webkit-backdrop-filter: blur(10px);\n    }\n\n    .list-row {\n        cursor: pointer;\n        transition: background 0.1s ease;\n    }\n\n    .list-row:hover {\n        background: rgba(255, 255, 255, 0.04);\n    }\n\n    .list-row td {\n        padding: 10px 12px;\n        color: rgba(255, 255, 255, 0.75);\n        font-size: 0.84rem;\n        border-bottom: 0.5px solid rgba(255, 255, 255, 0.04);\n    }\n\n    .col-order {\n        width: 40px;\n        text-align: center;\n        color: rgba(255, 255, 255, 0.3) !important;\n        font-size: 0.75rem !important;\n        font-variant-numeric: tabular-nums;\n    }\n\n    .col-cost {\n        width: 50px;\n        text-align: center;\n        font-variant-numeric: tabular-nums;\n    }\n\n    .col-type {\n        width: 100px;\n    }\n\n    .col-aspect {\n        width: 100px;\n    }\n\n    .card-name-cell {\n        display: flex;\n        align-items: center;\n        gap: 10px;\n        color: rgba(255, 255, 255, 0.9) !important;\n        font-weight: 500;\n    }\n\n    .mini-image {\n        width: 28px;\n        height: 38px;\n        object-fit: cover;\n        border-radius: 4px;\n        flex-shrink: 0;\n    }\n\n    .aspect-badge {\n        display: inline-block;\n        padding: 2px 8px;\n        border-radius: 5px;\n        font-size: 0.72rem;\n        font-weight: 500;\n        letter-spacing: 0.01em;\n    }\n\n    .aspect-leadership { background: rgba(64, 156, 255, 0.15); color: rgba(100, 175, 255, 0.9); }\n    .aspect-justice { background: rgba(255, 204, 0, 0.12); color: rgba(255, 210, 60, 0.9); }\n    .aspect-protection { background: rgba(52, 199, 89, 0.15); color: rgba(80, 210, 110, 0.9); }\n    .aspect-aggression { background: rgba(255, 69, 58, 0.15); color: rgba(255, 100, 90, 0.9); }\n    .aspect-basic { background: rgba(255, 255, 255, 0.06); color: rgba(255, 255, 255, 0.5); }\n\n    /* Hover Preview */\n    .hover-preview {\n        position: fixed;\n        z-index: 2100;\n        pointer-events: none;\n    }\n\n    .preview-image {\n        width: 280px;\n        height: auto;\n        border-radius: 12px;\n        box-shadow: 0 20px 60px rgba(0, 0, 0, 0.6);\n    }\n\n    /* Empty State */\n    .empty-state {\n        text-align: center;\n        padding: 60px 20px;\n    }\n\n    .empty-state p {\n        color: rgba(255, 255, 255, 0.35);\n        font-size: 0.9rem;\n        font-family: -apple-system, BlinkMacSystemFont, 'SF Pro Text', 'Segoe UI', system-ui, sans-serif;\n    }\n\n    /* Footer */\n    .modal-footer {\n        display: flex;\n        justify-content: center;\n        padding: 12px 22px;\n        border-top: 0.5px solid rgba(255, 255, 255, 0.06);\n    }\n\n    .card-stats {\n        color: rgba(255, 255, 255, 0.35);\n        font-size: 0.78rem;\n        font-family: -apple-system, BlinkMacSystemFont, 'SF Pro Text', 'Segoe UI', system-ui, sans-serif;\n    }\n\n    /* Animations */\n    @keyframes modalFadeIn {\n        from { opacity: 0; }\n        to { opacity: 1; }\n    }\n\n    @keyframes modalSlideUp {\n        from { opacity: 0; transform: translateY(12px) scale(0.98); }\n        to { opacity: 1; transform: translateY(0) scale(1); }\n    }\n\n    @keyframes cardFadeIn {\n        from { opacity: 0; transform: translateY(6px); }\n        to { opacity: 1; transform: translateY(0); }\n    }\n    .spoiler-toggle {\n        padding: 0 20px 8px;\n        font-size: 0.8rem;\n        color: var(--text-secondary, #a1a1a6);\n    }\n    .spoiler-toggle input { margin-right: 0.4rem; }\n</style>");
	}

	private string GetTabName()
	{
		return ActiveTab switch
		{
			DeckTab.PlayerDiscard => "player discard",
			DeckTab.EncounterDiscard => "encounter discard",
			DeckTab.SetAside => "set-aside cards",
			DeckTab.SenseDeck => "sense deck",
			DeckTab.VictoryDisplay => "victory display",
			DeckTab.InvocationDiscard => "invocation discard pile",
			_ => "this zone",
		};
	}

	private List<CardDto> GetCurrentCards()
	{
		return ActiveTab switch
		{
			DeckTab.PlayerDiscard => PlayerDiscard ?? new List<CardDto>(),
			DeckTab.EncounterDiscard => EncounterDiscard ?? new List<CardDto>(),
			DeckTab.SetAside => (SetAside ?? new List<SetAsideGroupDto>()).Where((SetAsideGroupDto g) => !g.IsSpoiler || ShowSpoilers).SelectMany((SetAsideGroupDto g) => g.Cards.Select((CardDto c) => new CardDto
			{
				UniqueId = c.UniqueId,
				CardId = c.CardId,
				Name = "[" + g.Label + "] " + c.Name,
				Type = c.Type,
				ImageUrl = c.ImageUrl,
				Aspect = c.Aspect
			})).ToList(),
			DeckTab.SenseDeck => SenseDeck ?? new List<CardDto>(),
			DeckTab.VictoryDisplay => VictoryDisplay ?? new List<CardDto>(),
			DeckTab.InvocationDiscard => InvocationDiscard ?? new List<CardDto>(),
			_ => new List<CardDto>(),
		};
	}

	private IEnumerable<CardDto> GetFilteredCards()
	{
		List<CardDto> currentCards = GetCurrentCards();
		DeckTab activeTab = ActiveTab;
		bool flag = (uint)(activeTab - 2) <= 2u;
		IEnumerable<CardDto> enumerable = (flag ? currentCards.AsEnumerable() : Enumerable.Reverse(currentCards));
		if (!string.IsNullOrEmpty(SearchTerm))
		{
			enumerable = enumerable.Where((CardDto c) =>
			{
				string name = c.Name;
				return (name != null && name.Contains(SearchTerm, StringComparison.OrdinalIgnoreCase)) || (c.Type?.Contains(SearchTerm, StringComparison.OrdinalIgnoreCase) ?? false);
			});
		}
		return enumerable;
	}

	private string GetAspectClass(string? aspect)
	{
		return aspect?.ToLower() switch
		{
			"leadership" => "aspect-leadership",
			"justice" => "aspect-justice",
			"protection" => "aspect-protection",
			"aggression" => "aspect-aggression",
			_ => "aspect-basic",
		};
	}

	private void SetTab(DeckTab tab)
	{
		ActiveTab = tab;
	}

	private void SetViewMode(string mode)
	{
		ViewMode = mode;
	}

	private void HoverCard(CardDto card)
	{
		HoveredCard = card;
	}

	private void HoverEnd()
	{
		HoveredCard = null;
	}

	private async Task SelectCard(CardDto card)
	{
		await OnCardSelected.InvokeAsync(card);
	}

	private async Task Close()
	{
		await OnClose.InvokeAsync();
	}

	private async Task HandleBackdropClick()
	{
		await Close();
	}

	protected override void OnParametersSet()
	{
		if (!string.IsNullOrEmpty(InitialTab))
		{
			ActiveTab = InitialTab switch
			{
				"player-discard" => DeckTab.PlayerDiscard,
				"encounter-discard" => DeckTab.EncounterDiscard,
				"player-deck" => DeckTab.PlayerDiscard,
				"encounter-deck" => DeckTab.EncounterDiscard,
				"player" => DeckTab.PlayerDiscard,
				"encounter" => DeckTab.EncounterDiscard,
				"set-aside" => DeckTab.SetAside,
				"sense" => DeckTab.SenseDeck,
				"victory-display" => DeckTab.VictoryDisplay,
				"invocation-discard" => DeckTab.InvocationDiscard,
				_ => DeckTab.PlayerDiscard,
			};
		}
	}
}
