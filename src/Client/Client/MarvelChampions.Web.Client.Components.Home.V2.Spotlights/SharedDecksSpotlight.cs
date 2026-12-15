using System;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Home.V2.Spotlights;

public class SharedDecksSpotlight : ComponentBase
{
	private static readonly string[] Fan = new string[3] { "SAK0A", "BLD0A", "TMT0A" };

	[Parameter]
	public EventCallback OnDone { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "relspot relspot--decks");
		__builder.AddMarkupContent(2, "<div class=\"relspot__glow\" aria-hidden=\"true\"></div>\n\n    ");
		__builder.OpenElement(3, "div");
		__builder.AddAttribute(4, "class", "relspot__fan");
		__builder.AddAttribute(5, "aria-hidden", "true");
		for (int i = 0; i < Fan.Length; i++)
		{
			__builder.OpenElement(6, "img");
			__builder.AddAttribute(7, "class", "relspot__card");
			__builder.AddAttribute(8, "style", "--i:" + i + "; --n:" + Fan.Length);
			__builder.AddAttribute(9, "src", "/images/cards/" + Fan[i] + ".png");
			__builder.AddAttribute(10, "alt");
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(11, "\n\n    ");
		__builder.OpenElement(12, "div");
		__builder.AddAttribute(13, "class", "relspot__copy");
		__builder.AddMarkupContent(14, "<div class=\"relspot__eyebrow\">Decks</div>\n        ");
		__builder.AddMarkupContent(15, "<h2 class=\"relspot__title\">Share your decks</h2>\n        ");
		__builder.AddMarkupContent(16, "<p class=\"relspot__lede\">\n            Every deck you build has its own page with the hero, the full list, your notes and up to\n            5 key cards you star. Choose Anyone with the link to send it to friends, or Everyone to\n            list it on Shared decks.\n        </p>\n        ");
		__builder.AddMarkupContent(17, "<p class=\"relspot__lede\">\n            Decks for custom heroes share the same way, which MarvelCDB can't host. Paste the link\n            into Discord and it shows the hero with your key cards.\n        </p>\n\n        ");
		__builder.OpenElement(18, "div");
		__builder.AddAttribute(19, "class", "relspot__cta");
		__builder.OpenComponent<Button>(20);
		__builder.AddComponentParameter(21, "Weight", "primary");
		__builder.AddComponentParameter(22, "Size", "lg");
		__builder.AddComponentParameter(23, "Class", "relspot__go");
		__builder.AddComponentParameter(24, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Browse)));
		__builder.AddAttribute(25, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(26, "Browse shared decks");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(27, "\n            ");
		__builder.OpenComponent<Button>(28);
		__builder.AddComponentParameter(29, "Weight", "standard");
		__builder.AddComponentParameter(30, "Size", "lg");
		__builder.AddComponentParameter(31, "Class", "relspot__ghost");
		__builder.AddComponentParameter(32, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Build)));
		__builder.AddAttribute(33, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(34, "Build a deck");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(35, "\n            ");
		__builder.OpenElement(36, "button");
		__builder.AddAttribute(37, "type", "button");
		__builder.AddAttribute(38, "class", "relspot__later");
		__builder.AddAttribute(39, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnDone.InvokeAsync()));
		__builder.AddContent(40, "Maybe later");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private async Task Browse()
	{
		await OnDone.InvokeAsync();
		Navigation.NavigateTo("/decks/shared");
	}

	private async Task Build()
	{
		await OnDone.InvokeAsync();
		Navigation.NavigateTo("/decks/new");
	}
}
