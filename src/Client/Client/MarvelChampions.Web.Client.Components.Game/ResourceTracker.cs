using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Game;

public class ResourceTracker : ComponentBase
{
	[Parameter]
	public List<CardDto>? HandCards { get; set; }

	[Parameter]
	public List<ResourceAbilityDto>? ResourceAbilities { get; set; }

	private bool IsExpanded { get; set; }

	private int TargetCost { get; set; }

	private int PhysicalCount => CalculateResourceCount("Physical");

	private int MentalCount => CalculateResourceCount("Mental");

	private int EnergyCount => CalculateResourceCount("Energy");

	private int WildCount => CalculateResourceCount("Wild");

	private int TotalResources => PhysicalCount + MentalCount + EnergyCount + WildCount;

	private bool CanAfford => TotalResources >= TargetCost;

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "resource-tracker " + (IsExpanded ? "expanded" : "collapsed"));
		__builder.OpenElement(2, "div");
		__builder.AddAttribute(3, "class", "tracker-header");
		__builder.AddAttribute(4, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Action)ToggleExpand));
		__builder.OpenElement(5, "div");
		__builder.AddAttribute(6, "class", "resource-summary");
		__builder.AddMarkupContent(7, "<span class=\"tracker-title\">Resources</span>\n            ");
		__builder.OpenElement(8, "div");
		__builder.AddAttribute(9, "class", "resource-totals");
		__builder.OpenElement(10, "span");
		__builder.AddAttribute(11, "class", "resource-total physical");
		__builder.AddAttribute(12, "title", "Physical");
		__builder.AddMarkupContent(13, "<span class=\"resource-icon\">\ud83d\udcaa</span>\n                    ");
		__builder.OpenElement(14, "span");
		__builder.AddAttribute(15, "class", "resource-count");
		__builder.AddContent(16, PhysicalCount);
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(17, "\n                ");
		__builder.OpenElement(18, "span");
		__builder.AddAttribute(19, "class", "resource-total mental");
		__builder.AddAttribute(20, "title", "Mental");
		__builder.AddMarkupContent(21, "<span class=\"resource-icon\">\ud83e\udde0</span>\n                    ");
		__builder.OpenElement(22, "span");
		__builder.AddAttribute(23, "class", "resource-count");
		__builder.AddContent(24, MentalCount);
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(25, "\n                ");
		__builder.OpenElement(26, "span");
		__builder.AddAttribute(27, "class", "resource-total energy");
		__builder.AddAttribute(28, "title", "Energy");
		__builder.AddMarkupContent(29, "<span class=\"resource-icon\">⚡</span>\n                    ");
		__builder.OpenElement(30, "span");
		__builder.AddAttribute(31, "class", "resource-count");
		__builder.AddContent(32, EnergyCount);
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(33, "\n                ");
		__builder.OpenElement(34, "span");
		__builder.AddAttribute(35, "class", "resource-total wild");
		__builder.AddAttribute(36, "title", "Wild");
		__builder.AddMarkupContent(37, "<span class=\"resource-icon\">✨</span>\n                    ");
		__builder.OpenElement(38, "span");
		__builder.AddAttribute(39, "class", "resource-count");
		__builder.AddContent(40, WildCount);
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(41, "\n                ");
		__builder.OpenElement(42, "span");
		__builder.AddAttribute(43, "class", "resource-total all");
		__builder.AddAttribute(44, "title", "Total");
		__builder.AddMarkupContent(45, "<span class=\"total-label\">Total:</span>\n                    ");
		__builder.OpenElement(46, "span");
		__builder.AddAttribute(47, "class", "resource-count");
		__builder.AddContent(48, TotalResources);
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(49, "\n        ");
		__builder.OpenElement(50, "button");
		__builder.AddAttribute(51, "class", "expand-toggle");
		__builder.OpenElement(52, "span");
		__builder.AddAttribute(53, "class", "toggle-icon");
		__builder.AddContent(54, IsExpanded ? "▼" : "▶");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		if (IsExpanded)
		{
			__builder.OpenElement(55, "div");
			__builder.AddAttribute(56, "class", "resource-details");
			__builder.OpenElement(57, "div");
			__builder.AddAttribute(58, "class", "resource-sources");
			__builder.AddMarkupContent(59, "<h6>Available Sources</h6>");
			List<CardDto>? handCards = HandCards;
			if (handCards != null && handCards.Any())
			{
				__builder.OpenElement(60, "div");
				__builder.AddAttribute(61, "class", "source-category");
				__builder.AddMarkupContent(62, "<div class=\"category-header\">Hand Cards</div>\n                        ");
				__builder.OpenElement(63, "div");
				__builder.AddAttribute(64, "class", "source-list");
				foreach (CardDto item in HandCards.Where((CardDto c) => c.Resources?.Any() ?? false))
				{
					__builder.OpenElement(65, "div");
					__builder.AddAttribute(66, "class", "resource-source");
					__builder.OpenElement(67, "span");
					__builder.AddAttribute(68, "class", "source-name");
					__builder.AddContent(69, item.Name);
					__builder.CloseElement();
					__builder.AddMarkupContent(70, "\n                                    ");
					__builder.OpenElement(71, "div");
					__builder.AddAttribute(72, "class", "source-resources");
					foreach (CardResourceDto resource in item.Resources)
					{
						for (int num = 0; num < resource.Amount; num++)
						{
							__builder.OpenElement(73, "span");
							__builder.AddAttribute(74, "class", "resource-pip " + GetResourceClass(resource.Symbol));
							__builder.AddAttribute(75, "title", resource.Symbol);
							__builder.CloseElement();
						}
					}
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			List<ResourceAbilityDto>? resourceAbilities = ResourceAbilities;
			if (resourceAbilities != null && resourceAbilities.Any())
			{
				__builder.OpenElement(76, "div");
				__builder.AddAttribute(77, "class", "source-category");
				__builder.AddMarkupContent(78, "<div class=\"category-header\">Abilities</div>\n                        ");
				__builder.OpenElement(79, "div");
				__builder.AddAttribute(80, "class", "source-list");
				foreach (ResourceAbilityDto item2 in ResourceAbilities.Where((ResourceAbilityDto a) => a.Available))
				{
					__builder.OpenElement(81, "div");
					__builder.AddAttribute(82, "class", "resource-source " + ((!item2.Available) ? "unavailable" : ""));
					__builder.OpenElement(83, "span");
					__builder.AddAttribute(84, "class", "source-name");
					__builder.AddContent(85, item2.SourceCardName);
					__builder.CloseElement();
					__builder.AddMarkupContent(86, "\n                                    ");
					__builder.OpenElement(87, "div");
					__builder.AddAttribute(88, "class", "source-resources");
					for (int num2 = 0; num2 < item2.Amount; num2++)
					{
						__builder.OpenElement(89, "span");
						__builder.AddAttribute(90, "class", "resource-pip " + GetResourceClass(item2.ResourceType));
						__builder.AddAttribute(91, "title", item2.ResourceType);
						__builder.CloseElement();
					}
					if (!string.IsNullOrEmpty(item2.Restriction))
					{
						__builder.OpenElement(92, "span");
						__builder.AddAttribute(93, "class", "restriction-badge");
						__builder.AddContent(94, item2.Restriction);
						__builder.CloseElement();
					}
					__builder.CloseElement();
					__builder.CloseElement();
				}
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.OpenElement(95, "div");
			__builder.AddAttribute(96, "class", "resource-calculator");
			__builder.AddMarkupContent(97, "<div class=\"calc-header\">Quick Calculator</div>\n                    ");
			__builder.OpenElement(98, "div");
			__builder.AddAttribute(99, "class", "calc-row");
			__builder.AddMarkupContent(100, "<span class=\"calc-label\">For cost:</span>\n                        ");
			__builder.OpenElement(101, "input");
			__builder.AddAttribute(102, "type", "number");
			__builder.AddAttribute(103, "min", "0");
			__builder.AddAttribute(104, "max", "20");
			__builder.AddAttribute(105, "class", "cost-input");
			__builder.AddAttribute(106, "value", BindConverter.FormatValue(TargetCost, CultureInfo.InvariantCulture));
			__builder.AddAttribute(107, "oninput", EventCallback.Factory.CreateBinder(this, (int __value) =>
			{
				TargetCost = __value;
			}, TargetCost, CultureInfo.InvariantCulture));
			__builder.SetUpdatesAttributeName("value");
			__builder.CloseElement();
			__builder.AddMarkupContent(108, "\n                        ");
			__builder.OpenElement(109, "span");
			__builder.AddAttribute(110, "class", "calc-result " + (CanAfford ? "affordable" : "unaffordable"));
			if (TargetCost > 0)
			{
				__builder.AddContent(111, CanAfford ? "✓ Affordable" : $"Need {TargetCost - TotalResources} more");
			}
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(112, "\n\n\n");
		__builder.AddMarkupContent(113, "<style>\n    .resource-tracker {\n        position: fixed;\n        top: 70px;\n        right: 20px;\n        background: rgba(13, 17, 23, 0.95);\n        border: 1px solid var(--border-default);\n        border-radius: 8px;\n        box-shadow: 0 4px 20px rgba(0, 0, 0, 0.5);\n        z-index: 100;\n        transition: all 0.3s ease;\n        max-width: 320px;\n    }\n\n    .resource-tracker.collapsed {\n        width: auto;\n    }\n\n    .resource-tracker.expanded {\n        width: 320px;\n    }\n\n    .tracker-header {\n        padding: 10px 15px;\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        cursor: pointer;\n        border-bottom: 1px solid var(--border-default);\n    }\n\n    .resource-summary {\n        display: flex;\n        flex-direction: column;\n        gap: 8px;\n    }\n\n    .tracker-title {\n        font-weight: bold;\n        color: var(--text-primary);\n        font-size: 0.9rem;\n    }\n\n    .resource-totals {\n        display: flex;\n        gap: 12px;\n        align-items: center;\n    }\n\n    .resource-total {\n        display: flex;\n        align-items: center;\n        gap: 4px;\n        padding: 3px 8px;\n        border-radius: 4px;\n        background: rgba(255, 255, 255, 0.05);\n    }\n\n    .resource-total.physical {\n        background: rgba(220, 53, 69, 0.2);\n    }\n\n    .resource-total.mental {\n        background: rgba(13, 110, 253, 0.2);\n    }\n\n    .resource-total.energy {\n        background: rgba(255, 193, 7, 0.2);\n    }\n\n    .resource-total.wild {\n        background: rgba(25, 135, 84, 0.2);\n    }\n\n    .resource-total.all {\n        background: rgba(108, 117, 125, 0.2);\n        font-weight: bold;\n    }\n\n    .resource-icon {\n        font-size: 1rem;\n    }\n\n    .resource-count {\n        font-weight: bold;\n        color: #f0f6fc;\n    }\n\n    .total-label {\n        color: var(--text-secondary);\n        font-size: 0.85rem;\n    }\n\n    .expand-toggle {\n        background: transparent;\n        border: none;\n        color: var(--text-secondary);\n        cursor: pointer;\n        padding: 4px 8px;\n        transition: color 0.2s;\n    }\n\n    .expand-toggle:hover {\n        color: var(--text-primary);\n    }\n\n    .resource-details {\n        padding: 15px;\n        animation: slideDown 0.2s ease;\n    }\n\n    @keyframes slideDown {\n        from {\n            opacity: 0;\n            transform: translateY(-10px);\n        }\n        to {\n            opacity: 1;\n            transform: translateY(0);\n        }\n    }\n\n    .resource-sources h6 {\n        margin: 0 0 10px 0;\n        color: var(--text-secondary);\n        font-size: 0.85rem;\n    }\n\n    .source-category {\n        margin-bottom: 15px;\n    }\n\n    .category-header {\n        font-weight: bold;\n        color: var(--color-info);\n        font-size: 0.8rem;\n        margin-bottom: 8px;\n        padding-bottom: 4px;\n        border-bottom: 1px solid var(--surface-input);\n    }\n\n    .source-list {\n        display: flex;\n        flex-direction: column;\n        gap: 6px;\n    }\n\n    .resource-source {\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n        padding: 4px 8px;\n        background: rgba(255, 255, 255, 0.03);\n        border-radius: 4px;\n        transition: background 0.2s;\n    }\n\n    .resource-source:hover {\n        background: rgba(255, 255, 255, 0.08);\n    }\n\n    .resource-source.unavailable {\n        opacity: 0.5;\n    }\n\n    .source-name {\n        color: var(--text-primary);\n        font-size: 0.8rem;\n        flex: 1;\n    }\n\n    .source-resources {\n        display: flex;\n        gap: 3px;\n        align-items: center;\n    }\n\n    .resource-pip {\n        width: 14px;\n        height: 14px;\n        border-radius: 50%;\n        box-shadow: 0 1px 3px rgba(0, 0, 0, 0.5);\n    }\n\n    .resource-physical {\n        background: linear-gradient(135deg, var(--color-danger), #921925);\n    }\n\n    .resource-mental {\n        background: linear-gradient(135deg, #0d6efd, #0a4fbd);\n    }\n\n    .resource-energy {\n        background: linear-gradient(135deg, var(--color-warning), #cc9a06);\n    }\n\n    .resource-wild {\n        background: linear-gradient(135deg, #198754, #0d5a38);\n    }\n\n    .restriction-badge {\n        font-size: 0.65rem;\n        padding: 2px 6px;\n        background: rgba(248, 81, 73, 0.2);\n        color: var(--color-danger);\n        border-radius: 3px;\n        margin-left: 6px;\n    }\n\n    .resource-calculator {\n        margin-top: 15px;\n        padding-top: 15px;\n        border-top: 1px solid var(--border-default);\n    }\n\n    .calc-header {\n        font-weight: bold;\n        color: var(--text-secondary);\n        font-size: 0.8rem;\n        margin-bottom: 8px;\n    }\n\n    .calc-row {\n        display: flex;\n        align-items: center;\n        gap: 8px;\n    }\n\n    .calc-label {\n        color: var(--text-secondary);\n        font-size: 0.85rem;\n    }\n\n    .cost-input {\n        width: 60px;\n        padding: 4px 8px;\n        background: var(--surface-base);\n        border: 1px solid var(--border-default);\n        border-radius: 4px;\n        color: var(--text-primary);\n        font-size: 0.9rem;\n    }\n\n    .calc-result {\n        font-size: 0.85rem;\n        font-weight: bold;\n    }\n\n    .calc-result.affordable {\n        color: var(--color-success);\n    }\n\n    .calc-result.unaffordable {\n        color: var(--color-danger);\n    }\n</style>");
	}

	private void ToggleExpand()
	{
		IsExpanded = !IsExpanded;
	}

	private int CalculateResourceCount(string resourceType)
	{
		int num = 0;
		if (HandCards != null)
		{
			foreach (CardDto handCard in HandCards)
			{
				if (handCard.Resources == null)
				{
					continue;
				}
				foreach (CardResourceDto resource in handCard.Resources)
				{
					if (resource.Symbol == resourceType || resource.Symbol == "Wild")
					{
						num += resource.Amount;
					}
				}
			}
		}
		if (ResourceAbilities != null)
		{
			foreach (ResourceAbilityDto item in ResourceAbilities.Where((ResourceAbilityDto a) => a.Available))
			{
				if (item.ResourceType == resourceType || item.ResourceType == "Wild")
				{
					num += item.Amount;
				}
			}
		}
		return num;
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
}
