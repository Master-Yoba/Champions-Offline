using System;
using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Home.V2.Spotlights;

public class DreadheartDec10Spotlight : ComponentBase
{
	private sealed record Item(string Code, string Kind, string Name, string Blurb);

	private static readonly string[] Fan = new string[4] { "VGT01A", "GKU1A", "FRZ1A", "TKA1A" };

	private static readonly Item[] Contents = new Item[8]
	{
		new Item("GKU1A", "Hero · Dreadheart", "Goku (DBZ)", "Mixing attacks, thwarts and defenses earns lessons on Turtle School. He spends them to heal or to enter his 5 transformations."),
		new Item("VGT01A", "Hero · Dreadheart", "Vegeta (DBZ)", "Declares Strike, Control or Stand each round, and completing the feat gives him a Lesson. Declare one and miss it, and the main scheme gains a threat."),
		new Item("FRZ1A", "Hero · Dreadheart", "Frieza (DBZ)", "Basic powers build reserve on Power Suppression, which moves him up through his forms. He can also skip the cost by taking a facedown encounter card."),
		new Item("CEL01A", "Hero · Dreadheart", "Cell (DBZ)", "Files cards under Genetic Archive as samples and discards them for damage, threat removal or healing. Absorbing the androids takes him to Perfect Form."),
		new Item("BRL01A", "Hero · Dreadheart", "Broly (DBS)", "Holds back damage on his basic attacks to build restraint, then readies as Super Saiyan Full Power with +3 ATK. Staying in it costs 2 threat for each basic attack."),
		new Item("HIT01A", "Hero · Dreadheart", "Hit (DBS)", "Hides a Technique event under Time-Skip and plays it during the villain's activation, right after a boost card turns faceup."),
		new Item("PN01A", "Hero · Dreadheart", "Penance (Robbie Baldwin)", "Damage from enemy attacks gives him force. Guess how many boost icons the villain will turn up, and charge the matching Conduit."),
		new Item("TKA1A", "Hero · Dreadheart", "Thor (King of Asgard)", "Storm counters on Mjolnir pay for cards. Saga counters bring on Ragnarök, and surviving it puts Asgard Reborn into play.")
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
		__builder.AddMarkupContent(15, "<h2 class=\"relspot__title\">8 heroes from Dreadheart are here</h2>\n        ");
		__builder.AddMarkupContent(16, "<p class=\"relspot__lede\">\n            Goku, Vegeta, Frieza, Cell, Broly and Hit from Dragon Ball, plus Penance and a Thor who lives through Ragnarök.\n        </p>\n\n        ");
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
			renderTreeBuilder.AddContent(49, "Build Goku");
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
		Navigation.NavigateTo("/decks/new?hero=" + Uri.EscapeDataString("Goku (DBZ)"));
	}

	private async Task Creator()
	{
		await OnDone.InvokeAsync();
		Navigation.NavigateTo("/creators/dreadheart");
	}
}
