using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Pages;

[AllowAnonymous]
[Route("/deck-builder")]
[Route("/deck-builder/{DeckId:long?}")]
public class DeckBuilderV2 : ComponentBase
{
	[Parameter]
	public long? DeckId { get; set; }

	[Inject]
	private NavigationManager Navigation { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
	}

	protected override void OnInitialized()
	{
		Navigation.NavigateTo("/decks", forceLoad: false, replace: true);
	}
}
