using System;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public class HeroPickMarks : ComponentBase
{
	[Parameter]
	[EditorRequired]
	public string Hero { get; set; } = "";

	[Parameter]
	public EventCallback OnChanged { get; set; }

	[Inject]
	private HeroPicks Picks { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "span");
		__builder.AddAttribute(1, "class", "hero-picks__marks");
		__builder.OpenElement(2, "button");
		__builder.AddAttribute(3, "type", "button");
		__builder.AddAttribute(4, "class", "deck-pick__chip " + (Picks.IsFavorite(Hero) ? "is-on" : ""));
		__builder.AddAttribute(5, "aria-pressed", Picks.IsFavorite(Hero));
		__builder.AddAttribute(6, "aria-label", "Favorite " + Hero);
		__builder.AddAttribute(7, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Favorite));
		__builder.OpenComponent<Glyph>(8);
		__builder.AddComponentParameter(9, "Name", "star");
		__builder.AddComponentParameter(10, "Size", RuntimeHelpers.TypeCheck(12));
		__builder.CloseComponent();
		__builder.AddMarkupContent(11, " Favorite\n    ");
		__builder.CloseElement();
		__builder.AddMarkupContent(12, "\n    ");
		__builder.OpenElement(13, "button");
		__builder.AddAttribute(14, "type", "button");
		__builder.AddAttribute(15, "class", "deck-pick__chip");
		__builder.AddAttribute(16, "aria-label", (Picks.IsHidden(Hero) ? "Show" : "Hide") + " " + Hero);
		__builder.AddAttribute(17, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)Hide));
		__builder.AddContent(18, Picks.IsHidden(Hero) ? "Show" : "Hide");
		__builder.CloseElement();
		__builder.CloseElement();
	}

	private async Task Favorite()
	{
		await Picks.ToggleFavoriteAsync(Hero);
		await OnChanged.InvokeAsync();
	}

	private async Task Hide()
	{
		await Picks.ToggleHiddenAsync(Hero);
		await OnChanged.InvokeAsync();
	}
}
