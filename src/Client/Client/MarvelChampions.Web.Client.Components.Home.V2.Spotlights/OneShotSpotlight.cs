using System;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Client.Services;
using MarvelChampions.Web.Shared.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Home.V2.Spotlights;

public class OneShotSpotlight : ComponentBase
{
	[Parameter]
	public EventCallback OnDone { get; set; }

	private static OneShot? Current => OneShotCatalog.All.FirstOrDefault();

	private static string? Art => VillainArt.For(Current?.ArtVillainId);

	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "relspot relspot--oneshot");
		__builder.AddMarkupContent(2, "<div class=\"relspot__glow\" aria-hidden=\"true\"></div>");
		if (Art != null)
		{
			__builder.OpenElement(3, "div");
			__builder.AddAttribute(4, "class", "relspot__fan");
			__builder.AddAttribute(5, "aria-hidden", "true");
			__builder.OpenElement(6, "img");
			__builder.AddAttribute(7, "class", "relspot__card");
			__builder.AddAttribute(8, "style", "--i:0; --n:1");
			__builder.AddAttribute(9, "src", Art);
			__builder.AddAttribute(10, "alt");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.OpenElement(11, "div");
		__builder.AddAttribute(12, "class", "relspot__copy");
		__builder.OpenElement(13, "div");
		__builder.AddAttribute(14, "class", "relspot__eyebrow");
		__builder.AddMarkupContent(15, "FFG Weekly One-Shots · ");
		__builder.AddContent(16, Current?.PostedOn.ToString("MMM d"));
		__builder.CloseElement();
		__builder.AddMarkupContent(17, "\n        ");
		__builder.OpenElement(18, "h2");
		__builder.AddAttribute(19, "class", "relspot__title");
		__builder.AddContent(20, Current?.Name ?? "Weekly one-shots");
		__builder.CloseElement();
		if (Current != null)
		{
			foreach (string item in Current.Text)
			{
				__builder.OpenElement(21, "p");
				__builder.AddAttribute(22, "class", "relspot__lede");
				__builder.AddContent(23, item);
				__builder.CloseElement();
			}
		}
		__builder.OpenElement(24, "p");
		__builder.AddAttribute(25, "class", "relspot__lede");
		__builder.AddMarkupContent(26, "\n            Your deck is checked when the game starts and the extra rules are enforced in play.\n            Pick the ");
		OneShot? current2 = Current;
		__builder.AddContent(27, (current2 != null && current2.AnyScenario) ? "scenario" : "main scheme");
		__builder.AddMarkupContent(28, " and modular sets on the Play page. A new one goes up each week FFG posts one.\n        ");
		__builder.CloseElement();
		__builder.AddMarkupContent(29, "\n\n        ");
		__builder.OpenElement(30, "div");
		__builder.AddAttribute(31, "class", "relspot__cta");
		__builder.OpenComponent<Button>(32);
		__builder.AddComponentParameter(33, "Weight", "primary");
		__builder.AddComponentParameter(34, "Size", "lg");
		__builder.AddComponentParameter(35, "Class", "relspot__go");
		__builder.AddComponentParameter(36, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)PlayIt)));
		__builder.AddAttribute(37, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(38, "Play ");
			renderTreeBuilder.AddContent(39, Current?.Name ?? "it");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(40, "\n            ");
		__builder.OpenComponent<Button>(41);
		__builder.AddComponentParameter(42, "Weight", "standard");
		__builder.AddComponentParameter(43, "Size", "lg");
		__builder.AddComponentParameter(44, "Class", "relspot__ghost");
		__builder.AddComponentParameter(45, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)EveryOneShot)));
		__builder.AddAttribute(46, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(47, "Every one-shot");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(48, "\n            ");
		__builder.OpenElement(49, "button");
		__builder.AddAttribute(50, "type", "button");
		__builder.AddAttribute(51, "class", "relspot__later");
		__builder.AddAttribute(52, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnDone.InvokeAsync()));
		__builder.AddContent(53, "Maybe later");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private async Task PlayIt()
	{
		await OnDone.InvokeAsync();
		Navigation.NavigateTo((Current == null) ? "/one-shots" : ("/?oneshot=" + Current.Id), forceLoad: true);
	}

	private async Task EveryOneShot()
	{
		await OnDone.InvokeAsync();
		Navigation.NavigateTo("/one-shots");
	}
}
