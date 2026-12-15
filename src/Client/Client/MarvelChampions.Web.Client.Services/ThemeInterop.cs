using System;
using System.Threading.Tasks;
using Microsoft.JSInterop;

namespace MarvelChampions.Web.Client.Services;

public static class ThemeInterop
{
	private const string SetFallback = "(function(v){\n        var light = v === 'light';\n        if (light) { document.documentElement.dataset.theme = 'light'; }\n        else { delete document.documentElement.dataset.theme; }\n        try { localStorage.setItem('mc-theme', light ? 'light' : 'dark'); } catch (e) {}\n        return light ? 'light' : 'dark';\n    })";

	private const string GetFallback = "(document.documentElement.dataset.theme === 'light' ? 'light' : 'dark')";

	public static async Task<string> GetAsync(IJSRuntime js)
	{
		try
		{
			return (await JSRuntimeExtensions.InvokeAsync<string>(js, "mcTheme.get", Array.Empty<object>())) ?? "dark";
		}
		catch
		{
		}
		try
		{
			return (await JSRuntimeExtensions.InvokeAsync<string>(js, "eval", new object[1] { "(document.documentElement.dataset.theme === 'light' ? 'light' : 'dark')" })) ?? "dark";
		}
		catch
		{
			return "dark";
		}
	}

	public static async Task SetAsync(IJSRuntime js, string theme)
	{
		string value = ((theme == "light") ? "light" : "dark");
		try
		{
			await js.InvokeVoidAsync("mcTheme.set", value);
			return;
		}
		catch
		{
		}
		try
		{
			await JSRuntimeExtensions.InvokeAsync<string>(js, "eval", new object[1] { "(function(v){\n        var light = v === 'light';\n        if (light) { document.documentElement.dataset.theme = 'light'; }\n        else { delete document.documentElement.dataset.theme; }\n        try { localStorage.setItem('mc-theme', light ? 'light' : 'dark'); } catch (e) {}\n        return light ? 'light' : 'dark';\n    })('" + value + "')" });
		}
		catch
		{
		}
	}
}
