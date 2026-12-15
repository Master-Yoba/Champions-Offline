using System;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Game;

public class CardDisplay : ComponentBase
{
	[Parameter]
	public CardDto Card { get; set; } = new CardDto();

	[Parameter]
	public bool IsSelected { get; set; }

	[Parameter]
	public bool IsClickable { get; set; } = true;

	[Parameter]
	public bool ShowStats { get; set; } = true;

	[Parameter]
	public EventCallback<CardDto> OnCardClicked { get; set; }

	[Parameter]
	public EventCallback<CardDto> OnCardHover { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "card-display " + (IsSelected ? "selected" : "") + " " + (IsClickable ? "clickable" : ""));
		__builder.AddAttribute(2, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)OnClick));
		__builder.AddAttribute(3, "onmouseenter", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ShowDetails));
		__builder.AddAttribute(4, "onmouseleave", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)HideDetails));
		__builder.OpenElement(5, "div");
		__builder.AddAttribute(6, "class", "card-inner bg-dark border " + GetBorderClass() + " rounded");
		__builder.OpenElement(7, "div");
		__builder.AddAttribute(8, "class", "card-header-bar " + GetTypeColorClass() + " p-1");
		__builder.OpenElement(9, "span");
		__builder.AddAttribute(10, "class", "card-cost badge bg-dark");
		__builder.AddContent(11, Card.Cost);
		__builder.CloseElement();
		__builder.AddMarkupContent(12, "\n            ");
		__builder.OpenElement(13, "span");
		__builder.AddAttribute(14, "class", "card-type small");
		__builder.AddContent(15, Card.Type);
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(16, "\n        ");
		__builder.OpenElement(17, "div");
		__builder.AddAttribute(18, "class", "card-name text-center py-1");
		__builder.OpenElement(19, "small");
		__builder.AddAttribute(20, "class", "fw-bold");
		__builder.AddContent(21, Card.Name);
		__builder.CloseElement();
		__builder.CloseElement();
		if (ShowStats)
		{
			__builder.OpenElement(22, "div");
			__builder.AddAttribute(23, "class", "card-stats d-flex justify-content-around small text-muted");
			if (Card.Attack > 0)
			{
				__builder.OpenElement(24, "span");
				__builder.AddContent(25, "ATK: ");
				__builder.AddContent(26, Card.Attack);
				__builder.CloseElement();
			}
			if (Card.Thwart > 0)
			{
				__builder.OpenElement(27, "span");
				__builder.AddContent(28, "THW: ");
				__builder.AddContent(29, Card.Thwart);
				__builder.CloseElement();
			}
			if (Card.Health > 0)
			{
				__builder.OpenElement(30, "span");
				__builder.AddContent(31, "HP: ");
				__builder.AddContent(32, Card.Health);
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.AddMarkupContent(33, "\n\n\n");
		__builder.AddMarkupContent(34, "<style>\n    .card-display {\n        width: 100px;\n        cursor: default;\n        transition: transform 0.2s, box-shadow 0.2s;\n    }\n\n    .card-display.clickable {\n        cursor: pointer;\n    }\n\n    .card-display.clickable:hover {\n        transform: translateY(-5px);\n        box-shadow: 0 4px 15px rgba(255, 255, 255, 0.2);\n    }\n\n    .card-display.selected {\n        transform: translateY(-10px);\n        box-shadow: 0 4px 15px rgba(220, 53, 69, 0.5);\n    }\n\n    .card-display.selected .card-inner {\n        border-color: var(--color-danger) !important;\n        border-width: 2px !important;\n    }\n\n    .card-inner {\n        min-height: 120px;\n    }\n\n    .card-header-bar {\n        font-size: 0.7rem;\n        display: flex;\n        justify-content: space-between;\n        align-items: center;\n    }\n\n    .card-cost {\n        font-size: 0.8rem;\n    }\n\n    .card-name {\n        font-size: 0.75rem;\n        min-height: 40px;\n        display: flex;\n        align-items: center;\n        justify-content: center;\n    }\n\n    .card-stats {\n        font-size: 0.65rem;\n        padding: 2px;\n    }\n</style>");
	}

	private async Task OnClick()
	{
		if (IsClickable && OnCardClicked.HasDelegate)
		{
			await OnCardClicked.InvokeAsync(Card);
		}
	}

	private async Task ShowDetails()
	{
		if (OnCardHover.HasDelegate)
		{
			await OnCardHover.InvokeAsync(Card);
		}
	}

	private async Task HideDetails()
	{
		if (OnCardHover.HasDelegate)
		{
			await OnCardHover.InvokeAsync(null);
		}
	}

	private string GetBorderClass()
	{
		return Card.Type switch
		{
			"Event" => "border-info",
			"Ally" => "border-warning",
			"Support" => "border-success",
			"Upgrade" => "border-primary",
			"Resource" => "border-secondary",
			_ => "border-secondary",
		};
	}

	private string GetTypeColorClass()
	{
		return Card.Type switch
		{
			"Event" => "bg-info bg-opacity-25",
			"Ally" => "bg-warning bg-opacity-25",
			"Support" => "bg-success bg-opacity-25",
			"Upgrade" => "bg-primary bg-opacity-25",
			"Resource" => "bg-secondary bg-opacity-25",
			_ => "bg-secondary bg-opacity-25",
		};
	}
}
