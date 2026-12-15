using System.Text.Json;
using System.Threading.Tasks;
using MarvelChampions.Web.Shared.Contracts;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Services;

public static class EndeavorMissionStorage
{
	public sealed class SavedMission
	{
		public string ProfileKey { get; set; } = "";

		public EndeavorBriefingDto? Briefing { get; set; }

		public EndeavorScenarioDto? Rolled { get; set; }

		public int StandardTier { get; set; } = 1;

		public int ExpertTier { get; set; }

		public long? DeckId { get; set; }
	}

	private const string Key = "mc.endeavor.mission";

	private const string VillainKey = "mc.endeavor.rollVillain";

	public static async Task SaveAsync(IJSRuntime js, SavedMission mission)
	{
		try
		{
			await js.InvokeVoidAsync("localStorage.setItem", "mc.endeavor.mission", JsonSerializer.Serialize(mission));
		}
		catch
		{
		}
	}

	public static async Task<SavedMission?> LoadAsync(IJSRuntime js, string profileKey)
	{
		SavedMission result = default;
		int num;
		try
		{
			string text = await JSRuntimeExtensions.InvokeAsync<string>(js, "localStorage.getItem", new object[1] { "mc.endeavor.mission" });
			if (string.IsNullOrEmpty(text))
			{
				result = null;
				return result;
			}
			SavedMission savedMission = JsonSerializer.Deserialize<SavedMission>(text);
			if (savedMission?.Briefing != null && !(savedMission.ProfileKey != profileKey))
			{
				result = savedMission;
				return result;
			}
			await ClearAsync(js);
			result = null;
			return result;
		}
		catch
		{
			num = 1;
		}
		if (num != 1)
		{
			return result;
		}
		await ClearAsync(js);
		return null;
	}

	public static async Task SaveRollVillainAsync(IJSRuntime js, string? villainId)
	{
		_ = 1;
		try
		{
			if (string.IsNullOrEmpty(villainId))
			{
				await js.InvokeVoidAsync("localStorage.removeItem", "mc.endeavor.rollVillain");
			}
			else
			{
				await js.InvokeVoidAsync("localStorage.setItem", "mc.endeavor.rollVillain", villainId);
			}
		}
		catch
		{
		}
	}

	public static async Task<string?> LoadRollVillainAsync(IJSRuntime js)
	{
		try
		{
			return await JSRuntimeExtensions.InvokeAsync<string>(js, "localStorage.getItem", new object[1] { "mc.endeavor.rollVillain" });
		}
		catch
		{
			return null;
		}
	}

	public static async Task ClearAsync(IJSRuntime js)
	{
		try
		{
			await js.InvokeVoidAsync("localStorage.removeItem", "mc.endeavor.mission");
		}
		catch
		{
		}
	}
}
