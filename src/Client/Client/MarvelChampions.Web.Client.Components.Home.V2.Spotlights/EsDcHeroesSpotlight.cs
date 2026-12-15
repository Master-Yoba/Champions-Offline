using System;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Home.V2.Spotlights;

public class EsDcHeroesSpotlight : ComponentBase
{
	private sealed record Item(string Code, string Kind, string Name, string Blurb);

	private static readonly string[] Fan = new string[4] { "NWG0A", "WWS0A", "FLB0A", "ETR0A" };

	private static readonly Item[] Contents = new Item[10]
	{
		new Item("SSO0A", "Hero · ES", "Superman (Solar Overdrive)", "Readies after you overpay for an event. Clark Kent puts up to 3 of Superman's obligations into play at setup, and each one lets you run another copy of Solar Power."),
		new Item("WWS0A", "Hero · ES", "Wonder Woman (Sealed)", "Overpay for an event and she puts a divine counter on Divinity, up to 3, then spends them for a bigger basic power. Smite and Fearless Charge hit harder when overpaid."),
		new Item("FLB0A", "Hero · ES", "The Flash (Barry Allen)", "Events and basic powers put speed counters on his Speed Force cards, and each one that turns Active adds stats and readies. Changing to Barry Allen resets them all."),
		new Item("CYB0A", "Hero · ES", "Cyborg", "Takes 1 damage to ready an Android or Tech upgrade. Victor Stone can run 4 Tech cards from other aspects and cycles cards for each Android card he controls."),
		new Item("BGL0A", "Hero · ES", "Batgirl", "Once a round she changes a resource icon in a card's text to any icon you want. Barbara Gordon puts cards from her discard pile back on top of her deck."),
		new Item("NWG0A", "Hero · ES", "Nightwing", "Spend a resource to gain Aerial for the round, and he has retaliate 1 while he has it. Spend a wild resource and he readies too."),
		new Item("ETR0A", "Hero · ES", "Etrigan", "Each time he changes form, Etrigan gets +2 ATK or retaliate 1 for the round. Jason Blood can use Hero abilities on Spell and Mystic cards."),
		new Item("GRA0A", "Hero · ES", "Green Arrow (Sealed)", "Ollie's Quiver puts an Arrow upgrade into play for each aspect in your deck, and each one gives that aspect's cards a Special ability. Trick Arrows discards your top card to resolve it."),
		new Item("RHD0A", "Hero · ES", "Red Hood", "Controls 1 extra restricted upgrade, and his Weapon upgrades carry ammo counters that Empty the Clip and Gun to the Head spend. Discarding a Weapon readies him for 1 damage."),
		new Item("AQM0A", "Hero · ES", "Aquaman", "Kraken, Megalodon and Mosasaurus hit enemies for their cost and take exertion counters. Defeating enemies and clearing schemes takes the counters off again.")
	};

	[Parameter]
	public EventCallback OnDone { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "relspot relspot--esdc");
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
		__builder.AddMarkupContent(14, "<div class=\"relspot__eyebrow\">Custom heroes · by ES</div>\n        ");
		__builder.AddMarkupContent(15, "<h2 class=\"relspot__title\">10 DC heroes from ES</h2>\n        ");
		__builder.AddMarkupContent(16, "<p class=\"relspot__lede\">\n            Superman, Wonder Woman, The Flash and 7 more from across the DC universe, each with a precon and a nemesis set.\n        </p>\n\n        ");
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
			renderTreeBuilder.AddContent(49, "Build Nightwing");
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
			renderTreeBuilder.AddContent(57, "See ES's content");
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
		Navigation.NavigateTo("/decks/new?hero=" + Uri.EscapeDataString("Nightwing"));
	}

	private async Task Creator()
	{
		await OnDone.InvokeAsync();
		Navigation.NavigateTo("/creators/es");
	}
}
