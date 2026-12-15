using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.DeckBuilder;

public class IdentitySelector : ComponentBase
{
	private class AspectInfo
	{
		public string Name { get; set; } = "";

		public string Icon { get; set; } = "";

		public string CssClass { get; set; } = "";
	}

	private string searchText = "";

	private List<IdentityCard> identities = new List<IdentityCard>();

	private List<AspectInfo> aspects = new List<AspectInfo>
	{
		new AspectInfo
		{
			Name = "Justice",
			Icon = "⚖\ufe0f",
			CssClass = "justice"
		},
		new AspectInfo
		{
			Name = "Aggression",
			Icon = "⚔\ufe0f",
			CssClass = "aggression"
		},
		new AspectInfo
		{
			Name = "Protection",
			Icon = "\ud83d\udee1\ufe0f",
			CssClass = "protection"
		},
		new AspectInfo
		{
			Name = "Leadership",
			Icon = "\ud83d\udc51",
			CssClass = "leadership"
		}
	};

	[Parameter]
	public IdentityCard? SelectedIdentity { get; set; }

	[Parameter]
	public EventCallback<IdentityCard> SelectedIdentityChanged { get; set; }

	[Parameter]
	public EventCallback<IdentityCard> OnIdentityChanged { get; set; }

	[Parameter]
	public string SelectedAspect { get; set; } = "";

	[Parameter]
	public EventCallback<string> SelectedAspectChanged { get; set; }

	[Parameter]
	public EventCallback<string> OnAspectChanged { get; set; }

