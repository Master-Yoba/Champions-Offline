using System;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Home.V2.Spotlights;

public class RyCoRanSpotlight : ComponentBase
{
	private sealed record Item(string Code, string Kind, string Name, string Blurb);

	private static readonly string[] Fan = new string[4] { "BND0A", "GDZ0A", "WCH0A", "BTS01A" };

	private static readonly Item[] Contents = new Item[10]
	{
		new Item("BND0A", "Hero · RyCoRan", "007", "Resolves the Special ability on a card he controls once a round, and readies when a minion enters play. James Bond starts with Q Branch in hand."),
		new Item("AOD01A", "Hero · RyCoRan and Inkwire", "Ash (Army of Darkness)", "Starts with his own Necronomicon deck and his Evil Hand engaged with him. Groovy reveals a Necronomicon card to draw 2, and his damage dazes."),
		new Item("BTS01A", "Hero · RyCoRan", "Batman 66", "After he plays an Attack or Thwart event, deal 1 damage or remove 1 threat, plus 1 more damage for each POW! or BOFF! on the card."),
		new Item("BCN0A", "Hero · RyCoRan", "Black Canary", "Dinah Lance can run 8 Attack events from other aspects, and Siren Song deals 1 damage when you pay for an event with energy."),
		new Item("FLG01A", "Hero · RyCoRan", "Flash Gordon", "Discards the top encounter card each round, and its boost icons decide what he does with it. His Rebellion cards sit under Savior of the Universe."),
		new Item("GDZ0A", "Hero · RyCoRan", "Godzilla", "18 hit points and he can attack any character. The first card each player phase must be a Kaiju ally, and he readies after he defeats something."),
		new Item("STL01A", "Hero · RyCoRan", "Steel", "Cancels 1 boost icon each round and stores it as a kinetic counter on Steel's Hammer, up to 4."),
		new Item("HTD0A", "Hero · RyCoRan", "Howard the Duck", "Prevents 1 threat once a round and readies when a side scheme enters play. Howard Duckson looks at the top 3 encounter cards and puts 1 on the bottom."),
		new Item("WCH0A", "Hero · RyCoRan", "The Witcher", "Geralt starts with his 5 Signs in play. After a basic power he flips one over, and his recovery gives or clears a status card."),
		new Item("RSJX4", "Player cards · RyCoRan", "RyCoRan player cards", "\"Draw Your Steel!\" for Protection brings the next minion in the encounter deck in engaged with you, then heals you 3 and gives you a tough card. Plus 3 basic Team-Up events for Red Sonja and Conan, and Sabretooth with Mystique or Wolverine.")
	};

	[Parameter]
	public EventCallback OnDone { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "relspot relspot--rycoran");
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
		__builder.AddMarkupContent(14, "<div class=\"relspot__eyebrow\">Custom heroes and cards · by RyCoRan</div>\n        ");
		__builder.AddMarkupContent(15, "<h2 class=\"relspot__title\">9 heroes from RyCoRan</h2>\n        ");
		__builder.AddMarkupContent(16, "<p class=\"relspot__lede\">\n            Heroes from film, TV and comics, from a secret agent to a kaiju to a duck, each with a precon and a nemesis set. Plus 4 player cards drawn for Red Sonja, Conan and Sabretooth.\n        </p>\n\n        ");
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
		__builder.AddComponentParameter(47, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Build)));
		__builder.AddAttribute(48, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(49, "Build Godzilla");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(50, "\n            ");
		__builder.OpenComponent<Button>(51);
		__builder.AddComponentParameter(52, "Weight", "standard");
		__builder.AddComponentParameter(53, "Size", "lg");
		__builder.AddComponentParameter(54, "Class", "relspot__ghost");
		__builder.AddComponentParameter(55, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Creator)));
		__builder.AddAttribute(56, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(57, "See RyCoRan's content");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(58, "\n            ");
		__builder.OpenElement(59, "button");
		__builder.AddAttribute(60, "type", "button");
		__builder.AddAttribute(61, "class", "relspot__later");
		__builder.AddAttribute(62, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnDone.InvokeAsync()));
		__builder.AddContent(63, "Maybe later");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private static string Art(string code)
	{
		return "/images/cards/" + code + ".png";
	}

	private async Task Build()
	{
		await OnDone.InvokeAsync();
		Navigation.NavigateTo("/decks/new?hero=" + Uri.EscapeDataString("Godzilla"));
	}

	private async Task Creator()
	{
		await OnDone.InvokeAsync();
		Navigation.NavigateTo("/creators/rycoran");
	}
}
