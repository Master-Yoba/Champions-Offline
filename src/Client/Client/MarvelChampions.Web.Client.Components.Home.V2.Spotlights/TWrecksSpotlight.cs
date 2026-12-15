using System;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Home.V2.Spotlights;

public class TWrecksSpotlight : ComponentBase
{
	private sealed record Item(string Code, string Kind, string Name, string Blurb);

	private static readonly string[] Fan = new string[3] { "JSV0A", "ABT0A", "PUN0A" };

	private static readonly Item[] Contents = new Item[10]
	{
		new Item("ABT0A", "Hero · T-Wrecks", "Absolute Batman", "Counters on his 4 Infrastructure supports pay for the Batmobile and his gear, and Bruce Wayne adds more after each basic recovery. Excess damage from Batman removes that much threat from the main scheme."),
		new Item("ABF0A", "Hero · T-Wrecks", "Absolute Flash", "Still Point flips each round. One side cancels every enemy activation against Flash, the other makes his next card cost 1 less after a basic attack or thwart. Wally West can take 1-cost cards from any aspect."),
		new Item("AWW0A", "Hero · T-Wrecks", "Absolute Wonder Woman", "Cosmic Balance resolves an event's Special ability for a magic counter. At 4 counters it flips into Balance Incarnate, a guard minion only she can damage, and defeating it draws 1 card and readies her."),
		new Item("ABSM0A", "Hero · T-Wrecks", "Absolute Superman", "7 hit points and 0 DEF, but he gets +DEF equal to 1 less than the damage of each attack against him. Sol starts with 7 energy counters that prevent damage, and Freeze Breath and Solar Vision spend them on threat and damage."),
		new Item("ACW0A", "Hero · T-Wrecks", "Absolute Catwoman", "Spend resources from your hand to put elevation counters on Catwalk. Smart Tail gives her +1 DEF for each one, and Pounce removes them all for +1 on a basic attack or thwart."),
		new Item("JSV0A", "Hero · T-Wrecks", "Jason Voorhees", "When Jason would be defeated he is stunned instead, and you can place threat on the main scheme to heal 2 for each. Attacking the villain and defeating minions fill Inevitable Pursuit, which turns 4 counters into 4 threat removed."),
		new Item("OMR0A", "Hero · T-Wrecks", "Omega Red", "Death Spores deal 1 damage to each minion engaged with him every player phase, and 2 to him if there are none. Relentless Pursuit pulls minions out of the encounter deck and Carbonadium Coil stuns them."),
		new Item("PUN0A", "Hero · T-Wrecks", "Punisher (War Journal)", "Frank Castle plays his Arsenal weapons from set aside and sets them aside again instead of discarding them. Defeating minions clears War Journal, which brings in Man on a Mission."),
		new Item("SPP0A", "Hero · T-Wrecks", "Spider-Punisher", "His rounds are upgrades he exhausts to attack, stun or confuse. At the end of the player phase he deals 1 damage or removes 1 threat for every 2 upgrades he readies."),
		new Item("PUNX1", "Player cards · T-Wrecks", "T-Wrecks player cards", "Cauterize Wound, Chemical Warfare and Red Laser Sight, a Protection, an Aggression and a basic upgrade for any hero.")
	};

	[Parameter]
	public EventCallback OnDone { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "relspot relspot--twrecks");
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
		__builder.AddMarkupContent(14, "<div class=\"relspot__eyebrow\">Custom heroes and cards · by T-Wrecks</div>\n        ");
		__builder.AddMarkupContent(15, "<h2 class=\"relspot__title\">T-Wrecks's new content</h2>\n        ");
		__builder.AddMarkupContent(16, "<p class=\"relspot__lede\">\n            9 custom heroes, 5 of them Absolute DC heroes, and 3 player cards that go with Punisher (War Journal).\n        </p>\n\n        ");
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
			renderTreeBuilder.AddContent(49, "Build Absolute Batman");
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
			renderTreeBuilder.AddContent(57, "See T-Wrecks's content");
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
		Navigation.NavigateTo("/decks/new?hero=" + Uri.EscapeDataString("Absolute Batman"));
	}

	private async Task Creator()
	{
		await OnDone.InvokeAsync();
		Navigation.NavigateTo("/creators/t-wrecks");
	}
}
