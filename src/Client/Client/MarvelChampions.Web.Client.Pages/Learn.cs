using System;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Pages;

[AllowAnonymous]
[Route("/learn")]
public class Learn : ComponentBase
{
	private bool starting;

	private string? error;

	[Inject]
	private UiVersionService Ui { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	[Inject]
	private IGameApiService GameApi { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenComponent<PageTitle>(0);
		__builder.AddAttribute(1, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddMarkupContent(2, "Learn to play · Marvel Champions");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(3, "\n\n");
		__builder.OpenElement(4, "div");
		__builder.AddAttribute(5, "class", "page");
		__builder.OpenElement(6, "div");
		__builder.AddAttribute(7, "class", "page__inner learn");
		__builder.AddMarkupContent(8, "<div class=\"page__eyebrow\">Learn to play</div>\n    ");
		__builder.AddMarkupContent(9, "<h1 class=\"page__title\">Your first game</h1>\n    ");
		__builder.AddMarkupContent(10, "<p class=\"learn__lead\">\n      Play Spider-Man against Rhino, the first game in the Core Set, with a coach beside you.\n      The coach explains each part of a turn as it comes up: paying for cards, your two forms,\n      attacking and thwarting, the villain's turn, minions and side schemes.\n    </p>\n    ");
		__builder.AddMarkupContent(11, "<ul class=\"learn__facts t-small t-ink-3\"><li>About 20 minutes.</li>\n      <li>The first rounds are set up to show you everything, then you play the rest yourself.</li>\n      <li>Hide the coach whenever you like. It can give a hint once you're on your own.</li></ul>\n    ");
		__builder.OpenElement(12, "div");
		__builder.AddAttribute(13, "class", "learn__go");
		__builder.OpenComponent<Button>(14);
		__builder.AddComponentParameter(15, "Weight", "primary");
		__builder.AddComponentParameter(16, "Size", "lg");
		__builder.AddComponentParameter(17, "Disabled", RuntimeHelpers.TypeCheck(starting));
		__builder.AddComponentParameter(18, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Start)));
		__builder.AddAttribute(19, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(20, starting ? "Dealing the cards…" : "Start the tutorial");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(21, "\n      ");
		__builder.OpenComponent<Button>(22);
		__builder.AddComponentParameter(23, "Weight", "quiet");
		__builder.AddComponentParameter(24, "Href", "/play");
		__builder.AddAttribute(25, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(26, "I know how to play");
		}));
		__builder.CloseComponent();
		__builder.CloseElement();
		if (error != null)
		{
			__builder.OpenElement(27, "p");
			__builder.AddAttribute(28, "class", "t-small learn__error");
			__builder.AddAttribute(29, "role", "alert");
			__builder.AddContent(30, error);
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private async Task Start()
	{
		if (starting)
		{
			return;
		}
		starting = true;
		error = null;
		GameStateSnapshot gameStateSnapshot = await GameApi.CreateTutorialGameAsync("rhino");
		if (gameStateSnapshot == null || string.IsNullOrEmpty(gameStateSnapshot.GameId))
		{
			error = "The tutorial could not be started. Please try again.";
			starting = false;
			return;
		}
		Navigation.NavigateTo("/game/" + gameStateSnapshot.GameId);
		if (!Ui.IsV2)
		{
			await Ui.SwitchToAsync("v2");
		}
	}
}
