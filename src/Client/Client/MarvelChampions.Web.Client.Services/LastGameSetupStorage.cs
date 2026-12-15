using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Services;

public static class LastGameSetupStorage
{
	public sealed class ChallengeContext
	{
		public string ChallengeId { get; set; } = "";

		public string Difficulty { get; set; } = "";

		public int StandardLevel { get; set; } = 1;

		public int ExpertLevel { get; set; }
	}

	private const string SessionIdKey = "mc.lastGameSetup.sessionId";

	private const string RequestJsonKey = "mc.lastGameSetup.request";

	private const string ChallengeJsonKey = "mc.lastGameSetup.challenge";

	private const string EndpointKey = "mc.lastGameSetup.endpoint";

	public const string PlayPresetEndpoint = "api/challenge/play-preset";

	public const string PlaytestEndpoint = "api/game/playtest";

	public const string LocalEndpoint = "api/game/local";

	public const string TableEndpoint = "api/game";

	public static async Task SaveAsync(IJSRuntime js, string gameSessionId, object request, ChallengeContext? challenge = null, string endpoint = "api/challenge/play-preset")
	{
		_ = 5;
		try
		{
			await js.InvokeVoidAsync("localStorage.removeItem", "mc.lastGameSetup.sessionId");
			await js.InvokeVoidAsync("localStorage.setItem", "mc.lastGameSetup.request", JsonSerializer.Serialize(request));
			await js.InvokeVoidAsync("localStorage.setItem", "mc.lastGameSetup.endpoint", endpoint);
			if (challenge == null)
			{
				await js.InvokeVoidAsync("localStorage.removeItem", "mc.lastGameSetup.challenge");
			}
			else
			{
				await js.InvokeVoidAsync("localStorage.setItem", "mc.lastGameSetup.challenge", JsonSerializer.Serialize(challenge));
			}
			await js.InvokeVoidAsync("localStorage.setItem", "mc.lastGameSetup.sessionId", gameSessionId);
		}
		catch
		{
		}
	}

	public static async Task<ChallengeContext?> GetChallengeForSessionAsync(IJSRuntime js, string gameSessionId)
	{
		_ = 1;
		try
		{
			string text = await JSRuntimeExtensions.InvokeAsync<string>(js, "localStorage.getItem", new object[1] { "mc.lastGameSetup.sessionId" });
			if (string.IsNullOrEmpty(text) || text != gameSessionId)
			{
				return null;
			}
			string text2 = await JSRuntimeExtensions.InvokeAsync<string>(js, "localStorage.getItem", new object[1] { "mc.lastGameSetup.challenge" });
			return string.IsNullOrEmpty(text2) ? null : JsonSerializer.Deserialize<ChallengeContext>(text2);
		}
		catch
		{
			return null;
		}
	}

	public static async Task<string?> GetRequestJsonForSessionAsync(IJSRuntime js, string gameSessionId)
	{
		_ = 1;
		try
		{
			string text = await JSRuntimeExtensions.InvokeAsync<string>(js, "localStorage.getItem", new object[1] { "mc.lastGameSetup.sessionId" });
			if (string.IsNullOrEmpty(text) || text != gameSessionId)
			{
				return null;
			}
			string text2 = await JSRuntimeExtensions.InvokeAsync<string>(js, "localStorage.getItem", new object[1] { "mc.lastGameSetup.request" });
			return string.IsNullOrEmpty(text2) ? null : text2;
		}
		catch
		{
			return null;
		}
	}

	public static async Task<string> GetEndpointAsync(IJSRuntime js)
	{
		try
		{
			string text = await JSRuntimeExtensions.InvokeAsync<string>(js, "localStorage.getItem", new object[1] { "mc.lastGameSetup.endpoint" });
			bool flag;
			switch (text)
			{
			case "api/game/playtest":
			case "api/game/local":
			case "api/game":
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			return flag ? text : "api/challenge/play-preset";
		}
		catch
		{
			return "api/challenge/play-preset";
		}
	}

	public static async Task UpdateSessionIdAsync(IJSRuntime js, string gameSessionId)
	{
		try
		{
			await js.InvokeVoidAsync("localStorage.setItem", "mc.lastGameSetup.sessionId", gameSessionId);
		}
		catch
		{
		}
	}
}
