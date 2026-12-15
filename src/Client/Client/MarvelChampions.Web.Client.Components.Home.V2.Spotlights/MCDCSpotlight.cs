using System;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Home.V2.Spotlights;

public class MCDCSpotlight : ComponentBase
{
	private sealed record Item(string Code, string Kind, string Name, string Blurb, string VillainId, string? Modules = null);

	private static readonly string[] Fan = new string[3] { "6071A", "6086A", "6056A" };

	private static readonly Item[] Contents = new Item[4]
	{
		new Item("6005", "Scenario", "The Big Apple", "Three Capos split the city into turfs. Move block by block, solve the leads, and survive the gang war.", "the-big-apple"),
		new Item("6086A", "Scenario", "Punishment", "The Punisher is hunting an Underling you need alive. Defend them, and don't let them escape.", "punishment", "punishers-armory,jigsaw-underling"),
		new Item("6071A", "Villain", "Hobgoblin", "A storm of small hits and extra threat, for any Fear No Evil main scheme.", "hobgoblin"),
		new Item("6056A", "Villain", "Jigsaw", "Maggia muscle in waves, dragged back off the discard pile, for any Fear No Evil main scheme.", "jigsaw")
	};

	[Parameter]
	public EventCallback OnDone { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "relspot relspot--mcdc");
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
		__builder.AddMarkupContent(14, "<div class=\"relspot__eyebrow\">Fan-made event content · by the MC/DC team</div>\n        ");
		__builder.AddMarkupContent(15, "<h2 class=\"relspot__title\">MC/DC 2026</h2>\n        ");
		__builder.AddMarkupContent(16, "<p class=\"relspot__lede\">\n            Crates of military-grade weapons are flooding New York's streets. Follow the leads through the city's\n            gangs, track the buyer, survive the Punisher's justice, and bring down the King.\n        </p>\n\n        ");
		__builder.OpenElement(17, "ul");
		__builder.AddAttribute(18, "class", "relspot__list");
		Item[] contents = Contents;
		foreach (Item item in contents)
		{
			__builder.OpenElement(19, "li");
			__builder.OpenElement(20, "button");
			__builder.AddAttribute(21, "type", "button");
			__builder.AddAttribute(22, "class", "relspot__item relspot__item--go");
			__builder.AddAttribute(23, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Play(item)));
			__builder.AddAttribute(24, "aria-label", "Play " + item.Name);
			__builder.OpenElement(25, "img");
			__builder.AddAttribute(26, "class", "relspot__thumb");
			__builder.AddAttribute(27, "src", Art(item.Code));
			__builder.AddAttribute(28, "alt");
			__builder.AddAttribute(29, "loading", "lazy");
			__builder.CloseElement();
			__builder.AddMarkupContent(30, "\n                        ");
			__builder.OpenElement(31, "span");
			__builder.AddAttribute(32, "class", "relspot__itemtext");
			__builder.OpenElement(33, "span");
			__builder.AddAttribute(34, "class", "relspot__kind");
			__builder.AddContent(35, item.Kind);
			__builder.CloseElement();
			__builder.AddMarkupContent(36, "\n                            ");
			__builder.OpenElement(37, "span");
			__builder.AddAttribute(38, "class", "relspot__name");
			__builder.AddContent(39, item.Name);
			__builder.CloseElement();
			__builder.AddMarkupContent(40, "\n                            ");
			__builder.OpenElement(41, "span");
			__builder.AddAttribute(42, "class", "relspot__blurb");
			__builder.AddContent(43, item.Blurb);
			__builder.CloseElement();
			__builder.CloseElement();
			__builder.AddMarkupContent(44, "\n                        ");
			__builder.AddMarkupContent(45, "<span class=\"relspot__play\" aria-hidden=\"true\">Play</span>");
			__builder.CloseElement();
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(46, "\n\n        ");
		__builder.OpenElement(47, "div");
		__builder.AddAttribute(48, "class", "relspot__cta");
		__builder.OpenComponent<Button>(49);
		__builder.AddComponentParameter(50, "Weight", "primary");
		__builder.AddComponentParameter(51, "Size", "lg");
		__builder.AddComponentParameter(52, "Class", "relspot__go");
		__builder.AddComponentParameter(53, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Campaign)));
		__builder.AddAttribute(54, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(55, "Start the campaign");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(56, "\n            ");
		__builder.OpenComponent<Button>(57);
		__builder.AddComponentParameter(58, "Weight", "standard");
		__builder.AddComponentParameter(59, "Size", "lg");
		__builder.AddComponentParameter(60, "Class", "relspot__ghost");
		__builder.AddComponentParameter(61, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Everything)));
		__builder.AddAttribute(62, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(63, "See everything");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(64, "\n            ");
		__builder.OpenElement(65, "button");
		__builder.AddAttribute(66, "type", "button");
		__builder.AddAttribute(67, "class", "relspot__later");
		__builder.AddAttribute(68, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnDone.InvokeAsync()));
		__builder.AddContent(69, "Maybe later");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private static string Art(string code)
	{
		return "/images/cards/" + code + ".webp";
	}

	private async Task Play(Item item)
	{
		await OnDone.InvokeAsync();
		string uri = "/?villain=" + Uri.EscapeDataString(item.VillainId) + ((item.Modules == null) ? "" : ("&modules=" + Uri.EscapeDataString(item.Modules)));
		Navigation.NavigateTo(uri, forceLoad: true);
	}

	private async Task Campaign()
	{
		await OnDone.InvokeAsync();
		Navigation.NavigateTo("/campaigns/mcdc-2026");
	}

	private async Task Everything()
	{
		await OnDone.InvokeAsync();
		Navigation.NavigateTo("/mcdc");
	}
}
