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

public class SabretoothVictorCreedSpotlight : ComponentBase
{
	private sealed record Item(string Code, string Kind, string Name, string Blurb);

	private static readonly string[] Fan = new string[3] { "SBT2", "SBT0B", "SBT0A" };

	private static readonly Item[] Contents = new Item[4]
	{
		new Item("SBT2", "Event", "Rip and Rend", "Deal 4 damage and discard the top encounter card, plus 1 damage for each icon on it. The attack gains piercing."),
		new Item("SBT6", "Event", "Savage Reflexes", "Cancel a boost card's icons and Boost ability, then deal X damage or remove X threat, X being its icons."),
		new Item("SBT13", "Upgrade", "Unstoppable", "When you would be defeated, discard the top 3 encounter cards and set your hit points to their icons instead."),
		new Item("SBTN2", "Nemesis", "Wolverine", "Quickstrike, and heals 2 at the start of each villain phase. Play Forge in his place with the second nemesis set.")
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
		__builder.AddAttribute(1, "class", "relspot relspot--sabretooth");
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
		__builder.AddMarkupContent(14, "<div class=\"relspot__eyebrow\">New custom hero · by RyCoRan</div>\n        ");
		__builder.AddMarkupContent(15, "<h2 class=\"relspot__title\">Sabretooth (Victor Creed)</h2>\n        ");
		__builder.AddMarkupContent(16, "<p class=\"relspot__lede\">\n            Sabretooth's cards discard the top of the encounter deck and get stronger for every icon on\n            what comes off. Hunter's Instinct lets him look at the top 3 encounter cards once a round\n            and put them back in any order, so he can stack the deck for himself.\n        </p>\n\n        ");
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
			deckId = (await Http.GetFromJsonAsync<List<PreconCardDto>>("api/precons/catalog"))?.FirstOrDefault((PreconCardDto p) => p.Id == "sabretooth-victor-creed-protection-precon")?.DeckId;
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
		Navigation.NavigateTo("/decks/new?hero=" + Uri.EscapeDataString("Sabretooth (Victor Creed)"));
	}

	private async Task EveryCard()
	{
		await OnDone.InvokeAsync();
		Navigation.NavigateTo("/cards?hero=" + Uri.EscapeDataString("Sabretooth (Victor Creed)"));
	}
}
