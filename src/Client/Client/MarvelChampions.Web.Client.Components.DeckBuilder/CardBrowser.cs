using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.DeckBuilder;

public class CardBrowser : ComponentBase
{
	private CardFilterOptions filters = new CardFilterOptions();

	private List<DeckBuilderCard> allCards = new List<DeckBuilderCard>();

	private string viewMode = "grid";

	private string selectedType = "";

	private HashSet<int> selectedCosts = new HashSet<int>();

	private bool isLoading;

	[Parameter]
	public string? SelectedAspect { get; set; }

	[Parameter]
	public IdentityCard? SelectedIdentity { get; set; }

	[Parameter]
	public EventCallback<DeckBuilderCard> OnCardSelected { get; set; }

	[Parameter]
	public DeckDefinition CurrentDeck { get; set; } = new DeckDefinition();

	private IEnumerable<DeckBuilderCard> FilteredCards
	{
		get
		{
			IEnumerable<DeckBuilderCard> source = allCards.AsEnumerable();
			if (!string.IsNullOrEmpty(SelectedAspect))
			{
				source = source.Where((DeckBuilderCard c) => string.IsNullOrEmpty(c.Aspect) || c.Aspect == "Basic" || c.Aspect == SelectedAspect || (c.IsIdentitySpecific && c.RequiredIdentity == SelectedIdentity?.CardId));
			}
			if (!string.IsNullOrWhiteSpace(filters.SearchText))
			{
				string search = filters.SearchText.ToLower();
				source = source.Where((DeckBuilderCard c) =>
				{
					if (!c.Name.Contains(search, StringComparison.OrdinalIgnoreCase))
					{
						string? text = c.Text;
						if (text == null || !text.Contains(search, StringComparison.OrdinalIgnoreCase))
						{
							return c.Traits.Any((string t) => t.Contains(search, StringComparison.OrdinalIgnoreCase));
						}
					}
					return true;
				});
			}
			if (!string.IsNullOrEmpty(selectedType))
			{
				source = source.Where((DeckBuilderCard c) => c.Type == selectedType);
			}
			if (selectedCosts.Any())
			{
				source = source.Where((DeckBuilderCard c) => selectedCosts.Contains(Math.Min(c.Cost, 6)));
			}
			return from c in source
				orderby c.Cost, c.Name
				select c;
		}
	}

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "card-browser");
		__builder.AddMarkupContent(2, "<h5 class=\"section-title\">Card Collection</h5>\n    \n    \n    ");
		__builder.OpenElement(3, "div");
		__builder.AddAttribute(4, "class", "filters-section");
		__builder.OpenElement(5, "div");
		__builder.AddAttribute(6, "class", "row g-2");
		__builder.OpenElement(7, "div");
		__builder.AddAttribute(8, "class", "col-md-6");
		__builder.OpenElement(9, "input");
		__builder.AddAttribute(10, "type", "text");
		__builder.AddAttribute(11, "class", "form-control filter-input");
		__builder.AddAttribute(12, "placeholder", "Search cards...");
		__builder.AddAttribute(13, "onkeyup", EventCallback.Factory.Create<KeyboardEventArgs>((object)this, (Action)FilterCards));
		__builder.AddAttribute(14, "value", BindConverter.FormatValue(filters.SearchText));
		__builder.AddAttribute(15, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
		{
			filters.SearchText = __value;
		}, filters.SearchText));
		__builder.SetUpdatesAttributeName("value");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(16, "\n            ");
		__builder.OpenElement(17, "div");
		__builder.AddAttribute(18, "class", "col-md-6");
		__builder.OpenElement(19, "select");
		__builder.AddAttribute(20, "class", "form-select filter-select");
		__builder.AddAttribute(21, "value", BindConverter.FormatValue(selectedType));
		__builder.AddAttribute(22, "onchange", EventCallback.Factory.CreateBinder(this, (string? __value) =>
		{
			selectedType = __value;
		}, selectedType));
		__builder.SetUpdatesAttributeName("value");
		__builder.OpenElement(23, "option");
		__builder.AddAttribute(24, "value");
		__builder.AddContent(25, "All Types");
		__builder.CloseElement();
		__builder.AddMarkupContent(26, "\n                    ");
		__builder.OpenElement(27, "option");
		__builder.AddAttribute(28, "value", "Ally");
		__builder.AddContent(29, "Ally");
		__builder.CloseElement();
		__builder.AddMarkupContent(30, "\n                    ");
		__builder.OpenElement(31, "option");
		__builder.AddAttribute(32, "value", "Event");
		__builder.AddContent(33, "Event");
		__builder.CloseElement();
		__builder.AddMarkupContent(34, "\n                    ");
		__builder.OpenElement(35, "option");
		__builder.AddAttribute(36, "value", "Support");
		__builder.AddContent(37, "Support");
		__builder.CloseElement();
		__builder.AddMarkupContent(38, "\n                    ");
		__builder.OpenElement(39, "option");
		__builder.AddAttribute(40, "value", "Upgrade");
		__builder.AddContent(41, "Upgrade");
		__builder.CloseElement();
		__builder.AddMarkupContent(42, "\n                    ");
		__builder.OpenElement(43, "option");
		__builder.AddAttribute(44, "value", "Resource");
		__builder.AddContent(45, "Resource");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(46, "\n        \n        ");
		__builder.OpenElement(47, "div");
		__builder.AddAttribute(48, "class", "cost-filter mt-2");
		__builder.AddMarkupContent(49, "<label class=\"filter-label\">Cost:</label>\n            ");
		__builder.OpenElement(50, "div");
		__builder.AddAttribute(51, "class", "btn-group btn-group-sm");
		__builder.AddAttribute(52, "role", "group");
		for (int num = 0; num <= 6; num++)
		{
			int cost = num;
			__builder.OpenElement(53, "button");
			__builder.AddAttribute(54, "type", "button");
			__builder.AddAttribute(55, "class", "btn btn-outline-secondary " + (selectedCosts.Contains(cost) ? "active" : ""));
			__builder.AddAttribute(56, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
			{
				ToggleCost(cost);
			}));
			if (cost == 6)
			{
				__builder.AddMarkupContent(57, "<span>6+</span>");
			}
			else
			{
				__builder.OpenElement(58, "span");
				__builder.AddContent(59, cost);
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(60, "\n        \n        ");
		__builder.OpenElement(61, "div");
		__builder.AddAttribute(62, "class", "view-options mt-2");
		__builder.OpenElement(63, "div");
		__builder.AddAttribute(64, "class", "btn-group btn-group-sm");
		__builder.AddAttribute(65, "role", "group");
		__builder.OpenElement(66, "button");
		__builder.AddAttribute(67, "type", "button");
		__builder.AddAttribute(68, "class", "btn btn-outline-secondary " + ((viewMode == "grid") ? "active" : ""));
		__builder.AddAttribute(69, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			viewMode = "grid";
		}));
		__builder.AddMarkupContent(70, "<span>Grid</span>");
		__builder.CloseElement();
		__builder.AddMarkupContent(71, "\n                ");
		__builder.OpenElement(72, "button");
		__builder.AddAttribute(73, "type", "button");
		__builder.AddAttribute(74, "class", "btn btn-outline-secondary " + ((viewMode == "list") ? "active" : ""));
		__builder.AddAttribute(75, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () =>
		{
			viewMode = "list";
		}));
		__builder.AddMarkupContent(76, "<span>List</span>");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(77, "\n            ");
		__builder.OpenElement(78, "span");
		__builder.AddAttribute(79, "class", "card-count");
		__builder.AddContent(80, FilteredCards.Count());
		__builder.AddContent(81, " cards");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(82, "\n\n    \n    ");
		__builder.OpenElement(83, "div");
		__builder.AddAttribute(84, "class", "cards-container " + ((viewMode == "list") ? "list-view" : "grid-view"));
		if (isLoading)
		{
			__builder.AddMarkupContent(85, "<div class=\"loading-spinner\"><div class=\"spinner-border text-danger\" role=\"status\"><span class=\"visually-hidden\">Loading cards...</span></div></div>");
		}
		else if (!FilteredCards.Any())
		{
			__builder.AddMarkupContent(86, "<div class=\"no-cards\"><p>No cards found matching your filters.</p></div>");
		}
		else
		{
			foreach (DeckBuilderCard card in FilteredCards)
			{
				int valueOrDefault = CurrentDeck.CardQuantities.GetValueOrDefault(card.CardId, 0);
				int num2 = (card.IsUnique ? 1 : 3);
				bool flag = valueOrDefault < num2;
				__builder.OpenElement(87, "div");
				__builder.AddAttribute(88, "class", "card-item " + ((valueOrDefault > 0) ? "in-deck" : ""));
				__builder.AddAttribute(89, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => AddCard(card)));
				if (viewMode == "grid")
				{
					__builder.OpenElement(90, "div");
					__builder.AddAttribute(91, "class", "card-image-container");
					__builder.OpenElement(92, "img");
					__builder.AddAttribute(93, "src", card.ImageUrl);
					__builder.AddAttribute(94, "alt", card.Name);
					__builder.AddAttribute(95, "class", "card-image");
					__builder.CloseElement();
					if (valueOrDefault > 0)
					{
						__builder.OpenElement(96, "div");
						__builder.AddAttribute(97, "class", "quantity-badge");
						__builder.AddContent(98, valueOrDefault);
						__builder.AddContent(99, "/");
						__builder.AddContent(100, num2);
						__builder.CloseElement();
					}
					__builder.CloseElement();
				}
				else
				{
					__builder.OpenElement(101, "div");
					__builder.AddAttribute(102, "class", "card-list-content");
					__builder.OpenElement(103, "div");
					__builder.AddAttribute(104, "class", "card-info");
					__builder.OpenElement(105, "span");
					__builder.AddAttribute(106, "class", "card-name");
					__builder.AddContent(107, card.Name);
					__builder.CloseElement();
					if (card.IsUnique)
					{
						__builder.AddMarkupContent(108, "<span class=\"unique-badge\">★</span>");
					}
					__builder.OpenElement(109, "span");
					__builder.AddAttribute(110, "class", "card-type badge bg-secondary");
					__builder.AddContent(111, card.Type);
					__builder.CloseElement();
					__builder.AddMarkupContent(112, "\n                                ");
					__builder.OpenElement(113, "span");
					__builder.AddAttribute(114, "class", "card-cost badge bg-primary");
					__builder.AddContent(115, card.Cost);
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.AddMarkupContent(116, "\n                            ");
					__builder.OpenElement(117, "div");
					__builder.AddAttribute(118, "class", "card-actions");
					if (valueOrDefault > 0)
					{
						__builder.OpenElement(119, "span");
						__builder.AddAttribute(120, "class", "quantity-display");
						__builder.AddContent(121, valueOrDefault);
						__builder.AddContent(122, "/");
						__builder.AddContent(123, num2);
						__builder.CloseElement();
					}
					__builder.OpenElement(124, "button");
					__builder.AddAttribute(125, "class", "btn btn-sm btn-outline-danger");
					__builder.AddAttribute(126, "disabled", !flag);
					__builder.AddEventStopPropagationAttribute(127, "onclick", value: true);
					__builder.AddAttribute(128, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => AddCard(card)));
					__builder.AddMarkupContent(129, "\n                                    +\n                                ");
					__builder.CloseElement();
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
			}
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(130, "\n\n");
		__builder.AddMarkupContent(131, "<style>\n    .card-browser {\n        background: rgba(0, 0, 0, 0.5);\n        border: 1px solid rgba(255, 255, 255, 0.1);\n        border-radius: 8px;\n        padding: 15px;\n        height: calc(100vh - 200px);\n        display: flex;\n        flex-direction: column;\n    }\n\n    .section-title {\n        color: var(--bs-danger);\n        font-size: 1rem;\n        text-transform: uppercase;\n        letter-spacing: 1px;\n        margin-bottom: 15px;\n    }\n\n    .filters-section {\n        background: rgba(0, 0, 0, 0.3);\n        border-radius: 6px;\n        padding: 10px;\n        margin-bottom: 15px;\n    }\n\n    .filter-input,\n    .filter-select {\n        background: rgba(255, 255, 255, 0.1);\n        border: 1px solid rgba(255, 255, 255, 0.2);\n        color: white;\n    }\n\n    .filter-input:focus,\n    .filter-select:focus {\n        background: rgba(255, 255, 255, 0.15);\n        border-color: var(--bs-danger);\n    }\n\n    .filter-label {\n        color: #888;\n        font-size: 0.85rem;\n        margin-right: 10px;\n    }\n\n    .cost-filter .btn {\n        min-width: 35px;\n    }\n\n    .view-options {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n    }\n\n    .card-count {\n        color: #888;\n        font-size: 0.85rem;\n    }\n\n    .cards-container {\n        flex: 1;\n        overflow-y: auto;\n        padding: 10px;\n    }\n\n    .cards-container.grid-view {\n        display: grid;\n        grid-template-columns: repeat(auto-fill, minmax(150px, 1fr));\n        gap: 15px;\n    }\n\n    .cards-container.list-view {\n        display: flex;\n        flex-direction: column;\n        gap: 5px;\n    }\n\n    .card-item {\n        background: rgba(255, 255, 255, 0.05);\n        border: 2px solid transparent;\n        border-radius: 8px;\n        cursor: pointer;\n        transition: all 0.2s;\n    }\n\n    .grid-view .card-item {\n        padding: 5px;\n    }\n\n    .list-view .card-item {\n        padding: 10px;\n    }\n\n    .card-item:hover {\n        background: rgba(255, 255, 255, 0.1);\n        transform: translateY(-2px);\n    }\n\n    .card-item.in-deck {\n        border-color: var(--bs-success);\n        background: rgba(40, 167, 69, 0.1);\n    }\n\n    .card-image-container {\n        position: relative;\n        width: 100%;\n        padding-bottom: 140%; /* Aspect ratio for card images */\n        overflow: hidden;\n        border-radius: 4px;\n    }\n\n    .card-image {\n        position: absolute;\n        top: 0;\n        left: 0;\n        width: 100%;\n        height: 100%;\n        object-fit: cover;\n    }\n\n    .quantity-badge {\n        position: absolute;\n        top: 5px;\n        right: 5px;\n        background: var(--bs-success);\n        color: white;\n        padding: 2px 8px;\n        border-radius: 12px;\n        font-size: 0.75rem;\n        font-weight: bold;\n    }\n\n    .card-list-content {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n    }\n\n    .card-info {\n        display: flex;\n        align-items: center;\n        gap: 10px;\n    }\n\n    .card-name {\n        color: white;\n        font-weight: 500;\n    }\n\n    .unique-badge {\n        color: #ffd700;\n        font-size: 1rem;\n    }\n\n    .card-actions {\n        display: flex;\n        align-items: center;\n        gap: 10px;\n    }\n\n    .quantity-display {\n        color: var(--bs-success);\n        font-weight: bold;\n    }\n\n    .loading-spinner {\n        display: flex;\n        justify-content: center;\n        align-items: center;\n        height: 200px;\n    }\n\n    .no-cards {\n        text-align: center;\n        color: #888;\n        padding: 40px;\n    }\n</style>");
	}

	protected override async Task OnInitializedAsync()
	{
		await LoadCards();
	}

	private async Task LoadCards()
	{
		isLoading = true;
		allCards = GenerateMockCards();
		isLoading = false;
	}

	private List<DeckBuilderCard> GenerateMockCards()
	{
		return new List<DeckBuilderCard>
		{
			new DeckBuilderCard
			{
				CardId = "energy",
				Name = "Energy",
				Type = "Resource",
				Cost = 0,
				Aspect = "Basic",
				ImageUrl = "/images/cards/energy.jpg"
			},
			new DeckBuilderCard
			{
				CardId = "genius",
				Name = "Genius",
				Type = "Resource",
				Cost = 0,
				Aspect = "Basic",
				ImageUrl = "/images/cards/genius.jpg"
			},
			new DeckBuilderCard
			{
				CardId = "strength",
				Name = "Strength",
				Type = "Resource",
				Cost = 0,
				Aspect = "Basic",
				ImageUrl = "/images/cards/strength.jpg"
			},
			new DeckBuilderCard
			{
				CardId = "nick-fury",
				Name = "Nick Fury",
				Type = "Ally",
				Cost = 4,
				IsUnique = true,
				Aspect = "Basic",
				ImageUrl = "/images/cards/nick-fury.jpg"
			},
			new DeckBuilderCard
			{
				CardId = "mockingbird",
				Name = "Mockingbird",
				Type = "Ally",
				Cost = 3,
				IsUnique = true,
				Aspect = "Basic",
				ImageUrl = "/images/cards/mockingbird.jpg"
			},
			new DeckBuilderCard
			{
				CardId = "make-the-call",
				Name = "Make the Call",
				Type = "Event",
				Cost = 0,
				Aspect = "Leadership",
				ImageUrl = "/images/cards/make-the-call.jpg"
			},
			new DeckBuilderCard
			{
				CardId = "lead-from-the-front",
				Name = "Lead from the Front",
				Type = "Event",
				Cost = 3,
				Aspect = "Leadership",
				ImageUrl = "/images/cards/lead-from-the-front.jpg"
			},
			new DeckBuilderCard
			{
				CardId = "avengers-assemble",
				Name = "Avengers Assemble!",
				Type = "Event",
				Cost = 4,
				Aspect = "Leadership",
				ImageUrl = "/images/cards/avengers-assemble.jpg"
			},
			new DeckBuilderCard
			{
				CardId = "for-justice",
				Name = "For Justice!",
				Type = "Event",
				Cost = 2,
				Aspect = "Justice",
				ImageUrl = "/images/cards/for-justice.jpg"
			},
			new DeckBuilderCard
			{
				CardId = "daredevil",
				Name = "Daredevil",
				Type = "Ally",
				Cost = 4,
				IsUnique = true,
				Aspect = "Justice",
				ImageUrl = "/images/cards/daredevil.jpg"
			},
			new DeckBuilderCard
			{
				CardId = "jessica-jones",
				Name = "Jessica Jones",
				Type = "Ally",
				Cost = 3,
				IsUnique = true,
				Aspect = "Justice",
				ImageUrl = "/images/cards/jessica-jones.jpg"
			},
			new DeckBuilderCard
			{
				CardId = "hulk",
				Name = "Hulk",
				Type = "Ally",
				Cost = 5,
				IsUnique = true,
				Aspect = "Aggression",
				ImageUrl = "/images/cards/hulk.jpg"
			},
			new DeckBuilderCard
			{
				CardId = "uppercut",
				Name = "Uppercut",
				Type = "Event",
				Cost = 3,
				Aspect = "Aggression",
				ImageUrl = "/images/cards/uppercut.jpg"
			},
			new DeckBuilderCard
			{
				CardId = "combat-training",
				Name = "Combat Training",
				Type = "Upgrade",
				Cost = 1,
				Aspect = "Aggression",
				ImageUrl = "/images/cards/combat-training.jpg"
			},
			new DeckBuilderCard
			{
				CardId = "black-widow",
				Name = "Black Widow",
				Type = "Ally",
				Cost = 3,
				IsUnique = true,
				Aspect = "Protection",
				ImageUrl = "/images/cards/black-widow.jpg"
			},
			new DeckBuilderCard
			{
				CardId = "med-team",
				Name = "Med Team",
				Type = "Support",
				Cost = 2,
				Aspect = "Protection",
				ImageUrl = "/images/cards/med-team.jpg"
			},
			new DeckBuilderCard
			{
				CardId = "armored-vest",
				Name = "Armored Vest",
				Type = "Upgrade",
				Cost = 1,
				Aspect = "Protection",
				ImageUrl = "/images/cards/armored-vest.jpg"
			}
		};
	}

	private void ToggleCost(int cost)
	{
		if (selectedCosts.Contains(cost))
		{
			selectedCosts.Remove(cost);
		}
		else
		{
			selectedCosts.Add(cost);
		}
	}

	private void FilterCards()
	{
		StateHasChanged();
	}

	private async Task AddCard(DeckBuilderCard card)
	{
		await OnCardSelected.InvokeAsync(card);
	}
}
