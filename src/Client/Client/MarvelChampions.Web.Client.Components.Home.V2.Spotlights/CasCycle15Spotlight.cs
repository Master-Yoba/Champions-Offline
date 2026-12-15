using System;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Home.V2.Spotlights;

public class CasCycle15Spotlight : ComponentBase
{
	private sealed record Item(string Code, string Kind, string Name, string Blurb);

	private static readonly string[] Fan = new string[3] { "ICE0A", "DDM01", "NEO0A" };

	private static readonly Item[] Contents = new Item[9]
	{
		new Item("DDM01", "Scenario · Designhacker", "Doctor Doom", "Each completed main scheme reveals a portal to a new one. With 4 portals in play, you lose."),
		new Item("ICE0A", "Hero · Karmi", "Ice", "Once per round, discard from your deck until you hit an Ice card and take it."),
		new Item("MDG0A", "Hero · BlueHG", "Moondragon", "Spend a mental resource and take 1 damage to trade 3 THW for 3 ATK this round."),
		new Item("SQT0A", "Hero · Designhacker", "Sasquatch", "Each player phase, pick mental or physical as his Strategy for +1 THW or +1 ATK."),
		new Item("KTN0A", "Hero · RyCoRan", "Katana", "Each enemy she attacks takes a soul counter, and her cards spend them for damage and stuns."),
		new Item("SNL0A", "Hero · T-Wrecks", "Sentinel", "Flip a Component upgrade to its Destroyed side to take 2 damage instead of a big hit."),
		new Item("WTA0A", "Hero · mozilla552", "White Tiger (Ava Ayala)", "Events tucked under Jade Tiger Amulet remove threat or deal damage, by trait."),
		new Item("NEO0A", "Hero · Cogahan", "Elemental HERO Neos", "Discard a Neo-Spacian ally to fuse into 1 of 7 set-aside hero forms."),
		new Item("DCC0A", "Hero · Kaza", "Dungeon Crawler Carl", "Each minion he defeats puts a counter on Level Up, and Loot Box spends them on upgrades from his Loot deck.")
	};

	[Parameter]
	public EventCallback OnDone { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "relspot relspot--cas15");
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
		__builder.AddMarkupContent(14, "<div class=\"relspot__eyebrow\">CAS Cycle 15 · 9 designers</div>\n        ");
		__builder.AddMarkupContent(15, "<h2 class=\"relspot__title\">CAS Cycle 15</h2>\n        ");
		__builder.AddMarkupContent(16, "<p class=\"relspot__lede\">\n            The Custom Arena Spotlight sets for cycle 15: 8 custom heroes, each with a precon and nemesis set,\n            and a Doctor Doom scenario where portals swap the main scheme. Reviews close on December 21.\n        </p>\n\n        ");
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
		__builder.AddComponentParameter(47, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Cycle)));
		__builder.AddAttribute(48, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(49, "See the cycle");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(50, "\n            ");
		__builder.OpenComponent<Button>(51);
		__builder.AddComponentParameter(52, "Weight", "standard");
		__builder.AddComponentParameter(53, "Size", "lg");
		__builder.AddComponentParameter(54, "Class", "relspot__ghost");
		__builder.AddComponentParameter(55, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)PlayDoom)));
		__builder.AddAttribute(56, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(57, "Play Doctor Doom");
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

	private async Task Cycle()
	{
		await OnDone.InvokeAsync();
		Navigation.NavigateTo("/creators/cas");
	}

	private async Task PlayDoom()
	{
		await OnDone.InvokeAsync();
		Navigation.NavigateTo("/?villain=doctor-doom", forceLoad: true);
	}
}