	private IEnumerable<IdentityCard> FilteredIdentities
	{
		get
		{
			if (!string.IsNullOrWhiteSpace(searchText))
			{
				return identities.Where((IdentityCard i) => i.Name.Contains(searchText, StringComparison.OrdinalIgnoreCase) || i.AlterEgo.Contains(searchText, StringComparison.OrdinalIgnoreCase) || i.Traits.Any((string t) => t.Contains(searchText, StringComparison.OrdinalIgnoreCase)));
			}
			return identities;
		}
	}

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "identity-selector");
		__builder.AddMarkupContent(2, "<h5 class=\"section-title\">Choose Identity</h5>\n    \n    \n    ");
		__builder.OpenElement(3, "div");
		__builder.AddAttribute(4, "class", "mb-3");
		__builder.OpenElement(5, "input");
		__builder.AddAttribute(6, "type", "text");
		__builder.AddAttribute(7, "class", "form-control search-input");
		__builder.AddAttribute(8, "placeholder", "Search heroes...");
		__builder.AddAttribute(9, "value", BindConverter.FormatValue(searchText));
		__builder.AddAttribute(10, "oninput", EventCallback.Factory.CreateBinder(this, (string? __value) =>
		{
			searchText = __value;
		}, searchText));
		__builder.SetUpdatesAttributeName("value");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(11, "\n\n    \n    ");
		__builder.OpenElement(12, "div");
		__builder.AddAttribute(13, "class", "identity-grid");
		foreach (IdentityCard identity in FilteredIdentities)
		{
			__builder.OpenElement(14, "div");
			__builder.AddAttribute(15, "class", "identity-card " + (IsSelected(identity) ? "selected" : ""));
			__builder.AddAttribute(16, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SelectIdentity(identity)));
			__builder.AddAttribute(17, "title", identity.Name);
			__builder.OpenElement(18, "img");
			__builder.AddAttribute(19, "src", identity.ImageUrl);
			__builder.AddAttribute(20, "alt", identity.Name);
			__builder.AddAttribute(21, "class", "identity-image");
			__builder.CloseElement();
			__builder.AddMarkupContent(22, "\n                ");
			__builder.OpenElement(23, "div");
			__builder.AddAttribute(24, "class", "identity-name");
			__builder.AddContent(25, identity.Name);
			__builder.CloseElement();
			__builder.AddMarkupContent(26, "\n                ");
			__builder.OpenElement(27, "div");
			__builder.AddAttribute(28, "class", "identity-traits");
			__builder.AddContent(29, string.Join(", ", identity.Traits));
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		if (SelectedIdentity != null)
		{
			__builder.AddMarkupContent(30, "<h5 class=\"section-title mt-4\">Choose Aspect</h5>\n        ");
			__builder.OpenElement(31, "div");
			__builder.AddAttribute(32, "class", "aspect-grid");
			foreach (AspectInfo aspect in aspects)
			{
				__builder.OpenElement(33, "div");
				__builder.AddAttribute(34, "class", "aspect-card " + ((aspect.Name == SelectedAspect) ? "selected" : "") + " " + aspect.CssClass);
				__builder.AddAttribute(35, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => SelectAspect(aspect.Name)));
				__builder.OpenElement(36, "div");
				__builder.AddAttribute(37, "class", "aspect-icon");
				__builder.AddContent(38, aspect.Icon);
				__builder.CloseElement();
				__builder.AddMarkupContent(39, "\n                    ");
				__builder.OpenElement(40, "div");
				__builder.AddAttribute(41, "class", "aspect-name");
				__builder.AddContent(42, aspect.Name);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.OpenElement(43, "div");
			__builder.AddAttribute(44, "class", "required-cards mt-3");
			__builder.AddMarkupContent(45, "<h6 class=\"subsection-title\">Required Cards</h6>\n            ");
			__builder.OpenElement(46, "div");
			__builder.AddAttribute(47, "class", "required-card-list");
			foreach (DeckBuilderCard requiredCard in SelectedIdentity.RequiredCards)
			{
				__builder.OpenElement(48, "div");
				__builder.AddAttribute(49, "class", "required-card");
				__builder.OpenElement(50, "span");
				__builder.AddAttribute(51, "class", "card-name");
				__builder.AddContent(52, requiredCard.Name);
				__builder.CloseElement();
				__builder.AddMarkupContent(53, "\n                        ");
				__builder.OpenElement(54, "span");
				__builder.AddAttribute(55, "class", "badge bg-secondary");
				__builder.AddContent(56, requiredCard.Type);
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(57, "\n\n");
		__builder.AddMarkupContent(58, "<style>\n    .identity-selector {\n        background: rgba(0, 0, 0, 0.5);\n        border: 1px solid rgba(255, 255, 255, 0.1);\n        border-radius: 8px;\n        padding: 15px;\n    }\n\n    .section-title {\n        color: var(--bs-danger);\n        font-size: 1rem;\n        text-transform: uppercase;\n        letter-spacing: 1px;\n        margin-bottom: 15px;\n    }\n\n    .subsection-title {\n        color: #888;\n        font-size: 0.85rem;\n        text-transform: uppercase;\n        margin-bottom: 10px;\n    }\n\n    .search-input {\n        background: rgba(255, 255, 255, 0.1);\n        border: 1px solid rgba(255, 255, 255, 0.2);\n        color: white;\n    }\n\n    .search-input:focus {\n        background: rgba(255, 255, 255, 0.15);\n        border-color: var(--bs-danger);\n    }\n\n    .identity-grid {\n        display: grid;\n        grid-template-columns: repeat(auto-fill, minmax(80px, 1fr));\n        gap: 10px;\n        max-height: 300px;\n        overflow-y: auto;\n        padding: 5px;\n    }\n\n    .identity-card {\n        background: rgba(255, 255, 255, 0.05);\n        border: 2px solid transparent;\n        border-radius: 8px;\n        padding: 5px;\n        cursor: pointer;\n        transition: all 0.2s;\n        text-align: center;\n    }\n\n    .identity-card:hover {\n        background: rgba(255, 255, 255, 0.1);\n        transform: translateY(-2px);\n    }\n\n    .identity-card.selected {\n        border-color: var(--bs-danger);\n        background: rgba(220, 53, 69, 0.2);\n    }\n\n    .identity-image {\n        width: 100%;\n        height: auto;\n        border-radius: 4px;\n        margin-bottom: 5px;\n    }\n\n    .identity-name {\n        font-size: 0.75rem;\n        font-weight: bold;\n        color: white;\n        margin-bottom: 2px;\n    }\n\n    .identity-traits {\n        font-size: 0.65rem;\n        color: #888;\n    }\n\n    .aspect-grid {\n        display: grid;\n        grid-template-columns: repeat(2, 1fr);\n        gap: 10px;\n    }\n\n    .aspect-card {\n        background: rgba(255, 255, 255, 0.05);\n        border: 2px solid rgba(255, 255, 255, 0.1);\n        border-radius: 8px;\n        padding: 15px;\n        cursor: pointer;\n        transition: all 0.2s;\n        text-align: center;\n    }\n\n    .aspect-card:hover {\n        transform: translateY(-2px);\n    }\n\n    .aspect-card.selected {\n        border-width: 3px;\n    }\n\n    .aspect-card.justice {\n        border-color: #FFD700;\n        background: rgba(255, 215, 0, 0.1);\n    }\n\n    .aspect-card.justice.selected {\n        background: rgba(255, 215, 0, 0.2);\n    }\n\n    .aspect-card.aggression {\n        border-color: #FF4500;\n        background: rgba(255, 69, 0, 0.1);\n    }\n\n    .aspect-card.aggression.selected {\n        background: rgba(255, 69, 0, 0.2);\n    }\n\n    .aspect-card.protection {\n        border-color: #32CD32;\n        background: rgba(50, 205, 50, 0.1);\n    }\n\n    .aspect-card.protection.selected {\n        background: rgba(50, 205, 50, 0.2);\n    }\n\n    .aspect-card.leadership {\n        border-color: #4169E1;\n        background: rgba(65, 105, 225, 0.1);\n    }\n\n    .aspect-card.leadership.selected {\n        background: rgba(65, 105, 225, 0.2);\n    }\n\n    .aspect-icon {\n        font-size: 1.5rem;\n        margin-bottom: 5px;\n    }\n\n    .aspect-name {\n        font-size: 0.85rem;\n        font-weight: bold;\n        text-transform: uppercase;\n    }\n\n    .required-card-list {\n        max-height: 200px;\n        overflow-y: auto;\n    }\n\n    .required-card {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        padding: 5px;\n        background: rgba(255, 255, 255, 0.05);\n        border-radius: 4px;\n        margin-bottom: 5px;\n    }\n\n    .required-card .card-name {\n        color: white;\n        font-size: 0.85rem;\n    }\n</style>");
	}

	protected override async Task OnInitializedAsync()
	{
		await LoadIdentities();
	}

	private async Task LoadIdentities()
	{
		identities = new List<IdentityCard>
		{
			new IdentityCard
			{
				CardId = "spider-man",
				Name = "Spider-Man",
				AlterEgo = "Peter Parker",
				HandSize = 5,
				HitPoints = 10,
				Traits = new List<string> { "Avenger" },
				ImageUrl = "/images/heroes/spider-man.jpg",
				RequiredCards = new List<DeckBuilderCard>
				{
					new DeckBuilderCard
					{
						CardId = "web-shooter",
						Name = "Web-Shooter",
						Type = "Upgrade"
					},
					new DeckBuilderCard
					{
						CardId = "spider-tracer",
						Name = "Spider-Tracer",
						Type = "Upgrade"
					},
					new DeckBuilderCard
					{
						CardId = "swinging-web-kick",
						Name = "Swinging Web Kick",
						Type = "Event"
					},
					new DeckBuilderCard
					{
						CardId = "backflip",
						Name = "Backflip",
						Type = "Event"
					},
					new DeckBuilderCard
					{
						CardId = "enhanced-spider-sense",
						Name = "Enhanced Spider-Sense",
						Type = "Event"
					}
				}
			},
			new IdentityCard
			{
				CardId = "captain-marvel",
				Name = "Captain Marvel",
				AlterEgo = "Carol Danvers",
				HandSize = 5,
				HitPoints = 12,
				Traits = new List<string> { "Avenger", "Soldier" },
				ImageUrl = "/images/heroes/captain-marvel.jpg",
				RequiredCards = new List<DeckBuilderCard>
				{
					new DeckBuilderCard
					{
						CardId = "cosmic-flight",
						Name = "Cosmic Flight",
						Type = "Upgrade"
					},
					new DeckBuilderCard
					{
						CardId = "energy-channel",
						Name = "Energy Channel",
						Type = "Upgrade"
					},
					new DeckBuilderCard
					{
						CardId = "photonic-blast",
						Name = "Photonic Blast",
						Type = "Event"
					},
					new DeckBuilderCard
					{
						CardId = "energy-absorption",
						Name = "Energy Absorption",
						Type = "Event"
					},
					new DeckBuilderCard
					{
						CardId = "captains-helmet",
						Name = "Captain's Helmet",
						Type = "Upgrade"
					}
				}
			},
			new IdentityCard
			{
				CardId = "she-hulk",
				Name = "She-Hulk",
				AlterEgo = "Jennifer Walters",
				HandSize = 4,
				HitPoints = 15,
				Traits = new List<string> { "Avenger", "Gamma" },
				ImageUrl = "/images/heroes/she-hulk.jpg",
				RequiredCards = new List<DeckBuilderCard>
				{
					new DeckBuilderCard
					{
						CardId = "superhuman-law-division",
						Name = "Superhuman Law Division",
						Type = "Support"
					},
					new DeckBuilderCard
					{
						CardId = "legal-practice",
						Name = "Legal Practice",
						Type = "Event"
					},
					new DeckBuilderCard
					{
						CardId = "ground-stomp",
						Name = "Ground Stomp",
						Type = "Event"
					},
					new DeckBuilderCard
					{
						CardId = "one-two-punch",
						Name = "One-Two Punch",
						Type = "Event"
					},
					new DeckBuilderCard
					{
						CardId = "split-personality",
						Name = "Split Personality",
						Type = "Event"
					}
				}
			},
			new IdentityCard
			{
				CardId = "iron-man",
				Name = "Iron Man",
				AlterEgo = "Tony Stark",
				HandSize = 5,
				HitPoints = 9,
				Traits = new List<string> { "Avenger" },
				ImageUrl = "/images/heroes/iron-man.jpg",
				RequiredCards = new List<DeckBuilderCard>
				{
					new DeckBuilderCard
					{
						CardId = "arc-reactor",
						Name = "Arc Reactor",
						Type = "Upgrade"
					},
					new DeckBuilderCard
					{
						CardId = "mark-v-armor",
						Name = "Mark V Armor",
						Type = "Upgrade"
					},
					new DeckBuilderCard
					{
						CardId = "mark-v-helmet",
						Name = "Mark V Helmet",
						Type = "Upgrade"
					},
					new DeckBuilderCard
					{
						CardId = "powered-gauntlets",
						Name = "Powered Gauntlets",
						Type = "Upgrade"
					},
					new DeckBuilderCard
					{
						CardId = "rocket-boots",
						Name = "Rocket Boots",
						Type = "Upgrade"
					},
					new DeckBuilderCard
					{
						CardId = "repulsor-blast",
						Name = "Repulsor Blast",
						Type = "Event"
					},
					new DeckBuilderCard
					{
						CardId = "supersonic-punch",
						Name = "Supersonic Punch",
						Type = "Event"
					}
				}
			},
			new IdentityCard
			{
				CardId = "black-panther",
				Name = "Black Panther",
				AlterEgo = "T'Challa",
				HandSize = 5,
				HitPoints = 11,
				Traits = new List<string> { "Avenger", "Wakanda" },
				ImageUrl = "/images/heroes/black-panther.jpg",
				RequiredCards = new List<DeckBuilderCard>
				{
					new DeckBuilderCard
					{
						CardId = "vibranium",
						Name = "Vibranium",
						Type = "Resource"
					},
					new DeckBuilderCard
					{
						CardId = "energy-daggers",
						Name = "Energy Daggers",
						Type = "Event"
					},
					new DeckBuilderCard
					{
						CardId = "panther-claws",
						Name = "Panther Claws",
						Type = "Upgrade"
					},
					new DeckBuilderCard
					{
						CardId = "tactical-genius",
						Name = "Tactical Genius",
						Type = "Upgrade"
					},
					new DeckBuilderCard
					{
						CardId = "vibranium-suit",
						Name = "Vibranium Suit",
						Type = "Upgrade"
					},
					new DeckBuilderCard
					{
						CardId = "wakanda-forever",
						Name = "Wakanda Forever!",
						Type = "Event"
					},
					new DeckBuilderCard
					{
						CardId = "ancestral-knowledge",
						Name = "Ancestral Knowledge",
						Type = "Support"
					},
					new DeckBuilderCard
					{
						CardId = "shuri",
						Name = "Shuri",
						Type = "Support"
					}
				}
			}
		};
	}

	private bool IsSelected(IdentityCard identity)
	{
		return SelectedIdentity?.CardId == identity.CardId;
	}

	private async Task SelectIdentity(IdentityCard identity)
	{
		if (SelectedIdentity?.CardId != identity.CardId)
		{
			SelectedIdentity = identity;
			await SelectedIdentityChanged.InvokeAsync(identity);
			await OnIdentityChanged.InvokeAsync(identity);
		}
	}

	private async Task SelectAspect(string aspect)
	{
		if (SelectedAspect != aspect)
		{
			SelectedAspect = aspect;
			await SelectedAspectChanged.InvokeAsync(aspect);
			await OnAspectChanged.InvokeAsync(aspect);
		}
	}
}
