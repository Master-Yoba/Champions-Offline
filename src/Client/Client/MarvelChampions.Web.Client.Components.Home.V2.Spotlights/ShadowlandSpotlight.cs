using System.Linq;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Components.UI.V2;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.Home.V2.Spotlights;

public class ShadowlandSpotlight : ComponentBase
{
	private sealed record Item(string Code, string Kind, string Name, string Blurb, string? VillainId);

	private static readonly string[] Fan = new string[3] { "65014A", "65057", "65013A" };

	private static readonly Item[] Contents = new Item[4]
	{
		new Item("65004A", "Scenario", "Shadows in the Night", "One of six Dark Protégé villains, drawn at setup. The fight moves between the streets and the Tenshu rooftop.", "shadows-in-the-night"),
		new Item("65037", "Scenario", "Shadow Labyrinth", "Shifting Corridors and a deck of traps to avoid, disarm or trip.", "shadow-labyrinth"),
		new Item("65072A", "Scenario", "Heart of Shadow", "Krahllak and Black Flower, with a Creeping Corruption on every hero that only gets worse.", "heart-of-shadow"),
		new Item("65032", "Modular set", "Ninja Swarm", "Teamwork ninjas that call each other into the fight. Goes in any scenario.", null)
	};

	[Parameter]
	public EventCallback OnDone { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "relspot relspot--shadowland");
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
		__builder.AddMarkupContent(14, "<div class=\"relspot__eyebrow\">New scenario pack · Fear No Evil</div>\n        ");
		__builder.AddMarkupContent(15, "<h2 class=\"relspot__title\">Shadowland</h2>\n        ");
		__builder.AddMarkupContent(16, "<p class=\"relspot__lede\">\n            The Hand has raised a fortress in Hell's Kitchen. Fight across its rooftops, through its\n            trap-filled corridors, and into the throne room of the Beast.\n        </p>\n\n        ");
		__builder.OpenElement(17, "ul");
		__builder.AddAttribute(18, "class", "relspot__list");
		Item[] contents = Contents;
		foreach (Item item in contents)
		{
			__builder.OpenElement(19, "li");
			string id = item.VillainId;
			if (id != null)
			{
				__builder.OpenElement(20, "button");
				__builder.AddAttribute(21, "type", "button");
				__builder.AddAttribute(22, "class", "relspot__item relspot__item--go");
				__builder.AddAttribute(23, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => Play(id)));
				__builder.AddAttribute(24, "aria-label", "Play " + item.Name);
				__builder.OpenElement(25, "img");
				__builder.AddAttribute(26, "class", "relspot__thumb");
				__builder.AddAttribute(27, "src", Art(item.Code));
				__builder.AddAttribute(28, "alt");
				__builder.AddAttribute(29, "loading", "lazy");
				__builder.CloseElement();
				__builder.AddMarkupContent(30, "\n                            ");
				__builder.OpenElement(31, "span");
				__builder.AddAttribute(32, "class", "relspot__itemtext");
				__builder.OpenElement(33, "span");
				__builder.AddAttribute(34, "class", "relspot__kind");
				__builder.AddContent(35, item.Kind);
				__builder.CloseElement();
				__builder.AddMarkupContent(36, "\n                                ");
				__builder.OpenElement(37, "span");
				__builder.AddAttribute(38, "class", "relspot__name");
				__builder.AddContent(39, item.Name);
				__builder.CloseElement();
				__builder.AddMarkupContent(40, "\n                                ");
				__builder.OpenElement(41, "span");
				__builder.AddAttribute(42, "class", "relspot__blurb");
				__builder.AddContent(43, item.Blurb);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.AddMarkupContent(44, "\n                            ");
				__builder.AddMarkupContent(45, "<span class=\"relspot__play\" aria-hidden=\"true\">Play</span>");
				__builder.CloseElement();
			}
			else
			{
				__builder.OpenElement(46, "div");
				__builder.AddAttribute(47, "class", "relspot__item");
				__builder.OpenElement(48, "img");
				__builder.AddAttribute(49, "class", "relspot__thumb");
				__builder.AddAttribute(50, "src", Art(item.Code));
				__builder.AddAttribute(51, "alt");
				__builder.AddAttribute(52, "loading", "lazy");
				__builder.CloseElement();
				__builder.AddMarkupContent(53, "\n                            ");
				__builder.OpenElement(54, "span");
				__builder.AddAttribute(55, "class", "relspot__itemtext");
				__builder.OpenElement(56, "span");
				__builder.AddAttribute(57, "class", "relspot__kind");
				__builder.AddContent(58, item.Kind);
				__builder.CloseElement();
				__builder.AddMarkupContent(59, "\n                                ");
				__builder.OpenElement(60, "span");
				__builder.AddAttribute(61, "class", "relspot__name");
				__builder.AddContent(62, item.Name);
				__builder.CloseElement();
				__builder.AddMarkupContent(63, "\n                                ");
				__builder.OpenElement(64, "span");
				__builder.AddAttribute(65, "class", "relspot__blurb");
				__builder.AddContent(66, item.Blurb);
				__builder.CloseElement();
				__builder.CloseElement();
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
		__builder.CloseElement();
		__builder.AddMarkupContent(67, "\n\n        ");
		__builder.OpenElement(68, "div");
		__builder.AddAttribute(69, "class", "relspot__cta");
		__builder.OpenComponent<Button>(70);
		__builder.AddComponentParameter(71, "Weight", "primary");
		__builder.AddComponentParameter(72, "Size", "lg");
		__builder.AddComponentParameter(73, "Class", "relspot__go");
		__builder.AddComponentParameter(74, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => Play("shadows-in-the-night"))));
		__builder.AddAttribute(75, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
		{
			renderTreeBuilder.AddContent(76, "Play Shadows in the Night");
		}));
		__builder.CloseComponent();
		__builder.AddMarkupContent(77, "\n            ");
		__builder.OpenElement(78, "button");
		__builder.AddAttribute(79, "type", "button");
		__builder.AddAttribute(80, "class", "relspot__later");
		__builder.AddAttribute(81, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => OnDone.InvokeAsync()));
		__builder.AddContent(82, "Maybe later");
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private static string Art(string code)
	{
		return "/images/cards/" + code + ".webp";
	}

	private async Task Play(string villainId)
	{
		await OnDone.InvokeAsync();
		Navigation.NavigateTo("/?villain=" + villainId, forceLoad: true);
	}
}
