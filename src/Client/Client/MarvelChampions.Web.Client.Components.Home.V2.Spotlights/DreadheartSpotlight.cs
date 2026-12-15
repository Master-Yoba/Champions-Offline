using System;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Home.V2.Spotlights;

public class DreadheartSpotlight : ComponentBase
{
	private sealed record Item(string Code, string Kind, string Name, string Blurb);

	private static readonly string[] Fan = new string[4] { "VEB1A", "SKR1A", "WPX0A", "DD01A" };

	private static readonly Item[] Contents = new Item[4]
	{
		new Item("SKR1A", "Hero · Dreadheart", "Skaar (Son of Hulk)", "His stance flips between Break Their Line and Hold Your Ground as he attacks and thwarts, and each flip lets him heal 1, deal 1 damage to a minion or remove 1 threat. Stone counters on The Old Power make Weight of a World hit harder."),
		new Item("VEB1A", "Hero · Dreadheart", "Venom (Eddie Brock)", "Gains a hunger counter each player phase and +1 ATK and +1 THW from 2. Defeating a minion feeds him and gives a biomass counter, which pays as a wild resource. At 4 hunger he discards an ally or takes 3 damage."),
		new Item("WPX0A", "Hero · Dreadheart", "Weapon X", "Taking damage and defeating minions give him frenzy counters, which pay for Savage Ambush and Kill Frenzy. Adamantium Fury loses a counter each round in hero form until it flips to Feral Collapse, and his supports flip to stronger sides as he hunts his prey."),
		new Item("DD01A", "Hero · Dreadheart", "Doomsday", "8 hit points and 3 lives. When he would be defeated, The Many Deaths of Doomsday brings him back stronger. The first enemy to hurt him each round becomes marked prey and gives him an adaptation counter.")
	};

	[Parameter]
	public EventCallback OnDone { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "relspot relspot--dreadheart");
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
		__builder.AddMarkupContent(14, "<div class=\"relspot__eyebrow\">Custom heroes · by Dreadheart</div>\n        ");
		__builder.AddMarkupContent(15, "<h2 class=\"relspot__title\">Dreadheart's new heroes</h2>\n        ");
		__builder.AddMarkupContent(16, "<p class=\"relspot__lede\">\n            4 custom heroes, each built on its own counters. Stone for Skaar, hunger and biomass for Venom, frenzy for Weapon X and adaptation for Doomsday.\n        </p>\n\n        ");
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
			renderTreeBuilder.AddContent(49, "Build Skaar");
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
			renderTreeBuilder.AddContent(57, "See Dreadheart's content");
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
		Navigation.NavigateTo("/decks/new?hero=" + Uri.EscapeDataString("Skaar (Son of Hulk)"));
	}

	private async Task Creator()
	{
		await OnDone.InvokeAsync();
		Navigation.NavigateTo("/creators/dreadheart");
	}
}
