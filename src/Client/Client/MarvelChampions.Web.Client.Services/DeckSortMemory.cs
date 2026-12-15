using System;
using System.Threading.Tasks;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Services;

public static class DeckSortMemory
{
	private const string StorageKey = "mc-deck-sort";

	public static async Task<TSort?> LoadAsync<TSort>(IJSRuntime js) where TSort : struct, Enum
	{
		try
		{
			TSort result;
			return Enum.TryParse<TSort>(await JSRuntimeExtensions.InvokeAsync<string>(js, "localStorage.getItem", new object[1] { "mc-deck-sort" }), out result) ? new TSort?(result) : ((TSort?)null);
		}
		catch
		{
			return null;
		}
	}

	public static async Task SaveAsync<TSort>(IJSRuntime js, TSort sort) where TSort : struct, Enum
	{
		try
		{
			await js.InvokeVoidAsync("localStorage.setItem", "mc-deck-sort", sort.ToString());
		}
		catch
		{
		}
	}
}
