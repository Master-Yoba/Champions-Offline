using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;

namespace MarvelChampions.Web.Client.Components.Home.V2;

public class LiveGames : ComponentBase
{
	private LiveGamesDto? live;

	[Inject]
	private HttpClient Http { get; set; }

	protected override void BuildRenderTree(RenderTreeBuilder __builder)
	{
		if (live != null)
		{
			__builder.OpenElement(0, "p");
			__builder.AddAttribute(1, "class", "livegames");
			if (live.GamesInProgress > 0)
			{
				__builder.AddMarkupContent(2, "<span class=\"livegames__dot\" aria-hidden=\"true\"></span>\n            ");
				__builder.OpenElement(3, "span");
				__builder.AddAttribute(4, "class", "t-num livegames__n");
				__builder.AddContent(5, live.GamesInProgress);
				__builder.CloseElement();
				__builder.AddMarkupContent(6, "\n            ");
				__builder.OpenElement(7, "span");
				__builder.AddContent(8, (live.GamesInProgress == 1) ? "game" : "games");
				__builder.AddContent(9, " in progress right now");
				__builder.CloseElement();
			}
			else
			{
				__builder.AddMarkupContent(10, "<span>No games in progress right now</span>");
			}
			if (live.PlayersOnline > 0)
			{
				__builder.AddMarkupContent(11, "<span class=\"livegames__sep\" aria-hidden=\"true\">·</span>\n            ");
				__builder.OpenElement(12, "span");
				__builder.AddAttribute(13, "class", "t-num livegames__n");
				__builder.AddContent(14, live.PlayersOnline);
				__builder.CloseElement();
				__builder.AddMarkupContent(15, "\n            ");
				__builder.OpenElement(16, "span");
				__builder.AddContent(17, (live.PlayersOnline == 1) ? "player" : "players");
				__builder.AddContent(18, " online");
				__builder.CloseElement();
			}
			__builder.CloseElement();
		}
	}

	protected override async Task OnInitializedAsync()
	{
		try
		{
			live = await Http.GetFromJsonAsync<LiveGamesDto>("api/live-games");
		}
		catch
		{
			live = null;
		}
	}
}
