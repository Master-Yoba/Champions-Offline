using System;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Home.V2.Spotlights;

public class SkrullMenaceSpotlight : ComponentBase
{
	private sealed record Item(string Code, string Kind, string Name, string Blurb);

	private static readonly string[] Fan = new string[3] { "SSK01", "SIN01B", "PBK01" };

	private static readonly Item[] Contents = new Item[4]
	{
		new Item("SSK01", "Scenario 2", "Super-Skrull", "Each villain phase he trades his Superpower attachments for a new one from his own Superpower deck."),
		new Item("PBK01", "Scenario 3", "Paibok", "Power Skrull attachments pile onto him, and you can't discard them while his mastery counters keep pace."),
		new Item("SPN01A", "Scenario 4", "Skrull Pantheon", "Kly'bn and Sl'gur't build faith counters that deal you extra encounter cards each villain phase."),
		new Item("SIN01A", "Scenario 5", "Secret Invasion", "Spider-Woman can't take damage until you unmask her as Queen Veranke, and Skrull impostors slip in as allies.")
	};

	[Parameter]
	public EventCallback OnDone { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "relspot relspot--skrull");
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
		__builder.AddMarkupContent(14, "<div class=\"relspot__eyebrow\">New custom campaign · by Kajislav</div>\n        ");
		__builder.AddMarkupContent(15, "<h2 class=\"relspot__title\">Skrull Menace</h2>\n        ");
		__builder.AddMarkupContent(16, "<p class=\"relspot__lede\">\n            5 scenarios, from the Skrull Empire's emperors to Queen Veranke's invasion, and each player\n            keeps one hero the whole way. Put defeated minions and side schemes in the victory display to\n            win Skrulls over. They join your Cooperation Area as allies, supports and upgrades you can\n            shuffle into any deck. The 4 new scenarios play on their own too.\n        </p>\n\n        ");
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
		__builder.AddComponentParameter(47, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)Campaign)));
		__builder.AddAttribute(48, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(49, "Start the campaign");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(50, "\n            ");
		__builder.OpenComponent<Button>(51);
		__builder.AddComponentParameter(52, "Weight", "standard");
		__builder.AddComponentParameter(53, "Size", "lg");
		__builder.AddComponentParameter(54, "Class", "relspot__ghost");
		__builder.AddComponentParameter(55, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create((object)this, (Func<Task>)EveryCard)));
		__builder.AddAttribute(56, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(57, "Every card");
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

	private async Task Campaign()
	{
		await OnDone.InvokeAsync();
		Navigation.NavigateTo("/campaigns/skrull-menace");
	}

	private async Task EveryCard()
	{
		await OnDone.InvokeAsync();
		Navigation.NavigateTo("/cards?villain=super-skrull");
	}
}
