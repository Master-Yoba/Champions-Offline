using System;
using System.Threading.Tasks;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public class HeroPickBar : ComponentBase
{
	[Parameter]
	public bool FavoritesOnly { get; set; }

	[Parameter]
	public EventCallback<bool> FavoritesOnlyChanged { get; set; }

	[Parameter]
	public bool Editing { get; set; }

	[Parameter]
	public EventCallback<bool> EditingChanged { get; set; }

	[Parameter]
	public EventCallback OnChanged { get; set; }

	[Parameter]
	public int HiddenCount { get; set; }

	[Parameter]
	public string ChipClass { get; set; } = "deck-pick__chip";

	[Inject]
	private HeroPicks Picks { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		__builder.OpenElement(0, "button");
		__builder.AddAttribute(1, "type", "button");
		__builder.AddAttribute(2, "class", ChipClass + " " + (FavoritesOnly ? "is-on" : ""));
		__builder.AddAttribute(3, "aria-pressed", FavoritesOnly);
		__builder.AddAttribute(4, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => FavoritesOnlyChanged.InvokeAsync(!FavoritesOnly)));
		__builder.AddContent(5, "Favorites only");
		__builder.CloseElement();
		__builder.AddMarkupContent(6, "\n");
		__builder.OpenElement(7, "button");
		__builder.AddAttribute(8, "type", "button");
		__builder.AddAttribute(9, "class", ChipClass + " " + (Editing ? "is-on" : ""));
		__builder.AddAttribute(10, "aria-pressed", Editing);
		__builder.AddAttribute(11, "onclick", EventCallback.Factory.Create<MouseEventArgs>(this, () => EditingChanged.InvokeAsync(!Editing)));
		__builder.AddContent(12, Editing ? "Done" : "Edit list");
		__builder.CloseElement();
		if (Editing && HiddenCount > 0)
		{
			__builder.OpenElement(13, "button");
			__builder.AddAttribute(14, "type", "button");
			__builder.AddAttribute(15, "class", ChipClass);
			__builder.AddAttribute(16, "onclick", EventCallback.Factory.Create<MouseEventArgs>((object)this, (Func<Task>)ShowAll));
			__builder.AddContent(17, (HiddenCount == 1) ? "Show the hidden hero" : $"Show all {HiddenCount} hidden heroes");
			__builder.CloseElement();
		}
		else if (!Editing && HiddenCount > 0)
		{
			__builder.OpenElement(18, "span");
			__builder.AddAttribute(19, "class", "hero-picks__count t-small t-ink-3");
			__builder.AddContent(20, HiddenCount);
			__builder.AddContent(21, " hidden");
			__builder.CloseElement();
		}
	}

	private async Task ShowAll()
	{
		await Picks.ShowAllAsync();
		await OnChanged.InvokeAsync();
	}
}
