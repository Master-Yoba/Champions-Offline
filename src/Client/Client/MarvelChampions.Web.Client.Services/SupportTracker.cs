using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Models;

namespace MarvelChampions.Web.Client.Services;

public class SupportTracker
{
	private readonly HttpClient _http;

	private readonly HashSet<string> _viewsLogged = new HashSet<string>();

	public SupportTracker(HttpClient http)
	{
		_http = http;
	}

	public Task TrackViewAsync(string surface)
	{
		if (!_viewsLogged.Add(surface))
		{
			return Task.CompletedTask;
		}
		return PostAsync(surface, "view");
	}

	public Task TrackClickAsync(string surface)
	{
		return PostAsync(surface, "click");
	}

	public Task TrackDismissAsync(string surface)
	{
		return PostAsync(surface, "dismiss");
	}

	private async Task PostAsync(string surface, string kind)
	{
		try
		{
			await _http.PostAsJsonAsync("api/support/event", new SupportEventRequest
			{
				Surface = surface,
				Kind = kind
			});
		}
		catch
		{
		}
	}
}
