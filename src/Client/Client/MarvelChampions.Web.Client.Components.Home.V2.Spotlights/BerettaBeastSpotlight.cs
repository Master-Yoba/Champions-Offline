using System;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Home.V2.Spotlights;

public class BerettaBeastSpotlight : ComponentBase
{
	private sealed record Item(string Code, string Kind, string Name, string Blurb);

	private static readonly string[] Fan = new string[3] { "BBOY0A", "HWG0A", "DCLB1A" };

	private static readonly Item[] Contents = new Item[8]
	{
		new Item("HWG0A", "Hero · BerettaBeast", "Hawkgirl", "Each Aerial card she plays puts an altitude counter on her, up to 3. Dogfighting Tactics cuts each attack's damage by 1 per counter, and Kendra Saunders can take 4 Aerial cards from other aspects."),
		new Item("XLK1A", "Hero · BerettaBeast", "X-23 (Laura Kinney)", "Starts with her Foot Claws and Hand Claws in play. She can exhaust a Claw at any time for +1 ATK and piercing or +1 DEF and retaliate 1, and takes 1 damage each time."),
		new Item("BBOY0A", "Hero · BerettaBeast", "Beast Boy", "Animal form upgrades set his stats, from Mouse's +2 THW to T-Rex's +3 ATK and piercing. A Small form removes threat, a Medium form draws cards and a Large form heals, each equal to its cost."),
		new Item("MSM0A", "Hero · BerettaBeast", "Miss Martian", "When she plays a card with a resource requirement, an energy requirement deals 1 damage, mental removes 1 threat and physical heals her 1. M'gann M'orzz treats every resource she spends as wild for a turn."),
		new Item("DCLB1A", "Hero · BerettaBeast", "Lobo", "Puts a bounty counter on each enemy at the end of the player phase, and The Main Man draws 1 card per bounty when one is defeated. When Lobo would be defeated, he heals and spends a round on his Wounded side instead, for an encounter card and some threat."),
		new Item("DCSG1A", "Hero · BerettaBeast", "Supergirl", "Toughness and 16 hit points, but she can't change form while a minion or side scheme is in play. Krypto pulls a minion out of the encounter deck to fight."),
		new Item("MMH0A", "Hero · BerettaBeast", "Martian Manhunter", "Readies after he plays a Martian upgrade, and gets +1 to a basic power if a wild resource paid for it. J'onn J'onzz treats every resource he spends as wild for a turn."),
		new Item("DCAT1A", "Hero · BerettaBeast", "Atrocitus", "His basic attacks gain overkill, and Atros can run any number of Aggression cards and gets them back from the discard pile on a basic recovery.")
	};

	[Parameter]
	public EventCallback OnDone { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "relspot relspot--berettabeast");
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
		__builder.AddMarkupContent(14, "<div class=\"relspot__eyebrow\">Custom heroes · by BerettaBeast</div>\n        ");
		__builder.AddMarkupContent(15, "<h2 class=\"relspot__title\">BerettaBeast's new heroes</h2>\n        ");
		__builder.AddMarkupContent(16, "<p class=\"relspot__lede\">\n            8 custom heroes, 7 from DC and X-23 from the X-Men.\n        </p>\n\n        ");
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
			renderTreeBuilder.AddContent(49, "Build Hawkgirl");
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
			renderTreeBuilder.AddContent(57, "See BerettaBeast's content");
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
		Navigation.NavigateTo("/decks/new?hero=" + Uri.EscapeDataString("Hawkgirl"));
	}

	private async Task Creator()
	{
		await OnDone.InvokeAsync();
		Navigation.NavigateTo("/creators/berettabeast");
	}
}
