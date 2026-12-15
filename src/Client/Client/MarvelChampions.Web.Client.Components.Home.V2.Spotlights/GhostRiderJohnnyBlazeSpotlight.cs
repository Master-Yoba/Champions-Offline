using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Home.V2.Spotlights;

public class GhostRiderJohnnyBlazeSpotlight : ComponentBase
{
	private sealed record Item(string Code, string Kind, string Name, string Blurb);

	private static readonly string[] Fan = new string[3] { "GRK1", "GRK0B", "GRK0A" };

	private static readonly Item[] Contents = new Item[4]
	{
		new Item("GRK2", "Event", "Hellfire Blast", "Deal 4 damage to an enemy. Hellbound: deal 4 more."),
		new Item("GRK8", "Event", "Penance Stare", "Damage to the villain equal to the threat on schemes in play, up to 5. Hellbound: stun and confuse it too."),
		new Item("GRK14", "Player side scheme", "War In Heaven", "Only Ghost Rider can remove its threat. Clear it and Fine Print stays under it, counting as an obligation in the encounter discard pile for good."),
		new Item("GRKN2", "Nemesis", "Mephisto", "Incite 1 and Villainous. Pandemonium brings minions back out of the discard pile.")
	};

	[Parameter]
	public EventCallback OnDone { get; set; }

	[Inject]
	private HttpClient Http { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "relspot relspot--ghostrider");
		__builder.AddMarkupContent(2, "<div class=\"relspot__glow\" aria-hidden=\"true\"></div>\n\n    ");
		__builder.OpenElement(3, "div");
		__builder.AddAttribute(4, "class", "relspot__fan");
		__builder.AddAttribute(5, "aria-hidden", "true");
		foreach (var (code, num) in Fan.Select((string c, int i) => (c: c, i: i)))
		{
			__builder.OpenElement(6, "img");
			__builder.AddAttribute(7, "class", "relspot__card");
			__builder.AddAttribute(8, "style", "--i:" + num + "; --n:" + Fan.Length);
			__builder.AddAttribute(9, "src", Art(code));
			__builder.AddAttribute(10, "alt");
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(11, "\n\n    ");
		__builder.OpenElement(12, "div");
		__builder.AddAttribute(13, "class", "relspot__copy");
		__builder.AddMarkupContent(14, "<div class=\"relspot__eyebrow\">New custom hero · by Swept</div>\n        ");
		__builder.AddMarkupContent(15, "<h2 class=\"relspot__title\">Ghost Rider (Johnny Blaze)</h2>\n        ");
		__builder.AddMarkupContent(16, "<p class=\"relspot__lede\">\n            Johnny Blaze changes to Ghost Rider after the villain schemes, like it or not. Ghost Rider's\n            ATK is the number of card types in the encounter discard pile, and Sins Laid Bare discards\n            the top encounter card once a round to grow it. With 3 or more types there, every\n            Hellbound card does its second effect too.\n        </p>\n\n        ");
		__builder.OpenElement(17, "ul");
		__builder.AddAttribute(18, "class", "relspot__list");
		Item[] contents = Contents;
		foreach (Item item in contents)
		{
			__builder.OpenElement(19, "li");
			__builder.AddAttribute(20, "class", "relspot__item");
			__builder.OpenElement(21, "img");
			__builder.AddAttribute(22, "class", "relspot__thumb");
			__builder.AddAttribute(23, "src", Art(item.Code));
			__builder.AddAttribute(24, "alt");
			__builder.AddAttribute(25, "loading", "lazy");
			__builder.CloseElement();
			__builder.AddMarkupContent(26, "\n                    ");
			__builder.OpenElement(27, "span");
			__builder.AddAttribute(28, "class", "relspot__itemtext");
			__builder.OpenElement(29, "span");
			__builder.AddAttribute(30, "class", "relspot__kind");
			__builder.AddContent(31, item.Kind);
			__builder.CloseElement();
			__builder.AddMarkupContent(32, "\n                        ");
			__builder.OpenElement(33, "span");
			__builder.AddAttribute(34, "class", "relspot__name");
			__builder.AddContent(35, item.Name);
			__builder.CloseElement();
			__builder.AddMarkupContent(36, "\n                        ");
			__builder.OpenElement(37, "span");
			__builder.AddAttribute(38, "class", "relspot__blurb");
			__builder.AddContent(39, item.Blurb);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(40, "\n\n        ");
		__builder.OpenElement(41, "div");
		__builder.AddAttribute(42, "class", "relspot__cta");
		__builder.OpenComponent<Button>(43);
		__builder.AddComponentParameter(44, "Weight", "primary");
		__builder.AddComponentParameter(45, "Size", "lg");
		__builder.AddComponentParameter(46, "Class", "relspot__go");
		__builder.AddComponentParameter(47, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)PlayPrecon)));
		__builder.AddAttribute(48, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(49, "Play precon");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(50, "\n            ");
		__builder.OpenComponent<Button>(51);
		__builder.AddComponentParameter(52, "Weight", "standard");
		__builder.AddComponentParameter(53, "Size", "lg");
		__builder.AddComponentParameter(54, "Class", "relspot__ghost");
		__builder.AddComponentParameter(55, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)BuildDeck)));
		__builder.AddAttribute(56, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(57, "Build a deck");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(58, "\n            ");
		__builder.OpenComponent<Button>(59);
		__builder.AddComponentParameter(60, "Weight", "standard");
		__builder.AddComponentParameter(61, "Size", "lg");
		__builder.AddComponentParameter(62, "Class", "relspot__ghost");
		__builder.AddComponentParameter(63, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)EveryCard)));
		__builder.AddAttribute(64, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(65, "Every card");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(66, "\n            ");
		__builder.OpenElement(67, "button");
		__builder.AddAttribute(68, "type", "button");
		__builder.AddAttribute(69, "class", "relspot__later");
		__builder.AddAttribute(70, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnDone.InvokeAsync()));
		__builder.AddContent(71, "Maybe later");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private static string Art(string code)
	{
		return "/images/cards/" + code + ".png";
	}

	private async Task PlayPrecon()
	{
		long? deckId = null;
		try
		{
			deckId = (await Http.GetFromJsonAsync<List<PreconCardDto>>("api/precons/catalog"))?.FirstOrDefault((PreconCardDto p) => p.Id == "ghost-rider-johnny-blaze-aggression-precon")?.DeckId;
		}
		catch
		{
		}
		if (!deckId.HasValue)
		{
			await BuildDeck();
			return;
		}
		await OnDone.InvokeAsync();
		Navigation.NavigateTo($"/?deck={deckId}");
	}

	private async Task BuildDeck()
	{
		await OnDone.InvokeAsync();
		Navigation.NavigateTo("/decks/new?hero=" + Uri.EscapeDataString("Ghost Rider (Johnny Blaze)"));
	}

	private async Task EveryCard()
	{
		await OnDone.InvokeAsync();
		Navigation.NavigateTo("/cards?hero=" + Uri.EscapeDataString("Ghost Rider (Johnny Blaze)"));
	}
}
