using System;
using System.Collections.Generic;
using System.Linq;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Shared.Contracts;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.Game.V2;

public class CivilWarResult : ComponentBase
{
	[Inject]
	private NavigationManager Nav { get; set; }

	[Parameter]
	[EditorRequired]
	public CompetitiveStateDto State { get; set; } = new CompetitiveStateDto();

	[Parameter]
	public List<PlayerStateDto> Seats { get; set; } = new List<PlayerStateDto>();

	[Parameter]
	public int MySide { get; set; }

	[Parameter]
	public int Turns { get; set; }

	[Parameter]
	public EventCallback OnPeekBoard { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "cw-result");
		__builder.OpenElement(2, "div");
		__builder.AddAttribute(3, "class", "page__eyebrow");
		__builder.AddMarkupContent(4, "Civil War · ");
		__builder.AddContent(5, State.TeamSize);
		__builder.AddContent(6, "v");
		__builder.AddContent(7, State.TeamSize);
		__builder.CloseElement();
		__builder.AddMarkupContent(8, "\n    ");
		__builder.OpenElement(9, "h1");
		__builder.AddAttribute(10, "class", "cw-result__title");
		RenderTreeBuilder renderTreeBuilder = __builder;
		string? textContent;
		if (State.WinningSide > 0)
		{
			textContent = "The " + CivilWarCatalog.SideName(State.WinningSide) + " team wins";
		}
		else if (State.IsTie)
		{
			textContent = "A tie";
		}
		else
		{
			textContent = (State.BothLost ? "Both teams lost" : "Game over");
		}
		renderTreeBuilder.AddContent(11, textContent);
		__builder.CloseElement();
		if (MySide > 0 && State.WinningSide > 0)
		{
			__builder.OpenElement(12, "p");
			__builder.AddAttribute(13, "class", "cw-result__mine " + ((MySide == State.WinningSide) ? "is-win" : "is-loss"));
			__builder.AddContent(14, (MySide == State.WinningSide) ? "Your side won." : "Your side lost.");
			__builder.CloseElement();
		}
		__builder.OpenElement(15, "p");
		__builder.AddAttribute(16, "class", "t-small t-ink-2");
		__builder.AddContent(17, State.Summary);
		__builder.CloseElement();
		if (!string.IsNullOrEmpty(State.TieBreak))
		{
			__builder.OpenElement(18, "p");
			__builder.AddAttribute(19, "class", "t-small t-ink-3");
			__builder.AddContent(20, "Tie-break: ");
			__builder.AddContent(21, State.TieBreak);
			__builder.CloseElement();
		}
		__builder.OpenElement(22, "div");
		__builder.AddAttribute(23, "class", "cw-result__sides");
		foreach (CompetitiveSideDto item in State.Sides.OrderBy((CompetitiveSideDto s) => s.Side))
		{
			__builder.OpenElement(24, "div");
			__builder.AddAttribute(25, "class", "cw-result__side " + ((item.Side == 1) ? "is-reg" : "is-res") + " " + ((item.Side == State.WinningSide) ? "is-winner" : ""));
			__builder.OpenElement(26, "b");
			__builder.AddContent(27, item.Name);
			__builder.CloseElement();
			__builder.AddMarkupContent(28, "\n                ");
			__builder.OpenElement(29, "span");
			__builder.AddAttribute(30, "class", "t-small t-ink-2");
			__builder.AddContent(31, "Leader: ");
			__builder.AddContent(32, item.LeaderName);
			__builder.CloseElement();
			foreach (int seat in item.Seats)
			{
				PlayerStateDto playerStateDto = Seats.FirstOrDefault((PlayerStateDto x) => x.PlayerNumber == seat);
				if (playerStateDto != null)
				{
					__builder.OpenElement(33, "span");
					__builder.AddAttribute(34, "class", "t-small");
					__builder.AddContent(35, playerStateDto.PlayerName);
					__builder.AddMarkupContent(36, " · ");
					__builder.AddContent(37, playerStateDto.HeroName);
					__builder.AddContent(38, " ");
					__builder.AddContent(39, playerStateDto.IsEliminated ? "(defeated)" : $"{playerStateDto.Health}/{playerStateDto.MaxHealth} hp");
					__builder.CloseElement();
				}
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(40, "\n    ");
		__builder.OpenElement(41, "p");
		__builder.AddAttribute(42, "class", "t-small t-ink-3");
		__builder.AddContent(43, Turns);
		__builder.AddContent(44, " rounds.");
		__builder.CloseElement();
		__builder.AddMarkupContent(45, "\n    ");
		__builder.OpenElement(46, "div");
		__builder.AddAttribute(47, "class", "table__acts");
		__builder.OpenComponent<Button>(48);
		__builder.AddComponentParameter(49, "Weight", "primary");
		__builder.AddComponentParameter(50, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)GoCivilWar)));
		__builder.AddAttribute(51, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
		{
			renderTreeBuilder2.AddContent(52, "Back to Civil War");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(53, "\n        ");
		__builder.OpenComponent<Button>(54);
		__builder.AddComponentParameter(55, "Weight", "quiet");
		__builder.AddComponentParameter(56, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, OnPeekBoard)));
		__builder.AddAttribute(57, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
		{
			renderTreeBuilder2.AddContent(58, "See the board");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(59, "\n        ");
		__builder.OpenComponent<Button>(60);
		__builder.AddComponentParameter(61, "Weight", "quiet");
		__builder.AddComponentParameter(62, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Action)GoPlay)));
		__builder.AddAttribute(63, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder2) =>
		{
			renderTreeBuilder2.AddContent(64, "Play");
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private void GoCivilWar()
	{
		Nav.NavigateTo("/civilwar");
	}

	private void GoPlay()
	{
		Nav.NavigateTo("/");
	}
}
