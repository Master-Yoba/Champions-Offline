using System.Threading.Tasks;
using MarvelChampions.Web.Client.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.CompilerServices;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.UI.V2;

public class RecentDeckRow : ComponentBase
{
	[Parameter]
	public bool Disabled { get; set; }

	[Parameter]
	public EventCallback<string> OnPicked { get; set; }

	[Inject]
	private RecentDecksService Recents { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (Recents.Decks.Count <= 0)
		{
			return;
		}
		__builder.OpenElement(0, "div");
		__builder.AddAttribute(1, "class", "build__recent");
		__builder.AddMarkupContent(2, "<span class=\"t-tiny t-ink-3\">Recent</span>");
		foreach (RecentDecksService.RecentDeck deck in Recents.Decks)
		{
			RecentDecksService.RecentDeck rd = deck;
			__builder.OpenComponent<Button>(3);
			__builder.AddComponentParameter(4, "Size", "sm");
			__builder.AddComponentParameter(5, "Weight", "quiet");
			__builder.AddComponentParameter(6, "Disabled", RuntimeHelpers.TypeCheck(Disabled));
			__builder.AddComponentParameter(7, "Title", RuntimeHelpers.TypeCheck(Describe(rd)));
			__builder.AddComponentParameter(8, "OnClick", RuntimeHelpers.TypeCheck(EventCallback.Factory.Create(this, () => OnPicked.InvokeAsync(rd.Id.ToString()))));
			__builder.AddAttribute(9, "ChildContent", (RenderFragment)((RenderTreeBuilder renderTreeBuilder) =>
			{
				renderTreeBuilder.AddContent(10, rd.Label);
			}));
			__builder.CloseComponent();
		}
		__builder.CloseElement();
	}

	protected override async Task OnInitializedAsync()
	{
		try
		{
			await Recents.LoadAsync();
		}
		catch
		{
		}
	}

	private static string Describe(RecentDecksService.RecentDeck d)
	{
		return d.Name + (string.IsNullOrEmpty(d.Aspect) ? "" : (" · " + d.Aspect));
	}
}
