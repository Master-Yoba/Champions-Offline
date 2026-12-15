using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.DeckBuilder;

public class CurrentDeckPanel : ComponentBase
{
	private class DeckCard
	{
		public string CardId { get; set; } = "";

		public string Name { get; set; } = "";

		public string Type { get; set; } = "";

		public int Cost { get; set; }

		public int Quantity { get; set; }

		public bool IsUnique { get; set; }
	}

	[Parameter]
	public DeckDefinition Deck { get; set; } = new DeckDefinition();

	[Parameter]
	public DeckValidationResult? ValidationResult { get; set; }

	[Parameter]
	public EventCallback<string> OnCardRemoved { get; set; }

	[Parameter]
	public EventCallback<(string cardId, int quantity)> OnQuantityChanged { get; set; }

	private bool IsValidSize
	{
		get
		{
			if (Deck.TotalCards >= 40)
			{
				return Deck.TotalCards <= 50;
			}
			return false;
		}
	}

	private IEnumerable<IGrouping<string, DeckCard>> GroupedCards
	{
		get
		{
			List<DeckCard> list = new List<DeckCard>();
			foreach (KeyValuePair<string, int> cardQuantity in Deck.CardQuantities)
			{
				list.Add(new DeckCard
				{
					CardId = cardQuantity.Key,
					Name = GetCardName(cardQuantity.Key),
					Type = GetCardType(cardQuantity.Key),
					Cost = GetCardCost(cardQuantity.Key),
					Quantity = cardQuantity.Value,
					IsUnique = IsCardUnique(cardQuantity.Key)
				});
			}
			return from c in list
				group c by c.Type;
		}
	}

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "current-deck-panel");
		__builder.OpenElement(2, "div");
		__builder.AddAttribute(3, "class", "deck-header");
		__builder.AddMarkupContent(4, "<h5 class=\"section-title\">Current Deck</h5>\n        ");
		__builder.OpenElement(5, "div");
		__builder.AddAttribute(6, "class", "deck-count " + (IsValidSize ? "valid" : "invalid"));
		__builder.AddContent(7, Deck.TotalCards);
		__builder.AddMarkupContent(8, " / 40-50\n        ");
		__builder.CloseElement();
		__builder.CloseElement();
		if (!Deck.CardQuantities.Any())
		{
			__builder.AddMarkupContent(9, "<div class=\"empty-deck\"><p>Your deck is empty.</p>\n            <small>Add cards from the collection to build your deck.</small></div>");
		}
		else
		{
			foreach (IGrouping<string, DeckCard> groupedCard in GroupedCards)
			{
				__builder.OpenElement(10, "div");
				__builder.AddAttribute(11, "class", "card-type-section");
				__builder.OpenElement(12, "div");
				__builder.AddAttribute(13, "class", "type-header");
				__builder.OpenElement(14, "span");
				__builder.AddAttribute(15, "class", "type-name");
				__builder.AddContent(16, groupedCard.Key);
				__builder.CloseElement();
				__builder.AddMarkupContent(17, "\n                    ");
				__builder.OpenElement(18, "span");
				__builder.AddAttribute(19, "class", "type-count");
				__builder.AddContent(20, "(");
				__builder.AddContent(21, groupedCard.Sum((DeckCard c) => c.Quantity));
				__builder.AddContent(22, ")");
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(23, "\n                ");
				__builder.OpenElement(24, "div");
				__builder.AddAttribute(25, "class", "card-list");
				foreach (DeckCard card in from c in groupedCard
					orderby c.Cost, c.Name
					select c)
				{
					__builder.OpenElement(26, "div");
					__builder.AddAttribute(27, "class", "deck-card-item");
					__builder.OpenElement(28, "div");
					__builder.AddAttribute(29, "class", "card-details");
					__builder.OpenElement(30, "span");
					__builder.AddAttribute(31, "class", "card-quantity");
					__builder.AddContent(32, card.Quantity);
					__builder.CloseElement();
					__builder.AddMarkupContent(33, "\n                                ");
					__builder.OpenElement(34, "span");
					__builder.AddAttribute(35, "class", "card-name");
					__builder.AddContent(36, card.Name);
					__builder.CloseElement();
					if (card.IsUnique)
					{
						__builder.AddMarkupContent(37, "<span class=\"unique-indicator\" title=\"Unique\">★</span>");
					}
					__builder.OpenElement(38, "span");
					__builder.AddAttribute(39, "class", "card-cost");
					__builder.AddContent(40, card.Cost);
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(41, "\n                            ");
					__builder.OpenElement(42, "div");
					__builder.AddAttribute(43, "class", "card-controls");
					__builder.OpenElement(44, "button");
					__builder.AddAttribute(45, "class", "btn-adjust");
					__builder.AddAttribute(46, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => DecreaseQuantity(card.CardId)));
					__builder.AddContent(47, "-");
					__builder.CloseElement();
					__builder.AddMarkupContent(48, "\n                                ");
					__builder.OpenElement(49, "span");
					__builder.AddAttribute(50, "class", "quantity-display");
					__builder.AddContent(51, card.Quantity);
					__builder.CloseElement();
					__builder.AddMarkupContent(52, "\n                                ");
					__builder.OpenElement(53, "button");
					__builder.AddAttribute(54, "class", "btn-adjust");
					__builder.AddAttribute(55, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => IncreaseQuantity(card.CardId)));
					__builder.AddAttribute(56, "disabled", !CanIncrease(card));
					__builder.AddContent(57, "+");
					__builder.CloseElement();
					__builder.AddMarkupContent(58, "\n                                ");
					__builder.OpenElement(59, "button");
					__builder.AddAttribute(60, "class", "btn-remove");
					__builder.AddAttribute(61, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => RemoveCard(card.CardId)));
					__builder.AddMarkupContent(62, "×");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			if (ValidationResult?.Statistics != null)
			{
				__builder.OpenElement(63, "div");
				__builder.AddAttribute(64, "class", "resource-distribution mt-3");
				__builder.AddMarkupContent(65, "<h6 class=\"subsection-title\">Resources</h6>\n                ");
				__builder.OpenElement(66, "div");
				__builder.AddAttribute(67, "class", "resource-bars");
				foreach (KeyValuePair<string, int> item in ValidationResult.Statistics.ResourceDistribution)
				{
					__builder.OpenElement(68, "div");
					__builder.AddAttribute(69, "class", "resource-item");
					__builder.OpenElement(70, "span");
					__builder.AddAttribute(71, "class", "resource-type");
					__builder.AddContent(72, GetResourceIcon(item.Key));
					__builder.CloseElement();
					__builder.AddMarkupContent(73, "\n                            ");
					__builder.OpenElement(74, "div");
					__builder.AddAttribute(75, "class", "resource-bar");
					__builder.OpenElement(76, "div");
					__builder.AddAttribute(77, "class", "resource-fill");
					__builder.AddAttribute(78, "style", "width: " + item.Value * 5 + "px");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(79, "\n                            ");
					__builder.OpenElement(80, "span");
					__builder.AddAttribute(81, "class", "resource-count");
					__builder.AddContent(82, item.Value);
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(83, "\n\n");
		__builder.AddMarkupContent(84, "<style>\n    .current-deck-panel {\n        background: rgba(0, 0, 0, 0.5);\n        border: 1px solid rgba(255, 255, 255, 0.1);\n        border-radius: 8px;\n        padding: 15px;\n        height: calc(100vh - 200px);\n        overflow-y: auto;\n    }\n\n    .deck-header {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        margin-bottom: 15px;\n    }\n\n    .section-title {\n        color: var(--bs-danger);\n        font-size: 1rem;\n        text-transform: uppercase;\n        letter-spacing: 1px;\n        margin: 0;\n    }\n\n    .deck-count {\n        font-size: 1rem;\n        font-weight: bold;\n        padding: 5px 10px;\n        border-radius: 4px;\n        background: rgba(255, 255, 255, 0.1);\n    }\n\n    .deck-count.valid {\n        color: var(--bs-success);\n        border: 1px solid var(--bs-success);\n    }\n\n    .deck-count.invalid {\n        color: var(--bs-warning);\n        border: 1px solid var(--bs-warning);\n    }\n\n    .empty-deck {\n        text-align: center;\n        color: #888;\n        padding: 40px 20px;\n    }\n\n    .empty-deck p {\n        margin-bottom: 5px;\n    }\n\n    .card-type-section {\n        margin-bottom: 20px;\n    }\n\n    .type-header {\n        background: rgba(220, 53, 69, 0.2);\n        padding: 5px 10px;\n        border-radius: 4px;\n        margin-bottom: 5px;\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n    }\n\n    .type-name {\n        color: white;\n        font-weight: bold;\n        text-transform: uppercase;\n        font-size: 0.85rem;\n    }\n\n    .type-count {\n        color: #888;\n        font-size: 0.85rem;\n    }\n\n    .card-list {\n        padding-left: 10px;\n    }\n\n    .deck-card-item {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        padding: 5px;\n        margin: 2px 0;\n        background: rgba(255, 255, 255, 0.05);\n        border-radius: 4px;\n        transition: background 0.2s;\n    }\n\n    .deck-card-item:hover {\n        background: rgba(255, 255, 255, 0.1);\n    }\n\n    .card-details {\n        display: flex;\n        align-items: center;\n        gap: 8px;\n        flex: 1;\n    }\n\n    .card-quantity {\n        background: rgba(220, 53, 69, 0.3);\n        color: white;\n        padding: 2px 6px;\n        border-radius: 3px;\n        font-size: 0.85rem;\n        font-weight: bold;\n        min-width: 20px;\n        text-align: center;\n    }\n\n    .card-name {\n        color: white;\n        font-size: 0.9rem;\n        flex: 1;\n    }\n\n    .unique-indicator {\n        color: #ffd700;\n        font-size: 0.9rem;\n    }\n\n    .card-cost {\n        background: rgba(65, 105, 225, 0.3);\n        color: white;\n        padding: 2px 6px;\n        border-radius: 3px;\n        font-size: 0.85rem;\n        min-width: 20px;\n        text-align: center;\n    }\n\n    .card-controls {\n        display: flex;\n        align-items: center;\n        gap: 5px;\n    }\n\n    .btn-adjust {\n        width: 24px;\n        height: 24px;\n        padding: 0;\n        border: 1px solid rgba(255, 255, 255, 0.2);\n        background: rgba(255, 255, 255, 0.1);\n        color: white;\n        border-radius: 3px;\n        cursor: pointer;\n        transition: all 0.2s;\n    }\n\n    .btn-adjust:hover:not(:disabled) {\n        background: rgba(255, 255, 255, 0.2);\n    }\n\n    .btn-adjust:disabled {\n        opacity: 0.3;\n        cursor: not-allowed;\n    }\n\n    .quantity-display {\n        color: white;\n        font-size: 0.9rem;\n        min-width: 20px;\n        text-align: center;\n    }\n\n    .btn-remove {\n        width: 24px;\n        height: 24px;\n        padding: 0;\n        border: 1px solid rgba(220, 53, 69, 0.5);\n        background: rgba(220, 53, 69, 0.2);\n        color: var(--bs-danger);\n        border-radius: 3px;\n        cursor: pointer;\n        font-weight: bold;\n        transition: all 0.2s;\n    }\n\n    .btn-remove:hover {\n        background: rgba(220, 53, 69, 0.4);\n    }\n\n    .resource-distribution {\n        background: rgba(0, 0, 0, 0.3);\n        border-radius: 6px;\n        padding: 10px;\n    }\n\n    .subsection-title {\n        color: #888;\n        font-size: 0.85rem;\n        text-transform: uppercase;\n        margin-bottom: 10px;\n    }\n\n    .resource-bars {\n        display: flex;\n        flex-direction: column;\n        gap: 5px;\n    }\n\n    .resource-item {\n        display: flex;\n        align-items: center;\n        gap: 10px;\n    }\n\n    .resource-type {\n        font-size: 1.2rem;\n        width: 30px;\n    }\n\n    .resource-bar {\n        flex: 1;\n        height: 16px;\n        background: rgba(255, 255, 255, 0.1);\n        border-radius: 8px;\n        overflow: hidden;\n    }\n\n    .resource-fill {\n        height: 100%;\n        background: linear-gradient(90deg, var(--bs-primary), var(--bs-info));\n        border-radius: 8px;\n        transition: width 0.3s;\n    }\n\n    .resource-count {\n        color: #888;\n        font-size: 0.85rem;\n        min-width: 20px;\n        text-align: right;\n    }\n</style>");
	}

	private string GetCardName(string cardId)
	{
		return (from word in cardId.Replace("-", " ").Replace("_", " ").Split(' ')
			select char.ToUpper(word[0]) + word.Substring(1)).Aggregate((string a, string b) => a + " " + b);
	}

	private string GetCardType(string cardId)
	{
		if (cardId.Contains("ally"))
		{
			return "Ally";
		}
		if (cardId.Contains("event"))
		{
			return "Event";
		}
		if (cardId.Contains("support"))
		{
			return "Support";
		}
		if (cardId.Contains("upgrade"))
		{
			return "Upgrade";
		}
		if (cardId.Contains("resource"))
		{
			return "Resource";
		}
		return "Unknown";
	}

	private int GetCardCost(string cardId)
	{
		return new Random(cardId.GetHashCode()).Next(0, 6);
	}

	private bool IsCardUnique(string cardId)
	{
		if (!cardId.Contains("fury") && !cardId.Contains("hulk"))
		{
			return cardId.Contains("widow");
		}
		return true;
	}

	private bool CanIncrease(DeckCard card)
	{
		int num = (card.IsUnique ? 1 : 3);
		return card.Quantity < num;
	}

	private async Task IncreaseQuantity(string cardId)
	{
		if (Deck.CardQuantities.ContainsKey(cardId))
		{
			int item = Deck.CardQuantities[cardId] + 1;
			await OnQuantityChanged.InvokeAsync((cardId, item));
		}
	}

	private async Task DecreaseQuantity(string cardId)
	{
		if (Deck.CardQuantities.ContainsKey(cardId))
		{
			int num = Deck.CardQuantities[cardId] - 1;
			if (num <= 0)
			{
				await RemoveCard(cardId);
			}
			else
			{
				await OnQuantityChanged.InvokeAsync((cardId, num));
			}
		}
	}

	private async Task RemoveCard(string cardId)
	{
		await OnCardRemoved.InvokeAsync(cardId);
	}

	private string GetResourceIcon(string resourceType)
	{
		return resourceType switch
		{
			"Energy" => "⚡",
			"Mental" => "\ud83e\udde0",
			"Physical" => "\ud83d\udcaa",
			"Wild" => "\ud83c\udf1f",
			_ => "◆",
		};
	}
}
